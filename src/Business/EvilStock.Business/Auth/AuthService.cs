using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace EvilBrains.EvilStock.Business.Auth;

internal sealed class AuthService(
    ApplicationDbContext dbContext,
    IDistributedLock locks,
    IOptions<AuthOptions> options,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    /// <summary>
    /// Within this window a revoked token is a two-tab race, not a replay: the cookie already holds the replacement.
    /// </summary>
    private static readonly TimeSpan ReplayGracePeriod = TimeSpan.FromSeconds(30);

    // PBKDF2 with HMAC-SHA512 at the OWASP iteration count for it.
    private static readonly PasswordHasher<User> PasswordHasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 220_000 }));

    private static readonly JsonWebTokenHandler TokenHandler = new();

    private static readonly TimeSpan KnownDeviceExpiration = TimeSpan.FromDays(365);

    private const int MaxKnownDevices = 10;

    // The validator has no clock skew: a token must hold on an instance whose clock runs a little behind.
    private static readonly TimeSpan NotBeforeMargin = TimeSpan.FromSeconds(30);

    /// <summary>
    /// Prefixes the partition that counts a known device's failed passwords from every address.
    /// </summary>
    private const string DevicePrefix = "device:";

    /// <summary>
    /// The partition that counts an e-mail's failures from every client; no client partition looks like it.
    /// </summary>
    private const string EveryClient = "*";

    /// <summary>
    /// Prefixes the partition that counts a session's wrong current passwords; no address partition starts with it.
    /// </summary>
    private const string SessionPrefix = "session:";

    /// <summary>
    /// Verified against when the e-mail is unknown, so the response time does not tell known e-mails from unknown ones.
    /// A hash of fewer iterations answers about 5 % faster until its user's next sign-in rehashes it.
    /// </summary>
    private static readonly Lazy<string> DecoyHash = new(static () => PasswordHasher.HashPassword(null!, "decoy password of no user"));

    public async Task<LoginResult> Login(string email, string password, ClientInfo client, CancellationToken token)
    {
        var normalized = UserEmail.Normalize(email);
        var user = await dbContext.Users.SingleOrDefaultAsync(user => user.Email == normalized, token);

        // A known device of the user skips the e-mail's ceiling, so nobody else can lock the user out with it. Its
        // client's lockout holds, and a lockout of the device itself from every address, should the cookie leak.
        var device = await this.FindKnownDevice(normalized, client.KnownDevice, token);
        var everyClient = device is null;
        string[] partitions = device is { } id ? [client.Partition, DevicePrefix + id.ToString("N", CultureInfo.InvariantCulture)] : [client.Partition];

        // An unknown e-mail is counted and locked like a known one, so neither answer tells them apart.
        var verification = await this.VerifyPassword(normalized, user, password, partitions, everyClient, token);

        if (verification is not { } result)
            return LoginFailure.LockedOut;

        if (result == PasswordVerificationResult.Failed || user is null)
            return await this.IsLockedOut(normalized, partitions, everyClient, token) ? LoginFailure.LockedOut : LoginFailure.InvalidCredentials;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // A password changed while this one was being verified wins.
        if (!string.Equals(await this.LockUser(user.Id, token), user.PasswordHash, StringComparison.Ordinal))
            return LoginFailure.InvalidCredentials;

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
        {
            var rehashed = PasswordHasher.HashPassword(user, password);
            await dbContext.Users
                .Where(stored => stored.Id == user.Id)
                .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.PasswordHash, rehashed), token);
        }

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var (stored, session) = this.NewSession(user, Guid.CreateVersion7(), now.Add(options.Value.RefreshToken.SessionExpiration), client, now);

        dbContext.RefreshTokens.Add(stored);

        var renewed = await this.RenewKnownDevice(user.Id, client.KnownDevice, now, token);

        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        logger.LogInformation("User {UserId} signed in", user.Id);

        return session with { KnownDevice = renewed, KnownDeviceExpires = now.Add(KnownDeviceExpiration) };
    }

    public async Task<RefreshResult> Refresh(string refreshToken, ClientInfo client, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var hash = Sha256Hex(refreshToken);
        var stored = await dbContext.RefreshTokens
            .Include(static stored => stored.User)
            .SingleOrDefaultAsync(stored => stored.TokenHash == hash, token);

        if (stored?.User is not { } user)
            return RefreshFailure.Rejected;

        if (stored.RevokedAt is { } revokedAt)
            return await this.RefuseRevoked(stored, revokedAt, now, token);

        if (stored.Expires <= now || stored.SessionExpires <= now)
            return RefreshFailure.Rejected;

        var (replacement, session) = this.NewSession(user, stored.AuthSessionId, stored.SessionExpires, client, now);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // Holds a sign-out or a password change until the replacement is committed, so their revocation sees it.
        await this.LockUser(user.Id, token);

        // The update settles the race, not the read above: only the caller whose update finds the row unrevoked
        // may spend it. Its row lock holds to the commit, and a second caller re-evaluates the filter after it.
        var spent = await dbContext.RefreshTokens
            .Where(candidate => candidate.Id == stored.Id && candidate.RevokedAt == null)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static candidate => candidate.RevokedAt, now)
                    .SetProperty(static candidate => candidate.Rotated, valueExpression: true),
                token);

        if (spent == 0)
        {
            // Spent meanwhile: a rotation by another tab is a race, a sign-out or a password change is the end.
            var rotated = await dbContext.RefreshTokens
                .Where(candidate => candidate.Id == stored.Id)
                .Select(static candidate => candidate.Rotated)
                .SingleAsync(token);

            return rotated && await this.IsSessionActive(stored.AuthSessionId, token) ? RefreshFailure.Raced : RefreshFailure.Rejected;
        }

        dbContext.RefreshTokens.Add(replacement);
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        return session;
    }

    public async Task<bool> IsSessionActive(Guid authSessionId, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        // A rotation revokes the old token and adds its replacement in one transaction, so a live session always
        // has one unrevoked token.
        return await dbContext.RefreshTokens.AnyAsync(
            stored => stored.AuthSessionId == authSessionId && stored.RevokedAt == null && stored.SessionExpires > now,
            token);
    }

    public async Task SignOut(string refreshToken, CancellationToken token)
    {
        var hash = Sha256Hex(refreshToken);
        var owner = await dbContext.RefreshTokens
            .Where(stored => stored.TokenHash == hash)
            .Select(static stored => new { stored.UserId, stored.AuthSessionId })
            .SingleOrDefaultAsync(token);

        if (owner is not null)
            await this.RevokeSession(owner.UserId, owner.AuthSessionId, timeProvider.GetUtcNow().UtcDateTime, token);
    }

    public async Task SignOutEverywhere(Guid userId, ClientInfo client, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        await this.LockUser(userId, token);

        await dbContext.RefreshTokens
            .Where(stored => stored.UserId == userId && stored.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.RevokedAt, now), token);

        await this.ForgetOtherDevices(userId, client.KnownDevice, token);

        await transaction.CommitAsync(token);
    }

    public async Task<PasswordChangeOutcome> ChangePassword(Guid userId, Guid authSessionId, PasswordChange request, ClientInfo client, CancellationToken token)
    {
        var user = await dbContext.Users.SingleAsync(user => user.Id == userId, token);

        if (!UserPassword.IsValid(request.NewPassword))
            return PasswordChangeOutcome.InvalidNewPassword;

        // The caller holds a live session: the e-mail's ceiling neither counts nor refuses it; the session's lockout
        // and its client's do. The session goes first, so a locked session spends nothing of its client's count.
        string[] partitions = [SessionPrefix + authSessionId.ToString("N", CultureInfo.InvariantCulture), client.Partition];
        var verification = await this.VerifyPassword(user.Email, user, request.CurrentPassword, partitions, everyClient: false, token);

        if (verification is not { } result)
            return PasswordChangeOutcome.LockedOut;

        if (result == PasswordVerificationResult.Failed)
            return await this.IsLockedOut(user.Email, partitions, everyClient: false, token) ? PasswordChangeOutcome.LockedOut : PasswordChangeOutcome.WrongCurrentPassword;

        var hash = PasswordHasher.HashPassword(user, request.NewPassword);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // Another change of the password committed meanwhile; the current password verified is no longer it.
        if (!string.Equals(await this.LockUser(userId, token), user.PasswordHash, StringComparison.Ordinal))
            return PasswordChangeOutcome.WrongCurrentPassword;

        await dbContext.Users
            .Where(stored => stored.Id == userId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.PasswordHash, hash), token);

        await dbContext.RefreshTokens
            .Where(stored => stored.UserId == userId && stored.AuthSessionId != authSessionId && stored.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.RevokedAt, now), token);

        await this.ForgetOtherDevices(userId, client.KnownDevice, token);

        await transaction.CommitAsync(token);

        return PasswordChangeOutcome.Changed;
    }

    public async Task SeedUser(CancellationToken token)
    {
        if (options.Value.Seed is not { Email: { } email, Password: { } password })
            return;

        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        // Instances starting together seed one at a time; the later ones find the user.
        await locks.AcquireForTransaction(LockName.UserSeed, token);

        // Any user, not this e-mail: the seed must never bring back a user that was changed or removed.
        if (await dbContext.Users.AnyAsync(token))
            return;

        var user = new User { Email = UserEmail.Normalize(email), PasswordHash = PasswordHasher.HashPassword(null!, password) };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        logger.LogInformation("No user existed, so the configured user {UserId} was created", user.Id);
    }

    /// <summary>
    /// A revoked token: a race inside the grace after a rotation, otherwise refused, and a replay ends its session.
    /// </summary>
    private async Task<RefreshFailure> RefuseRevoked(RefreshToken stored, DateTime revokedAt, DateTime now, CancellationToken token)
    {
        if (!stored.Rotated)
            return RefreshFailure.Rejected;

        // A race only while the session holds: its successor may have been signed out since.
        if (now - revokedAt <= ReplayGracePeriod)
            return await this.IsSessionActive(stored.AuthSessionId, token) ? RefreshFailure.Raced : RefreshFailure.Rejected;

        logger.LogWarning(
            "A refresh token of session {AuthSessionId} was replayed {Age} after it was revoked; the session is being ended",
            stored.AuthSessionId,
            now - revokedAt);

        await this.RevokeSession(stored.UserId, stored.AuthSessionId, now, token);

        return RefreshFailure.Rejected;
    }

    private static string Sha256Hex(string value)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }

    /// <summary>
    /// <see langword="null"/> while the e-mail is locked out for one of the partitions, or with
    /// <paramref name="everyClient"/> for every client. Counts the attempt in each partition in turn before
    /// verifying, so parallel guesses cannot outrun the lockout; the e-mail's ceiling counts only an attempt the
    /// partitions let through, and an attempt it refuses counts nowhere. A success forgets the partitions' failures
    /// and takes its own count, and a lock it set, back from the ceiling. Without a user it verifies against the
    /// decoy and fails.
    /// </summary>
    private async Task<PasswordVerificationResult?> VerifyPassword(string email, User? user, string password, IReadOnlyList<string> partitions, bool everyClient, CancellationToken token)
    {
        // PostgreSQL keeps microseconds; the success below finds this attempt's row by its exact time.
        var now = timeProvider.GetUtcNow().UtcDateTime;
        now = now.AddTicks(-(now.Ticks % 10));
        var emailHash = Sha256Hex(email);

        var lockout = options.Value.Lockout;

        // Failures older than their lockout are forgotten: they would have expired as one by now.
        var forgetBefore = now.Subtract(lockout.Duration > lockout.EmailDuration ? lockout.Duration : lockout.EmailDuration);
        await dbContext.LoginFailures
            .Where(failure => failure.LastFailure < forgetBefore && (failure.LockoutEnd == null || failure.LockoutEnd <= now))
            .ExecuteDeleteAsync(token);

        var ceilingEnd = now.Add(lockout.EmailDuration);

        if (everyClient && await dbContext.LoginFailures.AnyAsync(failure => failure.EmailHash == emailHash && failure.Client == EveryClient && failure.LockoutEnd > now, token))
            return null;

        foreach (var partition in partitions)
        {
            if (!await this.CountFailure(emailHash, partition, now, lockout.MaxFailedAttempts, lockout.Duration, fromFirstFailure: false, token))
                return null;
        }

        if (everyClient && !await this.CountFailure(emailHash, EveryClient, now, lockout.MaxFailedAttemptsPerEmail, lockout.EmailDuration, fromFirstFailure: true, token))
            return null;

        if (user is null)
        {
            PasswordHasher.VerifyHashedPassword(null!, DecoyHash.Value, password);
            return PasswordVerificationResult.Failed;
        }

        var result = PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

        // The lock this attempt set goes; a lock a later parallel attempt set stays.
        if (result != PasswordVerificationResult.Failed)
        {
            await dbContext.LoginFailures
                .Where(failure => failure.EmailHash == emailHash && partitions.Contains(failure.Client) && (failure.LockoutEnd == null || failure.LockoutEnd <= now || failure.LastFailure == now))
                .ExecuteDeleteAsync(token);

            if (everyClient)
                await this.GiveBackToTheCeiling(emailHash, now, ceilingEnd, token);
        }

        return result;
    }

    /// <summary>
    /// The ceiling counts failures: a success takes its own count back, and a lock it set at the ceiling.
    /// </summary>
    private async Task GiveBackToTheCeiling(string emailHash, DateTime now, DateTime ceilingEnd, CancellationToken token)
    {
        var restored = options.Value.Lockout.MaxFailedAttemptsPerEmail - 1;
        await dbContext.LoginFailures
            .Where(failure => failure.EmailHash == emailHash && failure.Client == EveryClient && (failure.LockoutEnd == ceilingEnd || ((failure.LockoutEnd == null || failure.LockoutEnd <= now) && failure.FailedAttempts > 0)))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(static failure => failure.FailedAttempts, failure => failure.LockoutEnd == ceilingEnd ? restored : failure.FailedAttempts - 1)
                    .SetProperty(static failure => failure.LockoutEnd, failure => failure.LockoutEnd == ceilingEnd ? null : failure.LockoutEnd),
                token);

        // A row that holds no failure would keep a window start no unknown e-mail has.
        await dbContext.LoginFailures
            .Where(failure => failure.EmailHash == emailHash && failure.Client == EveryClient && failure.FailedAttempts == 0 && (failure.LockoutEnd == null || failure.LockoutEnd <= now))
            .ExecuteDeleteAsync(token);
    }

    /// <summary>
    /// Counts a failure in advance in one statement; <see langword="false"/> while the e-mail is locked out for the
    /// partition. A last failure older than the lockout starts the count again; with
    /// <paramref name="fromFirstFailure"/> the first failure of the count does, so the count covers a fixed window.
    /// </summary>
    private async Task<bool> CountFailure(string emailHash, string partition, DateTime now, int maxAttempts, TimeSpan duration, bool fromFirstFailure, CancellationToken token)
    {
        var lockoutEnd = now.Add(duration);
        var forgetBefore = now.Subtract(duration);
        var firstLocks = maxAttempts <= 1;

        var counted = await dbContext.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO "LoginFailures" AS failure ("EmailHash", "Client", "FailedAttempts", "LockoutEnd", "LastFailure")
            VALUES ({emailHash}, {partition}, {(firstLocks ? 0 : 1)}, {(firstLocks ? lockoutEnd : null)}, {now})
            ON CONFLICT ("EmailHash", "Client") DO UPDATE SET
                "FailedAttempts" = CASE
                    WHEN (CASE WHEN failure."LastFailure" < {forgetBefore} THEN 0 ELSE failure."FailedAttempts" END) + 1 >= {maxAttempts} THEN 0
                    ELSE (CASE WHEN failure."LastFailure" < {forgetBefore} THEN 0 ELSE failure."FailedAttempts" END) + 1
                END,
                "LockoutEnd" = CASE
                    WHEN (CASE WHEN failure."LastFailure" < {forgetBefore} THEN 0 ELSE failure."FailedAttempts" END) + 1 >= {maxAttempts} THEN {lockoutEnd}
                END,
                "LastFailure" = CASE WHEN {fromFirstFailure} AND failure."LastFailure" >= {forgetBefore} THEN failure."LastFailure" ELSE {now} END
            WHERE failure."LockoutEnd" IS NULL OR failure."LockoutEnd" <= {now}
            """,
            token);

        return counted > 0;
    }

    /// <summary>
    /// After a failed verification: whether that attempt was the one that locked the e-mail out for one of the
    /// partitions, or with <paramref name="everyClient"/> for every client.
    /// </summary>
    private async Task<bool> IsLockedOut(string email, IReadOnlyList<string> partitions, bool everyClient, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var emailHash = Sha256Hex(email);
        var lockout = options.Value.Lockout;
        var locked = await dbContext.LoginFailures
            .Where(failure => failure.EmailHash == emailHash && (partitions.Contains(failure.Client) || (everyClient && failure.Client == EveryClient)) && failure.LockoutEnd > now)
            .OrderBy(static failure => failure.Client)
            .Select(static failure => failure.Client)
            .ToListAsync(token);

        foreach (var partition in locked)
        {
            if (string.Equals(partition, EveryClient, StringComparison.Ordinal))
                logger.LogWarning("Sign-in to an e-mail was locked for every client for {Duration} after {Attempts} failed passwords", lockout.EmailDuration, lockout.MaxFailedAttemptsPerEmail);
            else
                logger.LogWarning("Password attempts were locked for {Partition} for {Duration} after {Attempts} failed passwords", partition, lockout.Duration, lockout.MaxFailedAttempts);
        }

        return locked.Count > 0;
    }

    private async Task RevokeSession(Guid userId, Guid authSessionId, DateTime now, CancellationToken token)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(token);

        await this.LockUser(userId, token);

        await dbContext.RefreshTokens
            .Where(stored => stored.AuthSessionId == authSessionId && stored.RevokedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(static stored => stored.RevokedAt, now), token);

        await transaction.CommitAsync(token);
    }

    /// <summary>
    /// Forgets every known device of the user but the one the browser presents.
    /// </summary>
    private async Task ForgetOtherDevices(Guid userId, string? presented, CancellationToken token)
    {
        var kept = presented is null ? null : Sha256Hex(presented);

        await dbContext.KnownDevices
            .Where(device => device.UserId == userId && device.TokenHash != kept)
            .ExecuteDeleteAsync(token);
    }

    /// <summary>
    /// The known device of the e-mail's user the browser presents, unless it has expired.
    /// </summary>
    private async Task<Guid?> FindKnownDevice(string email, string? device, CancellationToken token)
    {
        if (device is null)
            return null;

        var hash = Sha256Hex(device);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        return await dbContext.KnownDevices
            .Where(known => known.TokenHash == hash && known.Expires > now && known.User!.Email == email)
            .Select(static known => (Guid?)known.Id)
            .SingleOrDefaultAsync(token);
    }

    /// <summary>
    /// Replaces the device the browser presented with a new one and answers its token; drops the user's expired
    /// devices and the oldest past the limit. The caller saves it.
    /// </summary>
    private async Task<string> RenewKnownDevice(Guid userId, string? presented, DateTime now, CancellationToken token)
    {
        var presentedHash = presented is null ? null : Sha256Hex(presented);

        var newest = dbContext.KnownDevices
            .Where(device => device.UserId == userId)
            .OrderByDescending(static device => device.Created)
            .ThenByDescending(static device => device.Id)
            .Take(MaxKnownDevices - 1);

        await dbContext.KnownDevices
            .Where(device => device.UserId == userId && (device.Expires <= now || device.TokenHash == presentedHash || !newest.Any(kept => kept.Id == device.Id)))
            .ExecuteDeleteAsync(token);

        var value = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));

        dbContext.KnownDevices.Add(new() { Id = Guid.CreateVersion7(), UserId = userId, TokenHash = Sha256Hex(value), Expires = now.Add(KnownDeviceExpiration), Created = now });

        return value;
    }

    /// <summary>
    /// Locks the user's row to the end of the transaction and returns the password hash it holds. Every write of
    /// the password or of the user's refresh tokens takes it first, so a revocation sees every token it races.
    /// </summary>
    private async Task<string> LockUser(Guid userId, CancellationToken token)
    {
        var hashes = await dbContext.Database
            .SqlQuery<string>($"""SELECT "PasswordHash" AS "Value" FROM "Users" WHERE "Id" = {userId} FOR UPDATE""")
            .ToListAsync(token);

        return hashes.Single();
    }

    /// <summary>
    /// Writes nothing: the caller stores the refresh token, and the session holds only once it has.
    /// </summary>
    private NewAuthSession NewSession(User user, Guid authSessionId, DateTime sessionExpires, ClientInfo client, DateTime now)
    {
        var refreshValue = Base64UrlEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        var refreshExpires = now.Add(options.Value.RefreshToken.Expiration);

        if (refreshExpires > sessionExpires)
            refreshExpires = sessionExpires;

        var jwt = options.Value.Jwt;
        var accessExpires = now.Add(jwt.AccessTokenExpiration);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = now,
            NotBefore = now - NotBeforeMargin,
            Expires = accessExpires,
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)), SecurityAlgorithms.HmacSha256),
            Claims = new Dictionary<string, object>(StringComparer.Ordinal)
            {
                [AuthClaims.Subject] = user.Id.ToString("D", CultureInfo.InvariantCulture),
                [AuthClaims.Email] = user.Email,
                [AuthClaims.AuthSessionId] = authSessionId.ToString("D", CultureInfo.InvariantCulture),
                [JwtRegisteredClaimNames.Jti] = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture),
            },
        };

        var stored = new RefreshToken
        {
            UserId = user.Id,
            AuthSessionId = authSessionId,
            TokenHash = Sha256Hex(refreshValue),
            Expires = refreshExpires,
            SessionExpires = sessionExpires,
            CreatedByIp = client.IpAddress,
            UserAgent = client.UserAgent is { Length: > RefreshToken.UserAgentMaxLength } userAgent
                ? userAgent[..RefreshToken.UserAgentMaxLength]
                : client.UserAgent,
        };

        var session = new AuthSession
        {
            AccessToken = TokenHandler.CreateToken(descriptor),
            AccessTokenExpires = accessExpires,
            RefreshToken = refreshValue,
            RefreshTokenExpires = refreshExpires,
            Email = user.Email,
        };

        return new NewAuthSession(stored, session);
    }

    /// <summary>
    /// The refresh token to store and the session handed to the client.
    /// </summary>
    private sealed record NewAuthSession(RefreshToken Stored, AuthSession Session);
}

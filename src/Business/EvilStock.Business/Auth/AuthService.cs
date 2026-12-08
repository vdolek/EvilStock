using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilStock.Api.Contract.Auth;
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
    IOptions<AuthOptions> options,
    TimeProvider timeProvider,
    ILogger<AuthService> logger) : IAuthService
{
    /// <summary>
    /// Within this window a revoked token is a two-tab race, not a replay: the cookie already holds the replacement.
    /// </summary>
    private static readonly TimeSpan ReplayGracePeriod = TimeSpan.FromSeconds(30);

    // PBKDF2 with HMAC-SHA512 at the OWASP iteration count for it.
    private static readonly PasswordHasher<User> PasswordHasher = new(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 }));

    private static readonly JsonWebTokenHandler TokenHandler = new();

    /// <summary>
    /// Verified against when the e-mail is unknown, so the response time does not tell known e-mails from unknown ones.
    /// </summary>
    private static readonly Lazy<string> DecoyHash = new(static () => PasswordHasher.HashPassword(null!, "decoy password of no user"));

    public async Task<LoginResult> Login(string email, string password, ClientInfo client, CancellationToken token)
    {
        var normalized = UserEmail.Normalize(email);
        var user = await dbContext.Users.SingleOrDefaultAsync(user => user.Email == normalized, token);

        if (user is null)
        {
            PasswordHasher.VerifyHashedPassword(null!, DecoyHash.Value, password);
            return LoginFailure.InvalidCredentials;
        }

        var verification = await this.VerifyPassword(user, password, token);

        if (verification is not { } result)
            return LoginFailure.LockedOut;

        if (result == PasswordVerificationResult.Failed)
            return await this.IsLockedOut(user.Id, token) ? LoginFailure.LockedOut : LoginFailure.InvalidCredentials;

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
        await dbContext.SaveChangesAsync(token);
        await transaction.CommitAsync(token);

        logger.LogInformation("User {UserId} signed in", user.Id);

        return session;
    }

    public async Task<RefreshResult> Refresh(string refreshToken, ClientInfo client, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var hash = HashRefreshToken(refreshToken);
        var stored = await dbContext.RefreshTokens
            .Include(static stored => stored.User)
            .SingleOrDefaultAsync(stored => stored.TokenHash == hash, token);

        if (stored?.User is not { } user)
            return RefreshFailure.Rejected;

        if (stored.RevokedAt is { } revokedAt)
        {
            if (!stored.Rotated)
                return RefreshFailure.Rejected;

            if (now - revokedAt <= ReplayGracePeriod)
                return RefreshFailure.Raced;

            logger.LogWarning(
                "A refresh token of session {AuthSessionId} was replayed {Age} after it was revoked; the session is being ended",
                stored.AuthSessionId,
                now - revokedAt);

            await this.RevokeSession(user.Id, stored.AuthSessionId, now, token);

            return RefreshFailure.Rejected;
        }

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
            return RefreshFailure.Raced;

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
        var hash = HashRefreshToken(refreshToken);
        var owner = await dbContext.RefreshTokens
            .Where(stored => stored.TokenHash == hash)
            .Select(static stored => new { stored.UserId, stored.AuthSessionId })
            .SingleOrDefaultAsync(token);

        if (owner is not null)
            await this.RevokeSession(owner.UserId, owner.AuthSessionId, timeProvider.GetUtcNow().UtcDateTime, token);
    }

    public async Task<PasswordChangeOutcome> ChangePassword(Guid userId, Guid authSessionId, PasswordChange request, CancellationToken token)
    {
        var user = await dbContext.Users.SingleAsync(user => user.Id == userId, token);

        if (!UserPassword.IsValid(request.NewPassword))
            return PasswordChangeOutcome.InvalidNewPassword;

        var verification = await this.VerifyPassword(user, request.CurrentPassword, token);

        if (verification is not { } result)
            return PasswordChangeOutcome.LockedOut;

        if (result == PasswordVerificationResult.Failed)
            return await this.IsLockedOut(user.Id, token) ? PasswordChangeOutcome.LockedOut : PasswordChangeOutcome.WrongCurrentPassword;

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

        await transaction.CommitAsync(token);

        logger.LogInformation("User {UserId} changed the password; every other session was ended", userId);

        return PasswordChangeOutcome.Changed;
    }

    public async Task SeedUser(CancellationToken token)
    {
        if (options.Value.Seed is not { Email: { } email, Password: { } password })
            return;

        // Any user, not this e-mail: the seed must never bring back a user that was changed or removed.
        if (await dbContext.Users.AnyAsync(token))
            return;

        var user = new User { Email = UserEmail.Normalize(email), PasswordHash = PasswordHasher.HashPassword(null!, password) };

        dbContext.Users.Add(user);
        await dbContext.SaveChangesAsync(token);

        logger.LogInformation("No user existed, so the configured user {UserId} was created", user.Id);
    }

    private static string HashRefreshToken(string refreshToken)
    {
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));
    }

    /// <summary>
    /// <see langword="null"/> while the user is locked out. Counts the attempt before verifying, so parallel guesses
    /// cannot outrun the lockout; a success takes the count back to zero.
    /// </summary>
    private async Task<PasswordVerificationResult?> VerifyPassword(User user, string password, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var lockout = options.Value.Lockout;
        var maxAttempts = lockout.MaxFailedAttempts;
        var lockoutEnd = now.Add(lockout.Duration);

        var counted = await dbContext.Users
            .Where(stored => stored.Id == user.Id && (stored.LockoutEnd == null || stored.LockoutEnd <= now))
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        static stored => stored.FailedLoginAttempts,
                        stored => stored.FailedLoginAttempts + 1 >= maxAttempts ? 0 : stored.FailedLoginAttempts + 1)
                    .SetProperty(
                        static stored => stored.LockoutEnd,
                        stored => stored.FailedLoginAttempts + 1 >= maxAttempts ? lockoutEnd : null),
                token);

        if (counted == 0)
            return null;

        var result = PasswordHasher.VerifyHashedPassword(user, user.PasswordHash, password);

        if (result != PasswordVerificationResult.Failed)
        {
            await dbContext.Users
                .Where(stored => stored.Id == user.Id)
                .ExecuteUpdateAsync(
                    static setters => setters
                        .SetProperty(static stored => stored.FailedLoginAttempts, 0)
                        .SetProperty(static stored => stored.LockoutEnd, (DateTime?)null),
                    token);
        }

        return result;
    }

    /// <summary>
    /// After a failed verification: whether that attempt was the one that locked the user out.
    /// </summary>
    private async Task<bool> IsLockedOut(Guid userId, CancellationToken token)
    {
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var lockedOut = await dbContext.Users.AnyAsync(user => user.Id == userId && user.LockoutEnd > now, token);

        if (lockedOut)
            logger.LogWarning("User {UserId} was locked out after {Attempts} failed password attempts", userId, options.Value.Lockout.MaxFailedAttempts);

        return lockedOut;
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
    private (RefreshToken Stored, AuthSession Session) NewSession(User user, Guid authSessionId, DateTime sessionExpires, ClientInfo client, DateTime now)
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
            NotBefore = now,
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
            TokenHash = HashRefreshToken(refreshValue),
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

        return (stored, session);
    }
}

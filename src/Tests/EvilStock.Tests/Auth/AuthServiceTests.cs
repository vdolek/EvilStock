using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using EvilBrains.EvilStock.Api.Contract.Auth;
using EvilBrains.EvilStock.Business.Auth;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Tests.Data;
using EvilBrains.EvilStock.Tests.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace EvilBrains.EvilStock.Tests.Auth;

public class AuthServiceTests
{
    private const string Email = "user@example.com";

    private const string Password = "the-right-password";

    private static readonly string[] Renamed = ["renamed@example.com"];

    private static readonly ClientInfo Client = new() { IpAddress = "192.0.2.1", UserAgent = "test" };

    private static readonly ClientInfo OtherClient = new() { IpAddress = "198.51.100.7", UserAgent = "test" };

    private readonly TestClock clock = new();

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("auth_service");
    }

    [SetUp]
    public async Task SeedTheUser()
    {
        this.clock.Offset = TimeSpan.Zero;

        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Users.ExecuteDeleteAsync();
        await context.LoginFailures.ExecuteDeleteAsync();

        await this.Use(static async auth => await auth.SeedUser(CancellationToken.None));
    }

    [Test]
    public async Task TheSeedNeverAddsAUserWhileOneExists()
    {
        await using (var context = TestDatabase.CreateContext(this.connectionString))
            await context.Users.ExecuteUpdateAsync(static setters => setters.SetProperty(static user => user.Email, "renamed@example.com"));

        await this.Use(static async auth => await auth.SeedUser(CancellationToken.None));

        await using var check = TestDatabase.CreateContext(this.connectionString);
        Assert.That(await check.Users.Select(static user => user.Email).ToListAsync(), Is.EqualTo(Renamed));
    }

    [Test]
    public async Task AnAccessTokenHoldsFromALittleBeforeItsIssueUntilExactlyItsExpiry()
    {
        var result = await this.Login(Password);

        var token = new JsonWebToken(((AuthSession)result.Value).AccessToken);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(token.IssuedAt - token.ValidFrom, Is.EqualTo(TimeSpan.FromSeconds(30)), "an instance with a slower clock accepts it");
            Assert.That(token.ValidTo - token.IssuedAt, Is.EqualTo(TimeSpan.FromMinutes(15)), "the expiry has no margin");
        }
    }

    [Test]
    public async Task TheFifthWrongPasswordLocksTheClientOutUntilTheLockoutEnds()
    {
        var failures = new List<LoginResult>();

        for (var attempt = 0; attempt < 5; attempt++)
            failures.Add(await this.Login("wrong-password-123"));

        var whileLocked = await this.Login(Password);
        var otherClient = await this.Login(Password, OtherClient);

        this.clock.Offset = TimeSpan.FromMinutes(15);
        var afterwards = await this.Login(Password);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(failures.Take(4).Select(static result => result.Value), Is.All.EqualTo(LoginFailure.InvalidCredentials));
            Assert.That(failures[4].Value, Is.EqualTo(LoginFailure.LockedOut), "the fifth failure locks the user out");
            Assert.That(whileLocked.Value, Is.EqualTo(LoginFailure.LockedOut), "the right password does not open a locked account");
            Assert.That(otherClient.Value, Is.TypeOf<AuthSession>(), "the lockout holds only for the client that failed");
            Assert.That(afterwards.Value, Is.TypeOf<AuthSession>());
        }
    }

    [Test]
    public async Task AnUnknownEMailIsLockedOutLikeAKnownOne()
    {
        var failures = new List<LoginResult>();

        for (var attempt = 0; attempt < 5; attempt++)
            failures.Add(await this.Use(static async auth => await auth.Login("nobody@example.com", "wrong-password-123", Client, CancellationToken.None)));

        Assert.That(failures[4].Value, Is.EqualTo(LoginFailure.LockedOut), "the lockout does not tell a user's e-mail from an unknown one");
    }

    [Test]
    public async Task FailuresFromManyClientsLockTheEMailForEveryClient()
    {
        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var fresh = await this.Login(Password, Numbered(200));

        this.clock.Offset = TimeSpan.FromHours(1);
        var afterwards = await this.Login(Password, Numbered(200));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fresh.Value, Is.EqualTo(LoginFailure.LockedOut), "the ceiling per e-mail holds across clients");
            Assert.That(afterwards.Value, Is.TypeOf<AuthSession>());
        }
    }

    [Test]
    public async Task AKnownDeviceSignsInPastTheEMailsCeilingButNotPastItsClientsLockout()
    {
        var device = ((AuthSession)(await this.Login(Password)).Value!).KnownDevice;

        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var stranger = await this.Login(Password, Numbered(200));
        var known = (AuthSession)(await this.Login(Password, Client with { KnownDevice = device })).Value!;
        var replayed = await this.Login(Password, Numbered(201) with { KnownDevice = device });

        for (var attempt = 0; attempt < 5; attempt++)
            await this.Login("wrong-password-123", Client with { KnownDevice = known.KnownDevice });

        var lockedClient = await this.Login(Password, Client with { KnownDevice = known.KnownDevice });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(stranger.Value, Is.EqualTo(LoginFailure.LockedOut), "the ceiling holds for a browser without the device");
            Assert.That(known.KnownDevice, Is.Not.Null.And.Not.EqualTo(device), "a sign-in replaces the device it presented");
            Assert.That(replayed.Value, Is.EqualTo(LoginFailure.LockedOut), "a replaced device no longer skips the ceiling");
            Assert.That(lockedClient.Value, Is.EqualTo(LoginFailure.LockedOut), "a known device stays under its client's lockout");
        }
    }

    [Test]
    public async Task AKnownDeviceIsLockedOutFromEveryAddressAfterFiveFailures()
    {
        var device = ((AuthSession)(await this.Login(Password)).Value!).KnownDevice;

        for (var attempt = 0; attempt < 5; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt) with { KnownDevice = device });

        var fresh = await this.Login(Password, Numbered(100) with { KnownDevice = device });
        var without = await this.Login(Password, Numbered(101));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fresh.Value, Is.EqualTo(LoginFailure.LockedOut), "a leaked device cookie guesses no faster from many addresses");
            Assert.That(without.Value, Is.TypeOf<AuthSession>(), "the device's lockout leaves other browsers alone");
        }
    }

    [Test]
    public async Task OnlyTheNewestTenDevicesStayKnown()
    {
        var first = ((AuthSession)(await this.Login(Password)).Value!).KnownDevice;

        for (var signIn = 0; signIn < 10; signIn++)
        {
            this.clock.Offset = TimeSpan.FromSeconds(signIn + 1);
            await this.Login(Password);
        }

        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var oldest = await this.Login(Password, Numbered(100) with { KnownDevice = first });

        Assert.That(oldest.Value, Is.EqualTo(LoginFailure.LockedOut), "the eleventh sign-in forgets the oldest device");
    }

    [Test]
    public async Task APasswordChangeForgetsEveryOtherKnownDevice()
    {
        var current = (AuthSession)(await this.Login(Password)).Value!;
        var other = (AuthSession)(await this.Login(Password, OtherClient)).Value!;

        await this.ChangePassword(await this.SessionId(current.RefreshToken), Password, "a-new-password-1", Client with { KnownDevice = current.KnownDevice });

        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var kept = await this.Login("a-new-password-1", Client with { KnownDevice = current.KnownDevice });
        var forgotten = await this.Login("a-new-password-1", OtherClient with { KnownDevice = other.KnownDevice });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(kept.Value, Is.TypeOf<AuthSession>(), "the browser that changed the password stays known");
            Assert.That(forgotten.Value, Is.EqualTo(LoginFailure.LockedOut), "every other device is forgotten");
        }
    }

    [Test]
    public async Task AttemptsOfALockedOutClientDoNotCountTowardsTheEMailsCeiling()
    {
        for (var attempt = 0; attempt < 10; attempt++)
            await this.Login("wrong-password-123");

        var other = await this.Login(Password, OtherClient);

        Assert.That(other.Value, Is.TypeOf<AuthSession>(), "only attempts that pass the client's lockout count towards the e-mail's ceiling");
    }

    [Test]
    public async Task ASignInDoesNotCountTowardsTheEMailsCeiling()
    {
        for (var attempt = 0; attempt < 6; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        await this.Login(Password, Numbered(6));
        var seventhFailure = await this.Login("wrong-password-123", Numbered(7));

        Assert.That(seventhFailure.Value, Is.EqualTo(LoginFailure.InvalidCredentials), "the ceiling counts wrong passwords only");
    }

    [Test]
    public async Task ASignInAtTheEMailsCeilingDoesNotLockIt()
    {
        for (var attempt = 0; attempt < 7; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var atTheCeiling = await this.Login(Password, Numbered(7));
        var next = await this.Login(Password, Numbered(8));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(atTheCeiling.Value, Is.TypeOf<AuthSession>());
            Assert.That(next.Value, Is.TypeOf<AuthSession>(), "a sign-in that reaches the ceiling takes back the lock it set");
        }
    }

    [Test]
    public async Task AnAttemptTheEMailsCeilingRefusesDoesNotCountForItsClient()
    {
        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        this.clock.Offset = TimeSpan.FromMinutes(50);

        for (var attempt = 0; attempt < 5; attempt++)
            await this.Login(Password);

        this.clock.Offset = TimeSpan.FromHours(1);
        var afterwards = await this.Login(Password);

        Assert.That(afterwards.Value, Is.TypeOf<AuthSession>(), "attempts the ceiling refuses do not lock their own client");
    }

    [Test]
    public async Task FailuresSpreadOverMoreThanAnHourDoNotLockTheEMail()
    {
        for (var attempt = 0; attempt < 4; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        this.clock.Offset = TimeSpan.FromMinutes(40);

        for (var attempt = 4; attempt < 7; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        this.clock.Offset = TimeSpan.FromMinutes(80);

        for (var attempt = 7; attempt < 10; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var fresh = await this.Login(Password, Numbered(200));

        Assert.That(fresh.Value, Is.TypeOf<AuthSession>(), "the ceiling counts the failures of one hour from its first failure");
    }

    [Test]
    public async Task ASignInLeavesNoWindowOfTheEMailsCeilingBehind()
    {
        var known = await this.FailAfterASignIn(Email);

        await this.SeedTheUser();
        var unknown = await this.FailAfterASignIn("nobody@example.com");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(known.Value, Is.EqualTo(LoginFailure.LockedOut), "the ceiling's window starts at the first failure after a sign-in");
            Assert.That(unknown.Value, Is.EqualTo(known.Value), "the ceiling does not tell a user's e-mail from an unknown one");
        }
    }

    [Test]
    public async Task FailuresOlderThanALockoutAreForgotten()
    {
        for (var attempt = 0; attempt < 4; attempt++)
            await this.Login("wrong-password-123");

        this.clock.Offset = TimeSpan.FromMinutes(16);
        var next = await this.Login("wrong-password-123");

        Assert.That(next.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
    }

    [Test]
    public async Task ASuccessResetsTheFailureCount()
    {
        for (var attempt = 0; attempt < 4; attempt++)
            await this.Login("wrong-password-123");

        await this.Login(Password);
        var next = await this.Login("wrong-password-123");

        Assert.That(next.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
    }

    [Test]
    public async Task ARefreshRotatesAndAReplayOutsideTheGraceEndsTheSession()
    {
        var first = (AuthSession)(await this.Login(Password)).Value!;

        var rotated = await this.Refresh(first.RefreshToken);
        var raced = await this.Refresh(first.RefreshToken);

        this.clock.Offset = TimeSpan.FromSeconds(31);
        var replayed = await this.Refresh(first.RefreshToken);
        var successor = await this.Refresh(((AuthSession)rotated.Value!).RefreshToken);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rotated.Value, Is.TypeOf<AuthSession>());
            Assert.That(raced.Value, Is.EqualTo(RefreshFailure.Raced), "within the grace a spent token is another tab's race");
            Assert.That(replayed.Value, Is.EqualTo(RefreshFailure.Rejected));
            Assert.That(successor.Value, Is.EqualTo(RefreshFailure.Rejected), "a replay ends the whole session");
        }
    }

    [Test]
    public async Task ARotatedTokenWhoseSessionEndedIsRejectedInsideTheGrace()
    {
        var first = (AuthSession)(await this.Login(Password)).Value!;
        var second = (AuthSession)(await this.Refresh(first.RefreshToken)).Value!;

        await this.Use(async auth =>
        {
            await auth.SignOut(second.RefreshToken, CancellationToken.None);
            return 0;
        });
        var replayed = await this.Refresh(first.RefreshToken);

        Assert.That(replayed.Value, Is.EqualTo(RefreshFailure.Rejected), "a signed-out session is no race to retry");
    }

    [Test]
    public async Task TheFailuresKeepNoTypedEMail()
    {
        await this.Use(static async auth => await auth.Login("typed-secret@example.com", "wrong-password-123", Client, CancellationToken.None));

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stored = await context.LoginFailures.Select(static failure => failure.EmailHash).ToListAsync();

        Assert.That(stored, Has.None.Contains("typed-secret"), "whatever was typed into the e-mail field stays unreadable");
    }

    [Test]
    public async Task ARefreshTokenPastItsSessionCeilingIsRejected()
    {
        var session = (AuthSession)(await this.Login(Password)).Value!;

        this.clock.Offset = TimeSpan.FromDays(31);
        var refreshed = await this.Refresh(session.RefreshToken);

        Assert.That(refreshed.Value, Is.EqualTo(RefreshFailure.Rejected), "a refresh token unused for 30 days has expired");
    }

    [Test]
    public async Task APasswordChangeKeepsOnlyTheCurrentSession()
    {
        var current = (AuthSession)(await this.Login(Password)).Value!;
        var other = (AuthSession)(await this.Login(Password)).Value!;
        var currentSessionId = await this.SessionId(current.RefreshToken);

        var wrong = await this.ChangePassword(currentSessionId, "wrong-password-123", "a-new-password-1");
        var changed = await this.ChangePassword(currentSessionId, Password, "a-new-password-1");

        var otherRefresh = await this.Refresh(other.RefreshToken);
        var currentRefresh = await this.Refresh(current.RefreshToken);
        var oldPassword = await this.Login(Password);
        var newPassword = await this.Login("a-new-password-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(wrong, Is.EqualTo(PasswordChangeOutcome.WrongCurrentPassword));
            Assert.That(changed, Is.EqualTo(PasswordChangeOutcome.Changed));
            Assert.That(otherRefresh.Value, Is.EqualTo(RefreshFailure.Rejected), "every other session ends");
            Assert.That(currentRefresh.Value, Is.TypeOf<AuthSession>(), "the session that changed the password keeps going");
            Assert.That(oldPassword.Value, Is.EqualTo(LoginFailure.InvalidCredentials));
            Assert.That(newPassword.Value, Is.TypeOf<AuthSession>());
        }
    }

    [Test]
    public async Task ASignOutEverywhereEndsEverySessionAndForgetsEveryOtherDevice()
    {
        var current = (AuthSession)(await this.Login(Password)).Value!;
        var other = (AuthSession)(await this.Login(Password, OtherClient)).Value!;
        var otherSessionId = await this.SessionId(other.RefreshToken);
        var userId = await this.UserId();

        await this.Use(async auth => await auth.SignOutEverywhere(userId, Client with { KnownDevice = current.KnownDevice }, CancellationToken.None));

        var currentRefresh = await this.Refresh(current.RefreshToken);
        var otherRefresh = await this.Refresh(other.RefreshToken);
        var otherActive = await this.Use(async auth => await auth.IsSessionActive(otherSessionId, CancellationToken.None));

        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var kept = await this.Login(Password, Client with { KnownDevice = current.KnownDevice });
        var forgotten = await this.Login(Password, OtherClient with { KnownDevice = other.KnownDevice });

        using (Assert.EnterMultipleScope())
        {
            Assert.That(currentRefresh.Value, Is.EqualTo(RefreshFailure.Rejected), "the session that asked ends too");
            Assert.That(otherRefresh.Value, Is.EqualTo(RefreshFailure.Rejected), "every other session ends");
            Assert.That(otherActive, Is.False, "an access token of another device stops working at once");
            Assert.That(kept.Value, Is.TypeOf<AuthSession>(), "the browser that asked stays known");
            Assert.That(forgotten.Value, Is.EqualTo(LoginFailure.LockedOut), "every other device is forgotten");
        }
    }

    [Test]
    public async Task WrongCurrentPasswordsCountTowardsTheLockout()
    {
        var session = (AuthSession)(await this.Login(Password)).Value!;
        var sessionId = await this.SessionId(session.RefreshToken);

        var outcomes = new List<PasswordChangeOutcome>();

        for (var attempt = 0; attempt < 5; attempt++)
            outcomes.Add(await this.ChangePassword(sessionId, "wrong-password-123", "a-new-password-1"));

        var login = await this.Login(Password);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcomes[4], Is.EqualTo(PasswordChangeOutcome.LockedOut));
            Assert.That(login.Value, Is.EqualTo(LoginFailure.LockedOut), "a stolen session cannot guess the password past the lockout");
        }
    }

    [Test]
    public async Task WrongCurrentPasswordsOfOneSessionLockItsPasswordChangeFromEveryClient()
    {
        var session = (AuthSession)(await this.Login(Password)).Value!;
        var sessionId = await this.SessionId(session.RefreshToken);

        var outcomes = new List<PasswordChangeOutcome>();

        for (var attempt = 0; attempt < 5; attempt++)
            outcomes.Add(await this.ChangePassword(sessionId, "wrong-password-123", "a-new-password-1", Numbered(attempt)));

        var whileLocked = await this.ChangePassword(sessionId, Password, "a-new-password-1", Numbered(5));

        this.clock.Offset = TimeSpan.FromMinutes(15);
        var afterwards = await this.ChangePassword(sessionId, Password, "a-new-password-1", Numbered(6));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(outcomes.Take(4), Is.All.EqualTo(PasswordChangeOutcome.WrongCurrentPassword));
            Assert.That(outcomes[4], Is.EqualTo(PasswordChangeOutcome.LockedOut), "the fifth wrong current password locks the session's password change");
            Assert.That(whileLocked, Is.EqualTo(PasswordChangeOutcome.LockedOut), "a new address does not reopen a locked session's password change");
            Assert.That(afterwards, Is.EqualTo(PasswordChangeOutcome.Changed));
        }
    }

    [Test]
    public async Task WrongCurrentPasswordsDoNotCountTowardsTheEMailsCeiling()
    {
        for (var session = 0; session < 2; session++)
        {
            var signedIn = (AuthSession)(await this.Login(Password)).Value!;
            var sessionId = await this.SessionId(signedIn.RefreshToken);

            for (var attempt = 0; attempt < 4; attempt++)
                await this.ChangePassword(sessionId, "wrong-password-123", "a-new-password-1", Numbered((session * 4) + attempt));
        }

        var fresh = await this.Login(Password, Numbered(200));

        Assert.That(fresh.Value, Is.TypeOf<AuthSession>(), "only wrong passwords at sign-in count towards the e-mail's ceiling");
    }

    [Test]
    public async Task APasswordChangeIsNotHeldByTheEMailsCeiling()
    {
        var session = (AuthSession)(await this.Login(Password)).Value!;
        var sessionId = await this.SessionId(session.RefreshToken);

        for (var attempt = 0; attempt < 8; attempt++)
            await this.Login("wrong-password-123", Numbered(attempt));

        var fresh = await this.Login(Password, Numbered(200));
        var changed = await this.ChangePassword(sessionId, Password, "a-new-password-1");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(fresh.Value, Is.EqualTo(LoginFailure.LockedOut));
            Assert.That(changed, Is.EqualTo(PasswordChangeOutcome.Changed), "a signed-in device changes the password while the e-mail is locked");
        }
    }

    [Test]
    public async Task ASignInRehashesAHashOfFewerIterations()
    {
        var old = new PasswordHasher<EvilStock.Data.Entities.User>(Options.Create(new PasswordHasherOptions { IterationCount = 210_000 })).HashPassword(null!, Password);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Users.ExecuteUpdateAsync(setters => setters.SetProperty(static user => user.PasswordHash, old));

        var session = await this.Login(Password);

        var stored = Convert.FromBase64String(await context.Users.Select(static user => user.PasswordHash).SingleAsync());

        using (Assert.EnterMultipleScope())
        {
            Assert.That(session.Value, Is.InstanceOf<AuthSession>());

            // The iteration count follows the format marker and the algorithm.
            Assert.That(BinaryPrimitives.ReadUInt32BigEndian(stored.AsSpan(5)), Is.EqualTo(220_000));
        }
    }

    [Test]
    public async Task ASignInThatOverlapsAPasswordChangeFails()
    {
        await using var change = TestDatabase.CreateContext(this.connectionString);
        await using var transaction = await change.Database.BeginTransactionAsync();
        await LockTheUser(change);

        var login = this.Login(Password);
        await Task.Delay(TimeSpan.FromMilliseconds(300), TimeProvider.System);
        var waited = !login.IsCompleted;

        await change.Users.ExecuteUpdateAsync(static setters => setters.SetProperty(static user => user.PasswordHash, "changed"));
        await transaction.CommitAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waited, Is.True, "a sign-in waits for a password change in progress");
            Assert.That((await login).Value, Is.EqualTo(LoginFailure.InvalidCredentials), "a password changed during the verification wins");
        }
    }

    [Test]
    public async Task ARefreshThatOverlapsARevocationIsEnded()
    {
        var session = (AuthSession)(await this.Login(Password)).Value!;

        await using var revocation = TestDatabase.CreateContext(this.connectionString);
        await using var transaction = await revocation.Database.BeginTransactionAsync();
        await LockTheUser(revocation);

        var refresh = this.Refresh(session.RefreshToken);
        await Task.Delay(TimeSpan.FromMilliseconds(300), TimeProvider.System);
        var waited = !refresh.IsCompleted;

        await revocation.RefreshTokens.ExecuteUpdateAsync(static setters => setters.SetProperty(static token => token.RevokedAt, DateTime.UtcNow));
        await transaction.CommitAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(waited, Is.True, "a refresh waits for a revocation in progress");
            Assert.That((await refresh).Value, Is.Not.TypeOf<AuthSession>(), "a revoked session gets no replacement token");
        }
    }

    private static async Task LockTheUser(ApplicationDbContext context)
    {
        await context.Database.SqlQuery<string>($"""SELECT "PasswordHash" AS "Value" FROM "Users" FOR UPDATE""").ToListAsync();
    }

    private static ClientInfo Numbered(int client)
    {
        return new ClientInfo { IpAddress = string.Create(CultureInfo.InvariantCulture, $"203.0.113.{client + 1}") };
    }

    /// <summary>
    /// A sign-in from the default client, then eight wrong passwords from other clients: four after 30 minutes and
    /// four after 61. Returns the answer to the eighth.
    /// </summary>
    private async Task<LoginResult> FailAfterASignIn(string email)
    {
        await this.Login(Password);

        this.clock.Offset = TimeSpan.FromMinutes(30);

        for (var attempt = 0; attempt < 4; attempt++)
            await this.Use(async auth => await auth.Login(email, "wrong-password-123", Numbered(attempt), CancellationToken.None));

        this.clock.Offset = TimeSpan.FromMinutes(61);

        for (var attempt = 4; attempt < 7; attempt++)
            await this.Use(async auth => await auth.Login(email, "wrong-password-123", Numbered(attempt), CancellationToken.None));

        return await this.Use(async auth => await auth.Login(email, "wrong-password-123", Numbered(7), CancellationToken.None));
    }

    private async Task<LoginResult> Login(string password, ClientInfo? client = null)
    {
        return await this.Use(async auth => await auth.Login(Email, password, client ?? Client, CancellationToken.None));
    }

    private async Task<RefreshResult> Refresh(string refreshToken)
    {
        return await this.Use(async auth => await auth.Refresh(refreshToken, Client, CancellationToken.None));
    }

    private async Task<PasswordChangeOutcome> ChangePassword(Guid authSessionId, string current, string replacement, ClientInfo? client = null)
    {
        var userId = await this.UserId();

        return await this.Use(
            async auth => await auth.ChangePassword(userId, authSessionId, new PasswordChange { CurrentPassword = current, NewPassword = replacement }, client ?? Client, CancellationToken.None));
    }

    private async Task<Guid> UserId()
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.Users.Select(static user => user.Id).SingleAsync();
    }

    private async Task<Guid> SessionId(string refreshToken)
    {
        var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await context.RefreshTokens
            .Where(token => token.TokenHash == hash)
            .Select(static token => token.AuthSessionId)
            .SingleAsync();
    }

    private async Task<T> Use<T>(Func<IAuthService, Task<T>> action)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        return await action(this.CreateService(context));
    }

    private async Task Use(Func<IAuthService, Task> action)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);

        await action(this.CreateService(context));
    }

    private AuthService CreateService(ApplicationDbContext context)
    {
        var options = new AuthOptions
        {
            Jwt = new()
            {
                Issuer = "EvilStock",
                Audience = "EvilStock",
                AccessTokenExpiration = TimeSpan.FromMinutes(15),
                Key = "testing-only-signing-key-0123456789abcdef",
            },
            RefreshToken = new() { Expiration = TimeSpan.FromDays(30), SessionExpiration = TimeSpan.FromDays(90) },
            Lockout = new() { MaxFailedAttempts = 5, Duration = TimeSpan.FromMinutes(15), MaxFailedAttemptsPerEmail = 8, EmailDuration = TimeSpan.FromHours(1) },
            Seed = new() { Email = Email, Password = Password },
        };

        return new AuthService(context, new PostgresDistributedLock(context, TestUserContext.Default()), Options.Create(options), this.clock, NullLogger<AuthService>.Instance);
    }
}

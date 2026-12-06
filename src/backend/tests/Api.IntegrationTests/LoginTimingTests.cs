using System.Diagnostics;
using System.Net;

namespace Api.IntegrationTests;

// Timing comparisons only hold on a machine that isn't busy with other tests, so this collection
// runs after the parallel ones, on its own.
[CollectionDefinition(nameof(LoginTimingTests), DisableParallelization = true)]
public sealed class LoginTimingCollection;

[Collection(nameof(LoginTimingTests))]
public sealed class LoginTimingTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public LoginTimingTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // A response much faster than a wrong password would tell that the email is not registered, or
    // that the account is locked. Measured in turns so a slow moment on the machine affects all alike,
    // and compared by median with a wide margin: hashing makes the gap tens of milliseconds.
    [Fact]
    public async Task Login_UnknownEmailAndLockedAccount_TakeAboutAsLongAsAWrongPassword()
    {
        var store = await _factory.ProvisionStoreAsync();
        var registered = await _factory.CreateUserAsync(store);
        var locked = await _factory.CreateUserAsync(store);
        var session = await ApiSession.StartAsync(_client);
        for (var attempt = 0; attempt < 5; attempt++)
            await session.LoginAsync(locked.Email, "WrongPassword1!");

        var wrongPassword = new List<TimeSpan>();
        var unknownEmail = new List<TimeSpan>();
        var lockedAccount = new List<TimeSpan>();

        // Four rounds keep the registered account one failure short of its own lockout.
        for (var round = 0; round < 4; round++)
        {
            wrongPassword.Add(await TimeFailedLoginAsync(session, registered.Email));
            unknownEmail.Add(await TimeFailedLoginAsync(session, $"unknown-{Guid.NewGuid():N}@example.com"));
            lockedAccount.Add(await TimeFailedLoginAsync(session, locked.Email));
        }

        var wrongPasswordMedian = Median(wrongPassword);
        Assert.True(Median(unknownEmail) > wrongPasswordMedian / 2,
            $"Unknown email took {Median(unknownEmail):F1} ms against {wrongPasswordMedian:F1} ms for a wrong password.");
        Assert.True(Median(lockedAccount) > wrongPasswordMedian / 2,
            $"Locked account took {Median(lockedAccount):F1} ms against {wrongPasswordMedian:F1} ms for a wrong password.");
    }

    private static async Task<TimeSpan> TimeFailedLoginAsync(ApiSession session, string email)
    {
        var stopwatch = Stopwatch.StartNew();
        var response = await session.LoginAsync(email, "WrongPassword1!");
        stopwatch.Stop();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return stopwatch.Elapsed;
    }

    private static double Median(List<TimeSpan> durations) =>
        durations.Order().ElementAt(durations.Count / 2).TotalMilliseconds;
}

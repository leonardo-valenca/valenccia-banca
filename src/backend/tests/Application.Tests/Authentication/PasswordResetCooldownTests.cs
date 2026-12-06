using Application.Authentication;

namespace Application.Tests.Authentication;

public class PasswordResetCooldownTests
{
    private readonly ManualTimeProvider _clock = new();
    private readonly PasswordResetCooldown _sut;

    public PasswordResetCooldownTests()
    {
        _sut = new PasswordResetCooldown(_clock);
    }

    [Fact]
    public void TryStart_AgainWithinThePeriod_IsRefused()
    {
        var userId = Guid.NewGuid();
        Assert.True(_sut.TryStart(userId));

        _clock.Advance(PasswordResetCooldown.Period - TimeSpan.FromSeconds(1));

        Assert.False(_sut.TryStart(userId));
    }

    [Fact]
    public void TryStart_OnceThePeriodHasPassed_IsAllowedAndStartsANewPeriod()
    {
        var userId = Guid.NewGuid();
        Assert.True(_sut.TryStart(userId));

        _clock.Advance(PasswordResetCooldown.Period);

        Assert.True(_sut.TryStart(userId));
        Assert.False(_sut.TryStart(userId));
    }

    [Fact]
    public void TryStart_ForAnotherUser_IsNotAffected()
    {
        Assert.True(_sut.TryStart(Guid.NewGuid()));

        Assert.True(_sut.TryStart(Guid.NewGuid()));
    }
}

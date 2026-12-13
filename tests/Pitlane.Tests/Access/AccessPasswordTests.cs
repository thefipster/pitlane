using Pitlane.Application.Access;

namespace Pitlane.Tests.Access;

public class AccessPasswordTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void No_password_configured_means_login_is_not_required(string? configured)
    {
        Assert.False(AccessPassword.FromConfiguration(configured).IsRequired);
    }

    [Fact]
    public void A_configured_password_requires_login()
    {
        Assert.True(AccessPassword.FromConfiguration("hunter2").IsRequired);
    }

    [Fact]
    public void The_configured_password_is_accepted()
    {
        Assert.True(AccessPassword.FromConfiguration("hunter2").Verify("hunter2"));
    }

    [Theory]
    [InlineData("hunter3")]
    [InlineData("Hunter2")]
    [InlineData("hunter2 ")]
    [InlineData("hunter")]
    [InlineData("a much longer attempt than the password")]
    [InlineData("")]
    [InlineData(null)]
    public void Any_other_attempt_is_rejected(string? attempt)
    {
        Assert.False(AccessPassword.FromConfiguration("hunter2").Verify(attempt));
    }

    [Fact]
    public void Surrounding_whitespace_in_the_configured_password_is_significant()
    {
        var password = AccessPassword.FromConfiguration(" pit lane ");

        Assert.True(password.Verify(" pit lane "));
        Assert.False(password.Verify("pit lane"));
    }

    [Fact]
    public void Without_a_configured_password_no_attempt_is_accepted()
    {
        // Nothing to log in to: the login page is never needed, so it must not hand out sessions.
        Assert.False(AccessPassword.FromConfiguration(null).Verify(""));
    }
}

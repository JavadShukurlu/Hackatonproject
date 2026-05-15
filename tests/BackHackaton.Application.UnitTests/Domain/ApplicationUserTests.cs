using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.UnitTests.Domain;

public class ApplicationUserTests
{
    [Theory]
    [InlineData("Ali", "Aliyev", "Ali Aliyev")]
    [InlineData("Ali", "", "Ali")]
    [InlineData("", "Aliyev", "Aliyev")]
    [InlineData("", "", "")]
    public void FullName_ShouldConcatenateFirstAndLastName(string first, string last, string expected)
    {
        var user = new ApplicationUser { FirstName = first, LastName = last };

        user.FullName.Should().Be(expected);
    }
}

public class EmailVerificationTests
{
    [Fact]
    public void IsValid_WhenNotUsedAndNotExpired_ReturnsTrue()
    {
        var v = new EmailVerification { IsUsed = false, ExpiresAt = DateTime.UtcNow.AddHours(1) };
        v.IsValid.Should().BeTrue();
    }

    [Fact]
    public void IsValid_WhenUsed_ReturnsFalse()
    {
        var v = new EmailVerification { IsUsed = true, ExpiresAt = DateTime.UtcNow.AddHours(1) };
        v.IsValid.Should().BeFalse();
    }

    [Fact]
    public void IsValid_WhenExpired_ReturnsFalse()
    {
        var v = new EmailVerification { IsUsed = false, ExpiresAt = DateTime.UtcNow.AddHours(-1) };
        v.IsValid.Should().BeFalse();
    }
}

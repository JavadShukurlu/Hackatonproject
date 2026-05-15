using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.UnitTests.Helpers;
using BackHackaton.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackHackaton.Application.UnitTests.Auth;

public class ResetPasswordCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly ResetPasswordCommandHandler _sut;

    public ResetPasswordCommandHandlerTests()
    {
        _userManager = MockHelpers.MockUserManager();
        _sut = new ResetPasswordCommandHandler(_userManager.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ShouldFail()
    {
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync((ApplicationUser?)null);

        var result = await _sut.Handle(new ResetPasswordCommand("x@x.com", "t", "P@ssw0rd!"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Invalid request.");
    }

    [Fact]
    public async Task Handle_WhenResetFails_ShouldReturnFirstError()
    {
        var user = new ApplicationUser { Email = "x@x.com" };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.ResetPasswordAsync(user, "t", "P@ssw0rd!"))
            .ReturnsAsync(IdentityResult.Failed(
                new IdentityError { Description = "Invalid token" },
                new IdentityError { Description = "Other" }));

        var result = await _sut.Handle(new ResetPasswordCommand("x@x.com", "t", "P@ssw0rd!"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Invalid token");
    }

    [Fact]
    public async Task Handle_WhenResetSucceeds_ShouldUpdateSecurityStampAndReturnSuccess()
    {
        var user = new ApplicationUser { Email = "x@x.com" };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.ResetPasswordAsync(user, "t", "P@ssw0rd!")).ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(m => m.UpdateSecurityStampAsync(user)).ReturnsAsync(IdentityResult.Success);

        var result = await _sut.Handle(new ResetPasswordCommand("x@x.com", "t", "P@ssw0rd!"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _userManager.Verify(m => m.UpdateSecurityStampAsync(user), Times.Once);
    }
}

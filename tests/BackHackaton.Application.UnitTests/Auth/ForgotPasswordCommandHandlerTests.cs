using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.UnitTests.Helpers;
using BackHackaton.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackHackaton.Application.UnitTests.Auth;

public class ForgotPasswordCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IEmailService> _emailService;
    private readonly ForgotPasswordCommandHandler _sut;

    public ForgotPasswordCommandHandlerTests()
    {
        _userManager = MockHelpers.MockUserManager();
        _emailService = new Mock<IEmailService>();
        _sut = new ForgotPasswordCommandHandler(_userManager.Object, _emailService.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ShouldReturnSuccessAndNotSendEmail()
    {
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync((ApplicationUser?)null);

        var result = await _sut.Handle(new ForgotPasswordCommand("x@x.com"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _emailService.Verify(e => e.SendPasswordResetAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenUserInactive_ShouldNotSendEmail()
    {
        var user = new ApplicationUser { Email = "x@x.com", IsActive = false };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);

        var result = await _sut.Handle(new ForgotPasswordCommand("x@x.com"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _emailService.Verify(e => e.SendPasswordResetAsync(
            It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenUserActive_ShouldGenerateTokenAndSendEmail()
    {
        var user = new ApplicationUser { Email = "x@x.com", FirstName = "A", LastName = "B", IsActive = true };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.GeneratePasswordResetTokenAsync(user)).ReturnsAsync("reset-token");

        var result = await _sut.Handle(new ForgotPasswordCommand("x@x.com"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _emailService.Verify(e => e.SendPasswordResetAsync(
            "x@x.com", "A B", "reset-token", It.IsAny<CancellationToken>()), Times.Once);
    }
}

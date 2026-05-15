using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.UnitTests.Helpers;
using BackHackaton.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackHackaton.Application.UnitTests.Auth;

public class RegisterCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IJwtService> _jwtService;
    private readonly Mock<IUnitOfWork> _unitOfWork;
    private readonly Mock<IEmailService> _emailService;
    private readonly Mock<IRepository<EmailVerification>> _emailVerifications;
    private readonly Mock<IRepository<RefreshToken>> _refreshTokens;
    private readonly RegisterCommandHandler _sut;

    public RegisterCommandHandlerTests()
    {
        _userManager = MockHelpers.MockUserManager();
        _jwtService = new Mock<IJwtService>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _emailService = new Mock<IEmailService>();
        _emailVerifications = new Mock<IRepository<EmailVerification>>();
        _refreshTokens = new Mock<IRepository<RefreshToken>>();

        _unitOfWork.SetupGet(u => u.EmailVerifications).Returns(_emailVerifications.Object);
        _unitOfWork.SetupGet(u => u.RefreshTokens).Returns(_refreshTokens.Object);

        _sut = new RegisterCommandHandler(
            _userManager.Object,
            _jwtService.Object,
            _unitOfWork.Object,
            _emailService.Object);
    }

    private static RegisterCommand ValidCommand() =>
        new("Ali", "Aliyev", "ali@test.com", "P@ssw0rd!");

    [Fact]
    public async Task Handle_WhenEmailAlreadyRegistered_ShouldReturnFailure()
    {
        _userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>()))
            .ReturnsAsync(new ApplicationUser { Email = "ali@test.com" });

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Email already registered.");
        _userManager.Verify(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenIdentityCreateFails_ShouldReturnFailureWithErrors()
    {
        _userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Weak password" }));

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().Contain("Weak password");
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenValid_ShouldCreateUserAssignRoleAndReturnTokens()
    {
        _userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
            .ReturnsAsync(IdentityResult.Success);

        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<ApplicationUser>())).Returns("access");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh");
        _jwtService.Setup(j => j.GetJtiFromToken(It.IsAny<string>())).Returns("jti-1");

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.StatusCode.Should().Be(201);
        result.Data.Should().NotBeNull();
        result.Data!.AccessToken.Should().Be("access");
        result.Data.RefreshToken.Should().Be("refresh");
        result.Data.User.Email.Should().Be("ali@test.com");

        _userManager.Verify(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"), Times.Once);
        _emailVerifications.Verify(r => r.AddAsync(It.IsAny<EmailVerification>(), It.IsAny<CancellationToken>()), Times.Once);
        _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _emailService.Verify(e => e.SendEmailVerificationAsync(
            "ali@test.com", It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
        _emailService.Verify(e => e.SendWelcomeEmailAsync(
            "ali@test.com", It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Once);
    }
}

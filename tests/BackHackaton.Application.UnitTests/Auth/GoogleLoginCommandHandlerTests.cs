using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.UnitTests.Helpers;
using BackHackaton.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackHackaton.Application.UnitTests.Auth;

public class GoogleLoginCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IJwtService> _jwtService;
    private readonly Mock<IUnitOfWork> _unitOfWork;
    private readonly Mock<IGoogleAuthService> _googleAuthService;
    private readonly Mock<IRepository<RefreshToken>> _refreshTokens;
    private readonly Mock<IRepository<UserSession>> _sessions;
    private readonly GoogleLoginCommandHandler _sut;

    public GoogleLoginCommandHandlerTests()
    {
        _userManager = MockHelpers.MockUserManager();
        _jwtService = new Mock<IJwtService>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _googleAuthService = new Mock<IGoogleAuthService>();
        _refreshTokens = new Mock<IRepository<RefreshToken>>();
        _sessions = new Mock<IRepository<UserSession>>();

        _unitOfWork.SetupGet(u => u.RefreshTokens).Returns(_refreshTokens.Object);
        _unitOfWork.SetupGet(u => u.Sessions).Returns(_sessions.Object);

        _refreshTokens
            .Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<RefreshToken, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Empty<RefreshToken>());

        _sut = new GoogleLoginCommandHandler(
            _userManager.Object,
            _jwtService.Object,
            _unitOfWork.Object,
            _googleAuthService.Object);
    }

    private static GoogleLoginCommand ValidCommand() => new("google-id-token");

    private static GoogleUserInfo ValidGoogleUser() => new(
        GoogleId: "google-sub-123",
        Email: "ali@gmail.com",
        FirstName: "Ali",
        LastName: "Aliyev",
        AvatarUrl: "https://photo.url",
        EmailVerified: true);

    [Fact]
    public async Task Handle_WhenGoogleTokenInvalid_ShouldReturnUnauthorized()
    {
        _googleAuthService.Setup(g => g.VerifyIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((GoogleUserInfo?)null);

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
        _userManager.Verify(m => m.FindByLoginAsync(It.IsAny<string>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenNewUser_ShouldCreateUserLinkLoginAndReturnTokens()
    {
        _googleAuthService.Setup(g => g.VerifyIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidGoogleUser());

        _userManager.Setup(m => m.FindByLoginAsync("Google", "google-sub-123"))
            .ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.FindByEmailAsync("ali@gmail.com"))
            .ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(m => m.AddLoginAsync(It.IsAny<ApplicationUser>(), It.IsAny<UserLoginInfo>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<ApplicationUser>())).Returns("access");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh");
        _jwtService.Setup(j => j.GetJtiFromToken(It.IsAny<string>())).Returns("jti-1");

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.AccessToken.Should().Be("access");
        result.Data.User.Email.Should().Be("ali@gmail.com");
        result.Data.User.IsEmailVerified.Should().BeTrue();

        _userManager.Verify(m => m.CreateAsync(It.IsAny<ApplicationUser>()), Times.Once);
        _userManager.Verify(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"), Times.Once);
        _userManager.Verify(m => m.AddLoginAsync(It.IsAny<ApplicationUser>(),
            It.Is<UserLoginInfo>(l => l.LoginProvider == "Google" && l.ProviderKey == "google-sub-123")), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenExistingUserFoundByLogin_ShouldSkipCreateAndReturnTokens()
    {
        var existingUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "ali@gmail.com",
            FirstName = "Ali",
            LastName = "Aliyev",
            IsActive = true
        };

        _googleAuthService.Setup(g => g.VerifyIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidGoogleUser());
        _userManager.Setup(m => m.FindByLoginAsync("Google", "google-sub-123"))
            .ReturnsAsync(existingUser);
        _userManager.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<ApplicationUser>())).Returns("access");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh");
        _jwtService.Setup(j => j.GetJtiFromToken(It.IsAny<string>())).Returns("jti-1");

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _userManager.Verify(m => m.CreateAsync(It.IsAny<ApplicationUser>()), Times.Never);
        _userManager.Verify(m => m.AddLoginAsync(It.IsAny<ApplicationUser>(), It.IsAny<UserLoginInfo>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenExistingEmailButNoGoogleLink_ShouldLinkLoginAndReturnTokens()
    {
        var existingUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "ali@gmail.com",
            FirstName = "Ali",
            LastName = "Aliyev",
            IsActive = true
        };

        _googleAuthService.Setup(g => g.VerifyIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidGoogleUser());
        _userManager.Setup(m => m.FindByLoginAsync("Google", "google-sub-123"))
            .ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.FindByEmailAsync("ali@gmail.com"))
            .ReturnsAsync(existingUser);
        _userManager.Setup(m => m.AddLoginAsync(It.IsAny<ApplicationUser>(), It.IsAny<UserLoginInfo>()))
            .ReturnsAsync(IdentityResult.Success);
        _userManager.Setup(m => m.UpdateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Success);

        _jwtService.Setup(j => j.GenerateAccessToken(It.IsAny<ApplicationUser>())).Returns("access");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh");
        _jwtService.Setup(j => j.GetJtiFromToken(It.IsAny<string>())).Returns("jti-1");

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        _userManager.Verify(m => m.CreateAsync(It.IsAny<ApplicationUser>()), Times.Never);
        _userManager.Verify(m => m.AddLoginAsync(It.IsAny<ApplicationUser>(),
            It.Is<UserLoginInfo>(l => l.LoginProvider == "Google")), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenUserIsDeactivated_ShouldReturnForbidden()
    {
        var deactivatedUser = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            Email = "ali@gmail.com",
            IsActive = false
        };

        _googleAuthService.Setup(g => g.VerifyIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidGoogleUser());
        _userManager.Setup(m => m.FindByLoginAsync("Google", "google-sub-123"))
            .ReturnsAsync(deactivatedUser);

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(403);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_WhenCreateUserFails_ShouldReturnFailure()
    {
        _googleAuthService.Setup(g => g.VerifyIdTokenAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(ValidGoogleUser());
        _userManager.Setup(m => m.FindByLoginAsync("Google", "google-sub-123"))
            .ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.FindByEmailAsync("ali@gmail.com"))
            .ReturnsAsync((ApplicationUser?)null);
        _userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Username taken" }));

        var result = await _sut.Handle(ValidCommand(), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Errors.Should().Contain("Username taken");
    }
}

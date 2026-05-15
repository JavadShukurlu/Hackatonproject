using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.UnitTests.Helpers;
using BackHackaton.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackHackaton.Application.UnitTests.Auth;

public class LoginCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IJwtService> _jwtService;
    private readonly Mock<IUnitOfWork> _unitOfWork;
    private readonly Mock<ITwoFactorService> _twoFactorService;
    private readonly Mock<IRepository<RefreshToken>> _refreshTokens;
    private readonly Mock<IRepository<UserSession>> _sessions;
    private readonly Mock<IRepository<ActivityLog>> _activityLogs;
    private readonly LoginCommandHandler _sut;

    public LoginCommandHandlerTests()
    {
        _userManager = MockHelpers.MockUserManager();
        _jwtService = new Mock<IJwtService>();
        _unitOfWork = new Mock<IUnitOfWork>();
        _twoFactorService = new Mock<ITwoFactorService>();
        _refreshTokens = new Mock<IRepository<RefreshToken>>();
        _sessions = new Mock<IRepository<UserSession>>();
        _activityLogs = new Mock<IRepository<ActivityLog>>();

        _unitOfWork.SetupGet(u => u.RefreshTokens).Returns(_refreshTokens.Object);
        _unitOfWork.SetupGet(u => u.Sessions).Returns(_sessions.Object);
        _unitOfWork.SetupGet(u => u.ActivityLogs).Returns(_activityLogs.Object);

        _refreshTokens.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<RefreshToken, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken>());

        _sut = new LoginCommandHandler(
            _userManager.Object,
            _jwtService.Object,
            _unitOfWork.Object,
            _twoFactorService.Object);
    }

    [Fact]
    public async Task Handle_WhenUserNotFound_ShouldReturnUnauthorized()
    {
        _userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);

        var result = await _sut.Handle(new LoginCommand("x@x.com", "pw"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
        _activityLogs.Verify(r => r.AddAsync(It.IsAny<ActivityLog>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenPasswordInvalid_ShouldReturnUnauthorized()
    {
        var user = new ApplicationUser { Email = "x@x.com", IsActive = true };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "pw")).ReturnsAsync(false);

        var result = await _sut.Handle(new LoginCommand("x@x.com", "pw"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task Handle_WhenUserInactive_ShouldReturnForbidden()
    {
        var user = new ApplicationUser { Email = "x@x.com", IsActive = false };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "pw")).ReturnsAsync(true);

        var result = await _sut.Handle(new LoginCommand("x@x.com", "pw"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(403);
    }

    [Fact]
    public async Task Handle_When2FAEnabledAndNoCode_ShouldReturn428()
    {
        var user = new ApplicationUser
        {
            Email = "x@x.com",
            IsActive = true,
            TwoFactorEnabled = true,
            IsTwoFactorSetup = true,
            TwoFactorSecretKey = "secret"
        };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "pw")).ReturnsAsync(true);

        var result = await _sut.Handle(new LoginCommand("x@x.com", "pw"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(428);
    }

    [Fact]
    public async Task Handle_When2FACodeInvalid_ShouldReturnUnauthorized()
    {
        var user = new ApplicationUser
        {
            Email = "x@x.com",
            IsActive = true,
            TwoFactorEnabled = true,
            IsTwoFactorSetup = true,
            TwoFactorSecretKey = "secret"
        };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "pw")).ReturnsAsync(true);
        _twoFactorService.Setup(t => t.ValidateTotp("secret", "000000")).Returns(false);

        var result = await _sut.Handle(new LoginCommand("x@x.com", "pw", "000000"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.StatusCode.Should().Be(401);
    }

    [Fact]
    public async Task Handle_WhenCredentialsValid_ShouldReturnTokensAndCreateSession()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "x@x.com", IsActive = true, FirstName = "A", LastName = "B" };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "pw")).ReturnsAsync(true);
        _userManager.Setup(m => m.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

        _jwtService.Setup(j => j.GenerateAccessToken(user)).Returns("access");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh");
        _jwtService.Setup(j => j.GetJtiFromToken("access")).Returns("jti-1");

        var result = await _sut.Handle(new LoginCommand("x@x.com", "pw", null, "127.0.0.1", "UA"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        result.Data!.AccessToken.Should().Be("access");
        result.Data.RefreshToken.Should().Be("refresh");
        user.LastLoginAt.Should().NotBeNull();
        _sessions.Verify(s => s.AddAsync(It.IsAny<UserSession>(), It.IsAny<CancellationToken>()), Times.Once);
        _refreshTokens.Verify(r => r.AddAsync(It.IsAny<RefreshToken>(), It.IsAny<CancellationToken>()), Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenCredentialsValid_ShouldRevokeExistingRefreshTokens()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "x@x.com", IsActive = true, FirstName = "A", LastName = "B" };
        var oldToken = new RefreshToken { UserId = user.Id, IsRevoked = false };
        _userManager.Setup(m => m.FindByEmailAsync("x@x.com")).ReturnsAsync(user);
        _userManager.Setup(m => m.CheckPasswordAsync(user, "pw")).ReturnsAsync(true);
        _userManager.Setup(m => m.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);
        _refreshTokens.Setup(r => r.FindAsync(It.IsAny<System.Linq.Expressions.Expression<Func<RefreshToken, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RefreshToken> { oldToken });

        _jwtService.Setup(j => j.GenerateAccessToken(user)).Returns("access");
        _jwtService.Setup(j => j.GenerateRefreshToken()).Returns("refresh");
        _jwtService.Setup(j => j.GetJtiFromToken("access")).Returns("jti-1");

        await _sut.Handle(new LoginCommand("x@x.com", "pw"), CancellationToken.None);

        oldToken.IsRevoked.Should().BeTrue();
    }
}

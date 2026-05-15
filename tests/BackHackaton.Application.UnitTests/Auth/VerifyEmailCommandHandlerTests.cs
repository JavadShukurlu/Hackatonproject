using BackHackaton.Application.Auth.Commands;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.UnitTests.Helpers;
using BackHackaton.Domain.Entities;
using Microsoft.AspNetCore.Identity;

namespace BackHackaton.Application.UnitTests.Auth;

public class VerifyEmailCommandHandlerTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManager;
    private readonly Mock<IUnitOfWork> _unitOfWork;
    private readonly Mock<IRepository<EmailVerification>> _repo;
    private readonly VerifyEmailCommandHandler _sut;

    public VerifyEmailCommandHandlerTests()
    {
        _userManager = MockHelpers.MockUserManager();
        _unitOfWork = new Mock<IUnitOfWork>();
        _repo = new Mock<IRepository<EmailVerification>>();
        _unitOfWork.SetupGet(u => u.EmailVerifications).Returns(_repo.Object);
        _sut = new VerifyEmailCommandHandler(_userManager.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task Handle_WhenTokenNotFound_ShouldFail()
    {
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<EmailVerification, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EmailVerification?)null);

        var result = await _sut.Handle(new VerifyEmailCommand("token"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Contain("Invalid");
    }

    [Fact]
    public async Task Handle_WhenTokenExpired_ShouldFail()
    {
        var verification = new EmailVerification
        {
            Token = "t", IsUsed = false, ExpiresAt = DateTime.UtcNow.AddHours(-1)
        };
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<EmailVerification, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(verification);

        var result = await _sut.Handle(new VerifyEmailCommand("t"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenTokenAlreadyUsed_ShouldFail()
    {
        var verification = new EmailVerification
        {
            Token = "t", IsUsed = true, ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<EmailVerification, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(verification);

        var result = await _sut.Handle(new VerifyEmailCommand("t"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
    }

    [Fact]
    public async Task Handle_WhenUserMissing_ShouldFail()
    {
        var verification = new EmailVerification
        {
            UserId = Guid.NewGuid(), Token = "t",
            IsUsed = false, ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<EmailVerification, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(verification);
        _userManager.Setup(m => m.FindByIdAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);

        var result = await _sut.Handle(new VerifyEmailCommand("t"), CancellationToken.None);

        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("User not found.");
    }

    [Fact]
    public async Task Handle_WhenValid_ShouldMarkUserEmailVerified()
    {
        var user = new ApplicationUser { Id = Guid.NewGuid(), Email = "x@x.com", IsEmailVerified = false };
        var verification = new EmailVerification
        {
            UserId = user.Id, Token = "t",
            IsUsed = false, ExpiresAt = DateTime.UtcNow.AddHours(1)
        };
        _repo.Setup(r => r.FirstOrDefaultAsync(It.IsAny<System.Linq.Expressions.Expression<Func<EmailVerification, bool>>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(verification);
        _userManager.Setup(m => m.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        _userManager.Setup(m => m.UpdateAsync(user)).ReturnsAsync(IdentityResult.Success);

        var result = await _sut.Handle(new VerifyEmailCommand("t"), CancellationToken.None);

        result.IsSuccess.Should().BeTrue();
        user.IsEmailVerified.Should().BeTrue();
        user.EmailConfirmed.Should().BeTrue();
        verification.IsUsed.Should().BeTrue();
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}

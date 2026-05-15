namespace BackHackaton.Application.Common.Interfaces;

public record GoogleUserInfo(
    string GoogleId,
    string Email,
    string FirstName,
    string LastName,
    string? AvatarUrl,
    bool EmailVerified);

public interface IGoogleAuthService
{
    Task<GoogleUserInfo?> VerifyIdTokenAsync(string idToken, CancellationToken cancellationToken = default);
}

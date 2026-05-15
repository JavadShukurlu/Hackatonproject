namespace BackHackaton.Application.Auth.DTOs;

public record RegisterRequest(
    string FirstName,
    string LastName,
    string Email,
    string Password,
    string ConfirmPassword
);

public record LoginRequest(
    string Email,
    string Password,
    string? TwoFactorCode = null
);

public record RefreshTokenRequest(
    string AccessToken,
    string RefreshToken
);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(
    string Email,
    string Token,
    string NewPassword,
    string ConfirmPassword
);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmPassword
);

public record VerifyEmailRequest(string Token);

public record Enable2FARequest(string Password);

public record Verify2FASetupRequest(string Code, string SecretKey);

public record Disable2FARequest(string Password, string Code);

public record GoogleLoginRequest(string IdToken);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime AccessTokenExpires,
    DateTime RefreshTokenExpires,
    UserAuthDto User
);

public record TwoFactorSetupResponse(
    string SecretKey,
    string QrCodeUri
);

public record UserAuthDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string Role,
    bool IsEmailVerified,
    bool IsTwoFactorEnabled,
    string? AvatarUrl
);

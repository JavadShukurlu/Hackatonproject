using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Users.DTOs;

public record UserDto(
    Guid Id,
    string FirstName,
    string LastName,
    string Email,
    string? AvatarUrl,
    string? Bio,
    UserRole Role,
    bool IsActive,
    bool IsEmailVerified,
    bool IsTwoFactorEnabled,
    DateTime CreatedAt,
    DateTime? LastLoginAt
);

public record UpdateProfileRequest(
    string? FirstName,
    string? LastName,
    string? Bio
);

public record ChangePasswordRequest(
    string CurrentPassword,
    string NewPassword,
    string ConfirmPassword
);

public record UpdateRoleRequest(Guid UserId, UserRole NewRole);

public record UserStatsDto(
    int TotalUsers,
    int ActiveUsers,
    int NewUsersToday,
    int NewUsersThisWeek,
    int NewUsersThisMonth,
    int VerifiedUsers
);

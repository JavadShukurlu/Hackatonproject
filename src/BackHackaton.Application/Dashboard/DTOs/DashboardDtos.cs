namespace BackHackaton.Application.Dashboard.DTOs;

public record DashboardStatsDto(
    int TotalUsers,
    int ActiveUsers,
    int NewUsersToday,
    int TotalMessages,
    int MessagesToday,
    int TotalFiles,
    long TotalFileSizeBytes,
    int ActiveSessions,
    int TotalNotifications,
    int UnreadNotifications
);

public record AnalyticsDto(
    IEnumerable<DailyStatDto> UserRegistrations,
    IEnumerable<DailyStatDto> MessageActivity,
    IEnumerable<RoleDistributionDto> UserRoleDistribution,
    IEnumerable<ActivityStatDto> RecentActivities
);

public record DailyStatDto(DateTime Date, int Count);

public record RoleDistributionDto(string Role, int Count, double Percentage);

public record ActivityStatDto(
    Guid Id,
    string ActivityType,
    string Description,
    string? UserName,
    string? IpAddress,
    bool IsSuccess,
    DateTime CreatedAt
);

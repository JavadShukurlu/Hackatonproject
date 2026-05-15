using BackHackaton.Domain.Common;

namespace BackHackaton.Domain.Entities;

public class UserSession : BaseEntity
{
    public string SessionToken { get; set; } = string.Empty;
    public string? DeviceInfo { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public DateTime ExpiresAt { get; set; }
    public DateTime LastActivityAt { get; set; } = DateTime.UtcNow;
    public bool IsActive { get; set; } = true;

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public bool IsExpired => ExpiresAt < DateTime.UtcNow;
}

using BackHackaton.Domain.Common;
using BackHackaton.Domain.Enums;

namespace BackHackaton.Domain.Entities;

public class ActivityLog : BaseEntity
{
    public ActivityType ActivityType { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Metadata { get; set; }
    public bool IsSuccess { get; set; } = true;

    public Guid? UserId { get; set; }
    public ApplicationUser? User { get; set; }
}

using BackHackaton.Domain.Common;

namespace BackHackaton.Domain.Entities;

public class EmailVerification : BaseEntity
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public bool IsUsed { get; set; } = false;

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public bool IsValid => !IsUsed && ExpiresAt > DateTime.UtcNow;
}

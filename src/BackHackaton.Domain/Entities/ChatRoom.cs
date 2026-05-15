using BackHackaton.Domain.Common;

namespace BackHackaton.Domain.Entities;

public class ChatRoom : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsPrivate { get; set; } = false;
    public bool IsGroup { get; set; } = false;

    public ICollection<ChatMessage> Messages { get; set; } = new List<ChatMessage>();
    public ICollection<ChatRoomMember> Members { get; set; } = new List<ChatRoomMember>();
}

public class ChatRoomMember : BaseEntity
{
    public Guid RoomId { get; set; }
    public ChatRoom Room { get; set; } = null!;

    public Guid UserId { get; set; }
    public ApplicationUser User { get; set; } = null!;

    public bool IsAdmin { get; set; } = false;
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}

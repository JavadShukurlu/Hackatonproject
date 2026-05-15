using BackHackaton.Domain.Common;

namespace BackHackaton.Domain.Entities;

public class ChatMessage : BaseEntity
{
    public string Content { get; set; } = string.Empty;
    public string? AttachmentUrl { get; set; }
    public MessageType Type { get; set; } = MessageType.Text;
    public bool IsRead { get; set; } = false;
    public bool IsEdited { get; set; } = false;
    public DateTime? EditedAt { get; set; }

    public Guid SenderId { get; set; }
    public ApplicationUser Sender { get; set; } = null!;

    public Guid? RoomId { get; set; }
    public ChatRoom? Room { get; set; }

    public Guid? ReplyToMessageId { get; set; }
    public ChatMessage? ReplyToMessage { get; set; }
}

public enum MessageType
{
    Text = 0,
    Image = 1,
    File = 2,
    System = 3,
    Bot = 4
}

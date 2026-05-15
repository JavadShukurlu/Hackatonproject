using BackHackaton.Domain.Entities;

namespace BackHackaton.Application.Chat.DTOs;

public record ChatMessageDto(
    Guid Id,
    string Content,
    MessageType Type,
    string? AttachmentUrl,
    bool IsRead,
    bool IsEdited,
    DateTime CreatedAt,
    Guid SenderId,
    string SenderName,
    string? SenderAvatarUrl,
    Guid? RoomId,
    Guid? ReplyToMessageId
);

public record ChatRoomDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsPrivate,
    bool IsGroup,
    int MemberCount,
    ChatMessageDto? LastMessage,
    DateTime CreatedAt
);

public record SendMessageRequest(
    Guid RoomId,
    string Content,
    MessageType Type = MessageType.Text,
    Guid? ReplyToMessageId = null
);

public record CreateRoomRequest(
    string Name,
    string? Description,
    bool IsPrivate = false,
    bool IsGroup = false,
    List<Guid>? MemberIds = null
);

public record ChatBotMessageDto(
    string UserMessage,
    string BotResponse,
    DateTime Timestamp
);

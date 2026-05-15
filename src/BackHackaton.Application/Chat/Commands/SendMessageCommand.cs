using MediatR;
using BackHackaton.Application.Chat.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;
using BackHackaton.Domain.Entities;
using BackHackaton.Domain.Enums;

namespace BackHackaton.Application.Chat.Commands;

public record SendMessageCommand(
    Guid SenderId,
    Guid RoomId,
    string Content,
    MessageType Type = MessageType.Text,
    Guid? ReplyToMessageId = null
) : IRequest<Result<ChatMessageDto>>;

public class SendMessageCommandHandler : IRequestHandler<SendMessageCommand, Result<ChatMessageDto>>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly INotificationService _notificationService;

    public SendMessageCommandHandler(IUnitOfWork unitOfWork, INotificationService notificationService)
    {
        _unitOfWork = unitOfWork;
        _notificationService = notificationService;
    }

    public async Task<Result<ChatMessageDto>> Handle(SendMessageCommand request, CancellationToken cancellationToken)
    {
        var room = await _unitOfWork.ChatRooms.GetByIdAsync(request.RoomId, cancellationToken);
        if (room == null) return Result<ChatMessageDto>.NotFound("Chat room not found.");

        var isMember = await _unitOfWork.ChatRoomMembers.ExistsAsync(
            m => m.RoomId == request.RoomId && m.UserId == request.SenderId, cancellationToken);
        if (!isMember) return Result<ChatMessageDto>.Forbidden("You are not a member of this room.");

        var message = new ChatMessage
        {
            SenderId = request.SenderId,
            RoomId = request.RoomId,
            Content = request.Content,
            Type = request.Type,
            ReplyToMessageId = request.ReplyToMessageId
        };

        await _unitOfWork.ChatMessages.AddAsync(message, cancellationToken);

        await _unitOfWork.ActivityLogs.AddAsync(new ActivityLog
        {
            UserId = request.SenderId,
            ActivityType = ActivityType.MessageSent,
            Description = $"Message sent in room {request.RoomId}"
        }, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var members = await _unitOfWork.ChatRoomMembers.FindAsync(
            m => m.RoomId == request.RoomId && m.UserId != request.SenderId, cancellationToken);

        foreach (var member in members)
        {
            await _notificationService.SendToUserAsync(
                member.UserId, "New Message", message.Content,
                NotificationType.ChatMessage, cancellationToken: cancellationToken);
        }

        var dto = new ChatMessageDto(
            message.Id, message.Content, message.Type, message.AttachmentUrl,
            message.IsRead, message.IsEdited, message.CreatedAt,
            message.SenderId, "", null, message.RoomId, message.ReplyToMessageId
        );

        return Result<ChatMessageDto>.Success(dto, 201);
    }
}

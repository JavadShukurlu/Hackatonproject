using MediatR;
using Microsoft.EntityFrameworkCore;
using BackHackaton.Application.Chat.DTOs;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Application.Common.Models;

namespace BackHackaton.Application.Chat.Queries;

public record GetMessagesQuery(Guid RoomId, int PageNumber = 1, int PageSize = 50) : IRequest<Result<PagedResult<ChatMessageDto>>>;

public class GetMessagesQueryHandler : IRequestHandler<GetMessagesQuery, Result<PagedResult<ChatMessageDto>>>
{
    private readonly IUnitOfWork _unitOfWork;

    public GetMessagesQueryHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async Task<Result<PagedResult<ChatMessageDto>>> Handle(GetMessagesQuery request, CancellationToken cancellationToken)
    {
        var query = _unitOfWork.ChatMessages.Query()
            .Where(m => m.RoomId == request.RoomId && !m.IsDeleted)
            .Include(m => m.Sender)
            .OrderByDescending(m => m.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);

        var messages = await query
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = messages.Select(m => new ChatMessageDto(
            m.Id, m.Content, m.Type, m.AttachmentUrl, m.IsRead, m.IsEdited,
            m.CreatedAt, m.SenderId, m.Sender.FullName, m.Sender.AvatarUrl,
            m.RoomId, m.ReplyToMessageId
        ));

        return Result<PagedResult<ChatMessageDto>>.Success(
            PagedResult<ChatMessageDto>.Create(dtos, totalCount, request.PageNumber, request.PageSize));
    }
}

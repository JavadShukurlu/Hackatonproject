using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using BackHackaton.Application.Chat.Commands;
using BackHackaton.Application.Chat.DTOs;
using BackHackaton.Application.Chat.Queries;
using BackHackaton.Application.Common.Interfaces;
using BackHackaton.Domain.Entities;

namespace BackHackaton.API.Controllers;

/// <summary>Chat rooms and messaging</summary>
[Authorize]
public class ChatController : BaseController
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUser;
    private readonly IUnitOfWork _unitOfWork;

    public ChatController(IMediator mediator, ICurrentUserService currentUser, IUnitOfWork unitOfWork)
    {
        _mediator = mediator;
        _currentUser = currentUser;
        _unitOfWork = unitOfWork;
    }

    /// <summary>Get paginated messages for a room</summary>
    [HttpGet("rooms/{roomId:guid}/messages")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMessages(
        Guid roomId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(new GetMessagesQuery(roomId, page, pageSize), ct);
        return HandleResult(result);
    }

    /// <summary>Send a message to a room (REST fallback — prefer SignalR)</summary>
    [HttpPost("rooms/{roomId:guid}/messages")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SendMessage(
        Guid roomId,
        [FromBody] SendMessageRequest request,
        CancellationToken ct)
    {
        var result = await _mediator.Send(new SendMessageCommand(
            _currentUser.UserId!.Value, roomId,
            request.Content, request.Type, request.ReplyToMessageId), ct);
        return HandleResult(result);
    }

    /// <summary>Create a new chat room</summary>
    [HttpPost("rooms")]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> CreateRoom([FromBody] CreateRoomRequest request, CancellationToken ct)
    {
        var room = new ChatRoom
        {
            Name = request.Name,
            Description = request.Description,
            IsPrivate = request.IsPrivate,
            IsGroup = request.IsGroup
        };

        await _unitOfWork.ChatRooms.AddAsync(room, ct);

        var members = (request.MemberIds ?? new List<Guid>())
            .Append(_currentUser.UserId!.Value)
            .Distinct()
            .Select(uid => new ChatRoomMember
            {
                RoomId = room.Id,
                UserId = uid,
                IsAdmin = uid == _currentUser.UserId!.Value
            });

        await _unitOfWork.ChatRoomMembers.AddRangeAsync(members, ct);
        await _unitOfWork.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetMessages), new { roomId = room.Id },
            new { room.Id, room.Name, room.IsPrivate, room.IsGroup, room.CreatedAt });
    }

    /// <summary>List all rooms the current user is a member of</summary>
    [HttpGet("rooms")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMyRooms(CancellationToken ct)
    {
        var userId = _currentUser.UserId!.Value;
        var memberships = await _unitOfWork.ChatRoomMembers.FindAsync(
            m => m.UserId == userId && !m.IsDeleted, ct);
        var roomIds = memberships.Select(m => m.RoomId).ToList();
        var rooms = await _unitOfWork.ChatRooms.FindAsync(r => roomIds.Contains(r.Id), ct);
        return Ok(rooms.Select(r => new { r.Id, r.Name, r.Description, r.IsPrivate, r.IsGroup, r.CreatedAt }));
    }

    /// <summary>Simple chatbot endpoint</summary>
    [HttpPost("bot")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult ChatBot([FromBody] string userMessage)
    {
        var botResponse = GenerateBotResponse(userMessage);
        return Ok(new ChatBotMessageDto(userMessage, botResponse, DateTime.UtcNow));
    }

    private static string GenerateBotResponse(string message)
    {
        var lower = message.ToLower();
        return lower switch
        {
            var m when m.Contains("hello") || m.Contains("hi") => "Hello! How can I help you today?",
            var m when m.Contains("help") => "I'm here to assist. What do you need help with?",
            var m when m.Contains("bye") || m.Contains("goodbye") => "Goodbye! Have a great day!",
            var m when m.Contains("time") => $"The current UTC time is {DateTime.UtcNow:HH:mm:ss}.",
            _ => "I'm still learning! Please try rephrasing your question."
        };
    }
}

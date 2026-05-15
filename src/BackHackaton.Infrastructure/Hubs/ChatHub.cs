using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using BackHackaton.Application.Chat.Commands;
using BackHackaton.Domain.Entities;

namespace BackHackaton.Infrastructure.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IMediator _mediator;

    public ChatHub(IMediator mediator) => _mediator = mediator;

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId != null)
            await Groups.AddToGroupAsync(Context.ConnectionId, $"user:{userId}");

        await base.OnConnectedAsync();
    }

    public async Task JoinRoom(string roomId)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, $"room:{roomId}");
        await Clients.Group($"room:{roomId}").SendAsync("UserJoined", new
        {
            UserId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier),
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        });
    }

    public async Task LeaveRoom(string roomId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"room:{roomId}");
        await Clients.Group($"room:{roomId}").SendAsync("UserLeft", new
        {
            UserId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier),
            RoomId = roomId,
            Timestamp = DateTime.UtcNow
        });
    }

    public async Task SendMessage(Guid roomId, string content, MessageType type = MessageType.Text, Guid? replyToMessageId = null)
    {
        var userIdStr = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userIdStr, out var senderId))
        {
            await Clients.Caller.SendAsync("Error", "Unauthorized");
            return;
        }

        var result = await _mediator.Send(new SendMessageCommand(senderId, roomId, content, type, replyToMessageId));

        if (result.IsSuccess)
            await Clients.Group($"room:{roomId}").SendAsync("ReceiveMessage", result.Data);
        else
            await Clients.Caller.SendAsync("Error", result.Error);
    }

    public async Task TypingStart(string roomId)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        await Clients.OthersInGroup($"room:{roomId}").SendAsync("UserTyping", new { UserId = userId, RoomId = roomId });
    }

    public async Task TypingStop(string roomId)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        await Clients.OthersInGroup($"room:{roomId}").SendAsync("UserStoppedTyping", new { UserId = userId, RoomId = roomId });
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId != null)
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"user:{userId}");

        await base.OnDisconnectedAsync(exception);
    }
}

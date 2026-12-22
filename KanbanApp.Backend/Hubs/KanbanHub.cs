using System.Security.Claims;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace KanbanApp.Backend.Hubs;

[Authorize]
public class KanbanHub(PresenceTracker presenceTracker, ILogger<KanbanHub> logger, IBoardService boardService) : Hub
{
    public async Task JoinBoard(string boardId)
    {
        if (await GetAccessibleBoardIdAsync(boardId) is not { } id) return;

        await Groups.AddToGroupAsync(Context.ConnectionId, BoardGroup.Name(id));
        presenceTracker.UserJoined(id, Context.ConnectionId, UserId, UserName);
        await SendPresenceUpdate(id);
    }

    public async Task LeaveBoard(string boardId)
    {
        if (!int.TryParse(boardId, out var id)) return;

        await Groups.RemoveFromGroupAsync(Context.ConnectionId, BoardGroup.Name(id));
        presenceTracker.UserLeft(id, Context.ConnectionId);
        await SendPresenceUpdate(id);
    }

    public async Task StartEditingCard(string boardId, int cardId)
    {
        if (await GetAccessibleBoardIdAsync(boardId) is not { } id) return;

        await Clients.Board(id).SendAsync("CardEditingStarted", new
        {
            cardId,
            userId = UserId,
            userName = UserName
        });
    }

    public async Task StopEditingCard(string boardId, int cardId)
    {
        if (await GetAccessibleBoardIdAsync(boardId) is not { } id) return;

        await Clients.Board(id).SendAsync("CardEditingStopped", new
        {
            cardId,
            userId = UserId
        });
    }

    public override async Task OnConnectedAsync()
    {
        logger.LogInformation("User {UserId} connected: {ConnectionId}", UserId, Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        foreach (var boardId in presenceTracker.GetBoardsForConnection(Context.ConnectionId))
        {
            presenceTracker.UserLeft(boardId, Context.ConnectionId);
            await SendPresenceUpdate(boardId);
        }
        await base.OnDisconnectedAsync(exception);
    }

    private Task SendPresenceUpdate(int boardId)
        => Clients.Board(boardId).SendAsync(
            "PresenceUpdated",
            presenceTracker.GetUsersOnBoard(boardId).Select(u => new { userId = u.UserId, userName = u.UserName }));

    private async Task<int?> GetAccessibleBoardIdAsync(string boardId)
        => int.TryParse(boardId, out var id) && await boardService.HasAccessAsync(id, UserId) ? id : null;

    private string UserId => Context.User!.GetUserId();
    private string UserName => Context.User?.FindFirstValue(ClaimTypes.Name) ?? string.Empty;
}

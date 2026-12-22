using Microsoft.AspNetCore.SignalR;

namespace KanbanApp.Backend.Hubs;

public static class BoardGroup
{
    public static string Name(int boardId) => $"board-{boardId}";

    public static IClientProxy Board(this IHubClients<IClientProxy> clients, int boardId)
        => clients.Group(Name(boardId));
}

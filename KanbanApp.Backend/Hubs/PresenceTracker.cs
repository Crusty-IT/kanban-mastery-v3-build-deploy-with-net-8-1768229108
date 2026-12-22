namespace KanbanApp.Backend.Hubs;

public class PresenceTracker
{
    private readonly Lock _lock = new();
    private readonly Dictionary<int, Dictionary<string, (string UserId, string UserName)>> _boards = new();

    public void UserJoined(int boardId, string connectionId, string userId, string userName)
    {
        lock (_lock)
        {
            if (!_boards.TryGetValue(boardId, out var connections))
                _boards[boardId] = connections = new();

            connections[connectionId] = (userId, userName);
        }
    }

    public void UserLeft(int boardId, string connectionId)
    {
        lock (_lock)
        {
            if (!_boards.TryGetValue(boardId, out var connections)) return;

            connections.Remove(connectionId);
            if (connections.Count == 0) _boards.Remove(boardId);
        }
    }

    public IReadOnlyList<int> GetBoardsForConnection(string connectionId)
    {
        lock (_lock)
        {
            return _boards
                .Where(b => b.Value.ContainsKey(connectionId))
                .Select(b => b.Key)
                .ToList();
        }
    }

    public IReadOnlyList<(string UserId, string UserName)> GetUsersOnBoard(int boardId)
    {
        lock (_lock)
        {
            return _boards.TryGetValue(boardId, out var connections) ? connections.Values.ToList() : [];
        }
    }
}

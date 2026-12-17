namespace KanbanApp.Backend.Services;

public enum CardChangeType
{
    Created,
    Updated,
    Moved,
    Deleted,
    Assigned
}

public record CardChange(
    CardChangeType Type,
    int BoardId,
    string CardTitle,
    string ActorUserId,
    string? NewAssigneeId = null);

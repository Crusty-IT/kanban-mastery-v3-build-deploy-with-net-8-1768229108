namespace KanbanApp.Backend.Models;

public class PushDevice
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Endpoint { get; set; } = string.Empty;
    public string P256dh { get; set; } = string.Empty;
    public string Auth { get; set; } = string.Empty;
    public bool NotifyCardCreated { get; set; } = true;
    public bool NotifyCardUpdated { get; set; } = true;
    public bool NotifyCardMoved { get; set; } = true;
    public bool NotifyCardDeleted { get; set; } = true;
    public bool NotifyCardAssigned { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public ApplicationUser User { get; set; } = null!;
}

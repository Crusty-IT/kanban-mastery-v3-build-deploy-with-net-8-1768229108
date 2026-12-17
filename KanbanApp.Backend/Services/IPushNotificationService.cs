using KanbanApp.Backend.DTOs;

namespace KanbanApp.Backend.Services;

public interface IPushNotificationService
{
    string? PublicKey { get; }
    Task<PushPreferencesDto> SaveDeviceAsync(string userId, SavePushDeviceDto dto);
    Task DeleteDeviceAsync(string userId, string endpoint);
    Task NotifyBoardMembersAsync(CardChange change, CancellationToken cancellationToken);
}

namespace KanbanApp.Backend.DTOs;

public record PushConfigDto(string? PublicKey);

public record PushKeysDto(string P256dh, string Auth);

public record PushPreferencesDto(
    bool CardCreated,
    bool CardUpdated,
    bool CardMoved,
    bool CardDeleted,
    bool CardAssigned);

public record SavePushDeviceDto(string Endpoint, PushKeysDto Keys, PushPreferencesDto? Preferences = null);

public record DeletePushDeviceDto(string Endpoint);

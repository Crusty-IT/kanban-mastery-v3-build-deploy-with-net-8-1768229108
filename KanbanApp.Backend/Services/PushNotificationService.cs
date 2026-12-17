using System.Net;
using System.Text.Json;
using KanbanApp.Backend.Data;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Models;
using Lib.Net.Http.WebPush;
using Lib.Net.Http.WebPush.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace KanbanApp.Backend.Services;

public class PushNotificationService : IPushNotificationService
{
    private readonly ApplicationDbContext _context;
    private readonly PushServiceClient _pushClient;
    private readonly VapidOptions _vapid;
    private readonly ILogger<PushNotificationService> _logger;

    public PushNotificationService(
        ApplicationDbContext context,
        PushServiceClient pushClient,
        IOptions<VapidOptions> vapid,
        ILogger<PushNotificationService> logger)
    {
        _context = context;
        _pushClient = pushClient;
        _pushClient.AutoRetryAfter = false;
        _vapid = vapid.Value;
        _logger = logger;
    }

    public string? PublicKey => _vapid.IsConfigured ? _vapid.PublicKey : null;

    public async Task<PushPreferencesDto> SaveDeviceAsync(string userId, SavePushDeviceDto dto)
    {
        try
        {
            return await AddOrUpdateDeviceAsync(userId, dto);
        }
        catch (DbUpdateException)
        {
            _context.ChangeTracker.Clear();
            return await AddOrUpdateDeviceAsync(userId, dto);
        }
    }

    public async Task DeleteDeviceAsync(string userId, string endpoint)
    {
        var device = await _context.PushDevices
            .FirstOrDefaultAsync(d => d.Endpoint == endpoint && d.UserId == userId);
        if (device == null) return;

        _context.PushDevices.Remove(device);
        await _context.SaveChangesAsync();
    }

    public async Task NotifyBoardMembersAsync(CardChange change, CancellationToken cancellationToken)
    {
        if (!_vapid.IsConfigured) return;

        var devices = await _context.PushDevices
            .Where(d => d.UserId != change.ActorUserId &&
                        _context.BoardMembers.Any(m => m.BoardId == change.BoardId && m.UserId == d.UserId))
            .ToListAsync(cancellationToken);

        using var authentication = new VapidAuthentication(_vapid.PublicKey, _vapid.PrivateKey) { Subject = _vapid.Subject };

        foreach (var device in devices)
        {
            var type = device.UserId == change.NewAssigneeId ? CardChangeType.Assigned : change.Type;
            if (IsEnabled(device, type))
                await SendAsync(device, CreateMessage(type, change), authentication, cancellationToken);
        }

        await _context.SaveChangesAsync(cancellationToken);
    }

    private async Task<PushPreferencesDto> AddOrUpdateDeviceAsync(string userId, SavePushDeviceDto dto)
    {
        var device = await _context.PushDevices.FirstOrDefaultAsync(d => d.Endpoint == dto.Endpoint);
        if (device != null && device.UserId != userId)
        {
            _context.PushDevices.Remove(device);
            await _context.SaveChangesAsync();
            device = null;
        }

        if (device == null)
        {
            device = new PushDevice { UserId = userId, Endpoint = dto.Endpoint };
            _context.PushDevices.Add(device);
        }

        device.P256dh = dto.Keys.P256dh;
        device.Auth = dto.Keys.Auth;

        if (dto.Preferences != null)
        {
            device.NotifyCardCreated = dto.Preferences.CardCreated;
            device.NotifyCardUpdated = dto.Preferences.CardUpdated;
            device.NotifyCardMoved = dto.Preferences.CardMoved;
            device.NotifyCardDeleted = dto.Preferences.CardDeleted;
            device.NotifyCardAssigned = dto.Preferences.CardAssigned;
        }

        await _context.SaveChangesAsync();

        return new PushPreferencesDto(
            device.NotifyCardCreated,
            device.NotifyCardUpdated,
            device.NotifyCardMoved,
            device.NotifyCardDeleted,
            device.NotifyCardAssigned);
    }

    private async Task SendAsync(PushDevice device, PushMessage message, VapidAuthentication authentication, CancellationToken cancellationToken)
    {
        var subscription = new PushSubscription { Endpoint = device.Endpoint };
        subscription.SetKey(PushEncryptionKeyName.P256DH, device.P256dh);
        subscription.SetKey(PushEncryptionKeyName.Auth, device.Auth);

        try
        {
            await _pushClient.RequestPushMessageDeliveryAsync(subscription, message, authentication, cancellationToken);
        }
        catch (PushServiceClientException ex) when (ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
        {
            _context.PushDevices.Remove(device);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(ex, "Web Push delivery failed for device {DeviceId}", device.Id);
        }
    }

    private static bool IsEnabled(PushDevice device, CardChangeType type) => type switch
    {
        CardChangeType.Created => device.NotifyCardCreated,
        CardChangeType.Updated => device.NotifyCardUpdated,
        CardChangeType.Moved => device.NotifyCardMoved,
        CardChangeType.Deleted => device.NotifyCardDeleted,
        CardChangeType.Assigned => device.NotifyCardAssigned,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };

    private static PushMessage CreateMessage(CardChangeType type, CardChange change)
    {
        var body = type switch
        {
            CardChangeType.Created => $"Card \"{change.CardTitle}\" was created.",
            CardChangeType.Updated => $"Card \"{change.CardTitle}\" was updated.",
            CardChangeType.Moved => $"Card \"{change.CardTitle}\" was moved.",
            CardChangeType.Deleted => $"Card \"{change.CardTitle}\" was deleted.",
            CardChangeType.Assigned => $"You have been assigned to card \"{change.CardTitle}\".",
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
        };

        return new PushMessage(JsonSerializer.Serialize(new { body, url = $"/board/{change.BoardId}" }));
    }
}

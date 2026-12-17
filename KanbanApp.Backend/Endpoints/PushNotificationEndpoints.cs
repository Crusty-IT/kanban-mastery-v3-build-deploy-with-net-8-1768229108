using System.Security.Claims;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace KanbanApp.Backend.Endpoints;

public static class PushNotificationEndpoints
{
    private const int MaxEndpointLength = 2048;
    private const int MaxKeyLength = 256;

    private static readonly string[] PushServiceHosts =
    [
        "fcm.googleapis.com",
        "jmt17.google.com",
        "push.services.mozilla.com",
        "push.apple.com",
        "notify.windows.com"
    ];

    public static void MapPushNotificationEndpoints(this WebApplication app)
    {
        var push = app.MapGroup("/api/push").RequireAuthorization();

        push.MapGet("/config", (IPushNotificationService pushService) =>
            Results.Ok(new PushConfigDto(pushService.PublicKey)));

        push.MapPut("/subscriptions", async (SavePushDeviceDto dto, ClaimsPrincipal user,
            IPushNotificationService pushService) =>
        {
            if (!IsPushServiceUrl(dto.Endpoint) || !IsValidKey(dto.Keys?.P256dh) || !IsValidKey(dto.Keys?.Auth))
                return Results.BadRequest("Invalid push subscription.");

            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            return Results.Ok(await pushService.SaveDeviceAsync(userId, dto));
        });

        push.MapDelete("/subscriptions", async ([FromBody] DeletePushDeviceDto dto, ClaimsPrincipal user,
            IPushNotificationService pushService) =>
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier)!;
            await pushService.DeleteDeviceAsync(userId, dto.Endpoint);
            return Results.NoContent();
        });
    }

    private static bool IsPushServiceUrl(string? endpoint)
        => endpoint?.Length <= MaxEndpointLength &&
           Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) &&
           uri.Scheme == Uri.UriSchemeHttps &&
           uri.IsDefaultPort &&
           PushServiceHosts.Any(host => uri.Host == host || uri.Host.EndsWith($".{host}"));

    private static bool IsValidKey(string? key)
        => !string.IsNullOrWhiteSpace(key) && key.Length <= MaxKeyLength;
}

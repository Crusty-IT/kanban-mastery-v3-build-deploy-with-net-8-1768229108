using KanbanApp.Backend.Services;
using Lib.Net.Http.WebPush;

namespace KanbanApp.Backend.Extensions;

public static class PushNotificationExtensions
{
    public static IServiceCollection AddPushNotifications(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<VapidOptions>(configuration.GetSection("Vapid"));
        services.AddHttpClient(nameof(PushServiceClient), client => client.Timeout = TimeSpan.FromSeconds(10))
            .AddTypedClient(client => new PushServiceClient(client) { AutoRetryAfter = false })
            .RemoveAllLoggers();
        services.AddSingleton<CardChangeQueue>();
        services.AddScoped<IPushNotificationService, PushNotificationService>();
        services.AddHostedService<PushNotificationWorker>();
        return services;
    }
}

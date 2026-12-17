using System.Buffers.Text;
using System.Security.Cryptography;
using Lib.Net.Http.WebPush;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace KanbanApp.Tests;

public class PushWebAppFactory : KanbanWebAppFactory
{
    private static readonly ECParameters VapidKey =
        ECDsa.Create(ECCurve.NamedCurves.nistP256).ExportParameters(true);

    public static string VapidPublicKey { get; } =
        Base64Url.EncodeToString([4, .. VapidKey.Q.X!, .. VapidKey.Q.Y!]);

    public FakePushService PushService { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        builder.ConfigureAppConfiguration(config =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Vapid:Subject"] = "mailto:test@example.com",
                ["Vapid:PublicKey"] = VapidPublicKey,
                ["Vapid:PrivateKey"] = Base64Url.EncodeToString(VapidKey.D!)
            }));

        builder.ConfigureServices(services =>
            services.AddHttpClient(nameof(PushServiceClient)).ConfigurePrimaryHttpMessageHandler(() => PushService));
    }
}

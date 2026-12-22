namespace KanbanApp.Backend.Extensions;

public static class CorsExtensions
{
    public const string FrontendPolicy = "AllowFrontend";

    private static readonly string[] DefaultOrigins =
    [
        "http://localhost:5173",
        "https://shellty-kanban.vercel.app",
        "https://kanban.shellty.pl"
    ];

    private static readonly string[] OriginListKeys = ["Cors:AllowedOrigins", "CORS_ORIGINS", "CorsOrigins"];

    public static IServiceCollection AddFrontendCors(this IServiceCollection services, IConfiguration configuration)
    {
        var configuredOrigins = configuration
            .GetSection("Cors:AllowedOrigins")
            .GetChildren()
            .Select(origin => origin.Value ?? string.Empty);

        var listedOrigins = OriginListKeys
            .SelectMany(key => (configuration[key] ?? string.Empty).Split([',', ';']));

        var origins = DefaultOrigins
            .Concat(configuredOrigins)
            .Concat(listedOrigins)
            .Select(origin => origin.Trim().TrimEnd('/'))
            .Where(origin => origin.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return services.AddCors(options =>
            options.AddPolicy(FrontendPolicy, policy =>
                policy.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials()));
    }
}

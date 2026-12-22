using Microsoft.AspNetCore.Hosting;

namespace KanbanApp.Tests;

public class CorsTests : TestBase
{
    public CorsTests(KanbanWebAppFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("https://kanban.shellty.pl", true)]
    [InlineData("https://first.example", true)]
    [InlineData("https://second.example", true)]
    [InlineData("https://third.example", true)]
    [InlineData("https://unknown.example", false)]
    public async Task Preflight_AllowsOnlyDefaultAndConfiguredOrigins(string origin, bool allowed)
    {
        await using var factory = Factory.WithWebHostBuilder(builder => builder
            .UseSetting("Cors:AllowedOrigins:0", "https://first.example/")
            .UseSetting("CORS_ORIGINS", "https://second.example/; https://third.example"));
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/boards");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");

        var response = await factory.CreateClient().SendAsync(request);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().Be(allowed);
    }
}

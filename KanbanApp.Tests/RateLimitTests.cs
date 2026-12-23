using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;

namespace KanbanApp.Tests;

public class RateLimitTests : TestBase
{
    public RateLimitTests(KanbanWebAppFactory factory) : base(factory)
    {
    }

    [Theory]
    [InlineData("CF-Connecting-IP", "203.0.113.1", "203.0.113.2")]
    [InlineData("X-Forwarded-For", "203.0.113.3, 10.0.0.1", "203.0.113.4, 10.0.0.1")]
    public async Task Login_IsLimitedPerClientAddress(string header, string blockedAddress, string otherAddress)
    {
        await using var factory = Factory.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration(config => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["RateLimiting:Disabled"] = "false" })));
        var client = factory.CreateClient();

        async Task<HttpStatusCode> LoginAsync(string address)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/login")
            {
                Content = JsonContent.Create(new { email = "nobody@test.com", password = "wrong" })
            };
            request.Headers.Add(header, address);
            return (await client.SendAsync(request)).StatusCode;
        }

        for (var attempt = 0; attempt < 5; attempt++)
            (await LoginAsync(blockedAddress)).Should().Be(HttpStatusCode.Unauthorized);

        (await LoginAsync(blockedAddress)).Should().Be(HttpStatusCode.TooManyRequests);
        (await LoginAsync(otherAddress)).Should().Be(HttpStatusCode.Unauthorized);
    }
}

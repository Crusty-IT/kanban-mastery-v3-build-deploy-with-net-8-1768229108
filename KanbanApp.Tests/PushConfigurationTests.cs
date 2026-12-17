namespace KanbanApp.Tests;

public class PushConfigurationTests : TestBase
{
    public PushConfigurationTests(KanbanWebAppFactory factory) : base(factory) { }

    [Fact]
    public async Task Config_WithoutVapidKeys_ReturnsNoPublicKey()
    {
        var client = await CreateAuthenticatedClientAsync($"{Guid.NewGuid()}@test.com");

        var config = await client.GetFromJsonAsync<JsonElement>("/api/push/config");

        config.GetProperty("publicKey").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Theory]
    [InlineData("GET", "/api/push/config")]
    [InlineData("PUT", "/api/push/subscriptions")]
    [InlineData("DELETE", "/api/push/subscriptions")]
    public async Task PushEndpoints_WithoutToken_ReturnUnauthorized(string method, string url)
    {
        var request = new HttpRequestMessage(new HttpMethod(method), url);

        var response = await Factory.CreateClient().SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}

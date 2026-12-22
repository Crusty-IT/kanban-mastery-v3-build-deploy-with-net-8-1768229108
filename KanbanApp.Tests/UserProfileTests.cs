namespace KanbanApp.Tests;

public class UserProfileTests : TestBase
{
    public UserProfileTests(KanbanWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMe_WithoutToken_ReturnsUnauthorized()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMe_WithValidToken_ReturnsUserData()
    {
        var client = await CreateAuthenticatedClientAsync("profile_me@test.com");

        var response = await client.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("profile_me@test.com", data.GetProperty("email").GetString());
        Assert.True(data.TryGetProperty("id", out _));
        Assert.True(data.TryGetProperty("userName", out _));
    }

    [Fact]
    public async Task UpdateProfile_WithValidBio_ReturnsOk()
    {
        var client = await CreateAuthenticatedClientAsync("profile_update@test.com");

        var response = await client.PutAsJsonAsync("/api/users/me", new { bio = "My test bio" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("My test bio", data.GetProperty("bio").GetString());
    }

    [Fact]
    public async Task UpdateProfile_WithoutToken_ReturnsUnauthorized()
    {
        var client = Factory.CreateClient();

        var response = await client.PutAsJsonAsync("/api/users/me", new { bio = "Bio" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UploadAvatar_KeepsBioAndReplacesPreviousFile()
    {
        var client = await CreateAuthenticatedClientAsync("profile_avatar@test.com");
        await client.PutAsJsonAsync("/api/users/me", new { bio = "My test bio" });

        async Task<JsonElement> UploadAsync(MultipartFormDataContent content)
        {
            var response = await client.PostAsync("/api/users/me/avatar", content);
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            return await response.Content.ReadFromJsonAsync<JsonElement>();
        }

        var firstUrl = (await UploadAsync(CreatePngContent())).GetProperty("profilePictureUrl").GetString();
        var jpeg = new MultipartFormDataContent { { new ByteArrayContent([0xFF, 0xD8, 0xFF]), "file", "avatar.jpg" } };
        var profile = await UploadAsync(jpeg);

        profile.GetProperty("bio").GetString().Should().Be("My test bio");
        UploadExists(firstUrl).Should().BeFalse();
        UploadExists(profile.GetProperty("profilePictureUrl").GetString()).Should().BeTrue();
    }

    [Fact]
    public async Task UploadAvatar_WithInvalidFile_ReturnsBadRequest()
    {
        var client = await CreateAuthenticatedClientAsync("profile_avatar_invalid@test.com");
        var content = new MultipartFormDataContent { { new ByteArrayContent([1, 2, 3]), "file", "avatar.png" } };

        var response = await client.PostAsync("/api/users/me/avatar", content);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

using KanbanApp.Backend.Data;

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

    [Fact]
    public async Task DeleteAccount_WithoutToken_ReturnsUnauthorized()
    {
        var response = await Factory.CreateClient().DeleteAsync("/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteAccount_RemovesOwnDataAndFiles()
    {
        var client = await CreateAuthenticatedClientAsync("delete_own@test.com");
        var projectId = await CreateProjectAsync(client, "Own project");
        var projectBoard = await client.PostAsJsonAsync("/api/boards", new { boardName = "Project board", projectId });
        projectBoard.EnsureSuccessStatusCode();
        var boardId = await CreateBoardAsync(client, "Own board");
        var columnId = await CreateColumnAsync(client, boardId, "Column");
        var cardId = await CreateCardAsync(client, boardId, columnId, "Card");
        var avatar = await client.PostAsync("/api/users/me/avatar", CreatePngContent());
        string?[] files =
        [
            (await avatar.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("profilePictureUrl").GetString(),
            await UploadCoverAsync(client, $"/api/projects/{projectId}"),
            await UploadCoverAsync(client, $"/api/boards/{boardId}"),
            (await UploadCardImageAsync(client, boardId, cardId)).GetProperty("url").GetString()
        ];
        files.Should().OnlyContain(url => UploadExists(url));

        var response = await client.DeleteAsync("/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        files.Should().OnlyContain(url => !UploadExists(url));
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Projects.Any(p => p.Name == "Own project").Should().BeFalse();
        context.Boards.Any(b => b.Name == "Own board" || b.Name == "Project board").Should().BeFalse();
        var login = await Factory.CreateClient().PostAsJsonAsync("/login",
            new { email = "delete_own@test.com", password = "Test123!" });
        login.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteAccount_KeepsOtherOwnersBoardsWithoutUserReferences()
    {
        var owner = await CreateAuthenticatedClientAsync("delete_owner@test.com");
        var member = await CreateAuthenticatedClientAsync("delete_member@test.com");
        var ownerId = await GetUserIdAsync(owner);
        var memberId = await GetUserIdAsync(member);
        var projectId = await CreateProjectAsync(owner, "Shared project");
        (await owner.PostAsJsonAsync($"/api/projects/{projectId}/members", new { email = "delete_member@test.com" }))
            .EnsureSuccessStatusCode();

        var created = await member.PostAsJsonAsync("/api/boards", new { boardName = "Member board", projectId });
        created.EnsureSuccessStatusCode();
        var boardId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        (await member.PostAsJsonAsync($"/api/boards/{boardId}/members", new { email = "delete_owner@test.com" }))
            .EnsureSuccessStatusCode();
        var columnId = await CreateColumnAsync(member, boardId, "Column");
        var assignedToMember = await CreateCardAsync(member, boardId, columnId, "Assigned to member");
        var assignedToOwner = await CreateCardAsync(member, boardId, columnId, "Assigned to owner");
        await UploadCardImageAsync(member, boardId, assignedToMember);
        (await member.PutAsJsonAsync($"/api/boards/{boardId}/cards/{assignedToMember}/assign", new { userId = memberId }))
            .EnsureSuccessStatusCode();
        (await member.PutAsJsonAsync($"/api/boards/{boardId}/cards/{assignedToOwner}/assign", new { userId = ownerId }))
            .EnsureSuccessStatusCode();

        var response = await member.DeleteAsync("/api/users/me");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await owner.GetAsync($"/api/boards/{boardId}")).StatusCode.Should().Be(HttpStatusCode.OK);
        using var scope = Factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        context.Cards.Single(c => c.Id == assignedToMember).AssignedToUserId.Should().BeNull();
        context.Cards.Single(c => c.Id == assignedToOwner).AssignedToUserId.Should().Be(ownerId);
        context.CardImages.Single(i => i.CardId == assignedToMember).UploadedByUserId.Should().BeEmpty();
        context.Notifications.Any(n => n.UserId == ownerId).Should().BeFalse();
    }

    private static async Task<string> GetUserIdAsync(HttpClient client)
        => (await client.GetFromJsonAsync<JsonElement>("/api/users/me")).GetProperty("id").GetString()!;
}

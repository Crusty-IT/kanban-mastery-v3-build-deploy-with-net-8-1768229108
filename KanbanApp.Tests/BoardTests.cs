namespace KanbanApp.Tests;

public class BoardTests : TestBase
{
    public BoardTests(KanbanWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task CreateBoard_WithValidData_ReturnsCreated()
    {
        var client = await CreateAuthenticatedClientAsync("board_create@test.com");
        var boardId = await CreateBoardAsync(client, "Create Board");

        Assert.True(boardId > 0);
    }

    [Fact]
    public async Task CreateBoard_WithoutAuth_ReturnsUnauthorized()
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/boards", new { boardName = "Unauthorized Board" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetBoards_ReturnsOnlyUserBoards()
    {
        var client = await CreateAuthenticatedClientAsync("board_list@test.com");

        await CreateBoardAsync(client, "Board A");
        await CreateBoardAsync(client, "Board B");

        var response = await client.GetAsync("/api/boards");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var boards = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, boards.GetArrayLength());
    }

    [Fact]
    public async Task GetBoards_WithoutAuth_ReturnsUnauthorized()
    {
        var client = Factory.CreateClient();

        var response = await client.GetAsync("/api/boards");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateBoard_AssignsBoardOwnerRole()
    {
        var client = await CreateAuthenticatedClientAsync("board_owner_role@test.com");
        var boardId = await CreateBoardAsync(client, "Role Board");

        var members = await client.GetAsync($"/api/boards/{boardId}/members");
        Assert.Equal(HttpStatusCode.OK, members.StatusCode);

        var data = await members.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(1, data.GetArrayLength());
        Assert.Equal("Owner", data[0].GetProperty("role").GetString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public async Task CreateBoard_WithoutName_ReturnsBadRequest(string? boardName)
    {
        var client = await CreateAuthenticatedClientAsync("board_no_name@test.com");

        var response = await client.PostAsJsonAsync("/api/boards", new { boardName });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CreateBoard_InInaccessibleProject_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("board_project_owner@test.com");
        var projectId = await CreateProjectAsync(owner, "Private Project");
        var outsider = await CreateAuthenticatedClientAsync("board_project_outsider@test.com");

        var response = await outsider.PostAsJsonAsync("/api/boards", new { boardName = "Intruder", projectId });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task GetBoardDetail_IsOwner_IsTrueForBoardAndProjectOwnerOnly()
    {
        var projectOwner = await CreateAuthenticatedClientAsync("board_flag_project@test.com");
        var boardOwner = await CreateAuthenticatedClientAsync("board_flag_owner@test.com");
        var member = await CreateAuthenticatedClientAsync("board_flag_member@test.com");
        var projectId = await CreateProjectAsync(projectOwner, "Shared Project");
        await projectOwner.PostAsJsonAsync($"/api/projects/{projectId}/members", new { email = "board_flag_owner@test.com" });
        var created = await boardOwner.PostAsJsonAsync("/api/boards", new { boardName = "Shared Board", projectId });
        var boardId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        await boardOwner.PostAsJsonAsync($"/api/boards/{boardId}/members", new { email = "board_flag_project@test.com" });
        await boardOwner.PostAsJsonAsync($"/api/boards/{boardId}/members", new { email = "board_flag_member@test.com" });

        async Task<bool> IsOwnerAsync(HttpClient client) =>
            (await client.GetFromJsonAsync<JsonElement>($"/api/boards/{boardId}")).GetProperty("isOwner").GetBoolean();

        (await IsOwnerAsync(boardOwner)).Should().BeTrue();
        (await IsOwnerAsync(projectOwner)).Should().BeTrue();
        (await IsOwnerAsync(member)).Should().BeFalse();
    }

    [Fact]
    public async Task BoardCover_ReplacingAndRemoving_CleansUpFiles()
    {
        var client = await CreateAuthenticatedClientAsync("board_cover@test.com");
        var boardId = await CreateBoardAsync(client, "Cover Board");

        var firstUrl = await UploadCoverAsync(client, $"/api/boards/{boardId}");
        var secondUrl = await UploadCoverAsync(client, $"/api/boards/{boardId}");

        UploadExists(firstUrl).Should().BeFalse();
        UploadExists(secondUrl).Should().BeTrue();
        var board = await client.GetFromJsonAsync<JsonElement>($"/api/boards/{boardId}");
        board.GetProperty("coverImageUrl").GetString().Should().Be(secondUrl);
        board.GetProperty("coverObjectPosition").GetString().Should().Be("50% 50%");

        (await client.DeleteAsync($"/api/boards/{boardId}/cover")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        UploadExists(secondUrl).Should().BeFalse();
        board = await client.GetFromJsonAsync<JsonElement>($"/api/boards/{boardId}");
        board.GetProperty("coverImageUrl").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task DeleteBoard_RemovesCoverAndCardImageFiles()
    {
        var client = await CreateAuthenticatedClientAsync("board_delete_files@test.com");
        var boardId = await CreateBoardAsync(client, "Files Board");
        var colId = await CreateColumnAsync(client, boardId, "To Do");
        var cardId = await CreateCardAsync(client, boardId, colId, "Card");
        var coverUrl = await UploadCoverAsync(client, $"/api/boards/{boardId}");
        var imageUrl = (await UploadCardImageAsync(client, boardId, cardId)).GetProperty("url").GetString();

        (await client.DeleteAsync($"/api/boards/{boardId}")).StatusCode.Should().Be(HttpStatusCode.NoContent);

        UploadExists(coverUrl).Should().BeFalse();
        UploadExists(imageUrl).Should().BeFalse();
        var boards = await client.GetFromJsonAsync<JsonElement>("/api/boards");
        boards.GetArrayLength().Should().Be(0);
    }
}

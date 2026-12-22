namespace KanbanApp.Tests;

public class BoardOwnerTests : TestBase
{
    public BoardOwnerTests(KanbanWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task UpdateBoard_AsOwner_ReturnsOk()
    {
        var client = await CreateAuthenticatedClientAsync("bo_owner1@test.com");
        var boardId = await CreateBoardAsync(client, "Old Name");

        var response = await client.PutAsJsonAsync($"/api/boards/{boardId}", new { name = "New Name" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("New Name", data.GetProperty("name").GetString());
    }

    [Fact]
    public async Task DeleteBoard_AsOwner_ReturnsNoContent()
    {
        var client = await CreateAuthenticatedClientAsync("bo_owner2@test.com");
        var boardId = await CreateBoardAsync(client, "To Delete");

        var response = await client.DeleteAsync($"/api/boards/{boardId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    [Fact]
    public async Task UpdateBoard_AsNonMember_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("bo_owner3@test.com");
        var boardId = await CreateBoardAsync(owner, "Owner Board");

        var nonMember = await CreateAuthenticatedClientAsync("bo_nonmember3@test.com");

        var response = await nonMember.PutAsJsonAsync($"/api/boards/{boardId}", new { name = "Hacked" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteBoard_AsNonMember_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("bo_owner4@test.com");
        var boardId = await CreateBoardAsync(owner, "Owner Board 2");

        var nonMember = await CreateAuthenticatedClientAsync("bo_nonmember4@test.com");

        var response = await nonMember.DeleteAsync($"/api/boards/{boardId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateBoard_AsInvitedMember_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("bo_owner5@test.com");
        var boardId = await CreateBoardAsync(owner, "Secured Board");

        var member = await CreateAuthenticatedClientAsync("bo_member5@test.com");
        await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bo_member5@test.com" });

        var response = await member.PutAsJsonAsync($"/api/boards/{boardId}", new { name = "Hacked" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteBoard_AsInvitedMember_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("bo_owner6@test.com");
        var boardId = await CreateBoardAsync(owner, "Secured Board 2");

        var member = await CreateAuthenticatedClientAsync("bo_member6@test.com");
        await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bo_member6@test.com" });

        var response = await member.DeleteAsync($"/api/boards/{boardId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ProjectOwner_ManagesBoardsCreatedByProjectMembers()
    {
        var projectOwner = await CreateAuthenticatedClientAsync("bo_project_owner@test.com");
        var member = await CreateAuthenticatedClientAsync("bo_project_member@test.com");
        var otherMember = await CreateAuthenticatedClientAsync("bo_project_other@test.com");
        var projectId = await CreateProjectAsync(projectOwner, "Shared Project");
        foreach (var email in new[] { "bo_project_member@test.com", "bo_project_other@test.com" })
            await projectOwner.PostAsJsonAsync($"/api/projects/{projectId}/members", new { email });
        var created = await member.PostAsJsonAsync("/api/boards", new { boardName = "Member Board", projectId });
        var boardId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetInt32();
        var boardUrl = $"/api/boards/{boardId}";

        (await otherMember.GetAsync(boardUrl)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await projectOwner.GetAsync(boardUrl)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await projectOwner.PutAsJsonAsync(boardUrl, new { name = "Renamed" })).StatusCode.Should().Be(HttpStatusCode.OK);
        (await projectOwner.DeleteAsync(boardUrl)).StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}

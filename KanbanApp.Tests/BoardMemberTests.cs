namespace KanbanApp.Tests;

public class BoardMemberTests : TestBase
{
    public BoardMemberTests(KanbanWebAppFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task AddMember_AsOwner_ReturnsOk()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner1@test.com");
        var boardId = await CreateBoardAsync(owner, "Member Board");

        await Factory.CreateClient().PostAsJsonAsync("/register",
            new { email = "bm_newmember1@test.com", password = "Test123!" });

        var response = await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_newmember1@test.com" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AddMember_AsNonOwner_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner2@test.com");
        var boardId = await CreateBoardAsync(owner, "Restricted Board");

        var member = await CreateAuthenticatedClientAsync("bm_member2@test.com");
        await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_member2@test.com" });

        await Factory.CreateClient().PostAsJsonAsync("/register",
            new { email = "bm_target2@test.com", password = "Test123!" });

        var response = await member.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_target2@test.com" });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task AddMember_DuplicateInvite_ReturnsConflict()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner3@test.com");
        var boardId = await CreateBoardAsync(owner, "Dup Board");

        await Factory.CreateClient().PostAsJsonAsync("/register",
            new { email = "bm_dupmember3@test.com", password = "Test123!" });

        await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_dupmember3@test.com" });

        var response = await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_dupmember3@test.com" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task AddMember_NonExistingUser_ReturnsNotFound()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner4@test.com");
        var boardId = await CreateBoardAsync(owner, "Ghost Board");

        var response = await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_ghost@nonexistent.com" });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetBoardDetail_AsMember_ReturnsBoard()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner5@test.com");
        var boardId = await CreateBoardAsync(owner, "Detail Board");

        var response = await owner.GetAsync($"/api/boards/{boardId}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Detail Board", data.GetProperty("name").GetString());
        Assert.True(data.TryGetProperty("columns", out _));
    }

    [Fact]
    public async Task GetBoardDetail_AsNonMember_ReturnsForbidden()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner6@test.com");
        var boardId = await CreateBoardAsync(owner, "Private Board");

        var outsider = await CreateAuthenticatedClientAsync("bm_outsider6@test.com");

        var response = await outsider.GetAsync($"/api/boards/{boardId}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetBoardMembers_AsOwner_ReturnsMembersList()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner7@test.com");
        var boardId = await CreateBoardAsync(owner, "Members Board");

        await Factory.CreateClient().PostAsJsonAsync("/register",
            new { email = "bm_member7@test.com", password = "Test123!" });
        await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "bm_member7@test.com" });

        var response = await owner.GetAsync($"/api/boards/{boardId}/members");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var data = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, data.GetArrayLength());
    }

    [Theory]
    [InlineData("GET", "")]
    [InlineData("DELETE", "")]
    [InlineData("GET", "/members")]
    [InlineData("POST", "/columns")]
    [InlineData("GET", "/cards/search?q=x")]
    public async Task BoardEndpoints_WithoutToken_ReturnUnauthorized(string method, string path)
    {
        var owner = await CreateAuthenticatedClientAsync("bm_owner8@test.com");
        var boardId = await CreateBoardAsync(owner, "Protected Board");

        var response = await Factory.CreateClient()
            .SendAsync(new HttpRequestMessage(new HttpMethod(method), $"/api/boards/{boardId}{path}"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task AddMember_IgnoresEmailCase()
    {
        var owner = await CreateAuthenticatedClientAsync("bm_case_owner@test.com");
        await CreateAuthenticatedClientAsync("bm_case_member@test.com");
        var boardId = await CreateBoardAsync(owner, "Case Board");

        var response = await owner.PostAsJsonAsync($"/api/boards/{boardId}/members",
            new { email = "BM_Case_Member@Test.com" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}

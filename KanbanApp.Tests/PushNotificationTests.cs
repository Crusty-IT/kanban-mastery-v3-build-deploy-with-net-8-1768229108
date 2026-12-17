using KanbanApp.Backend.Data;
using Microsoft.EntityFrameworkCore;

namespace KanbanApp.Tests;

public class PushNotificationTests : TestBase, IClassFixture<PushWebAppFactory>
{
    private readonly PushWebAppFactory _factory;

    public PushNotificationTests(PushWebAppFactory factory) : base(factory)
    {
        _factory = factory;
    }

    private record Member(HttpClient Client, string Id, string Email);

    private record TestBoard(Member Author, Member Recipient, int Id, int ColumnId);

    private async Task<Member> CreateMemberAsync()
    {
        var email = $"{Guid.NewGuid()}@test.com";
        var client = await CreateAuthenticatedClientAsync(email);
        var me = await client.GetFromJsonAsync<JsonElement>("/api/users/me");
        return new Member(client, me.GetProperty("id").GetString()!, email);
    }

    private async Task<TestBoard> CreateBoardWithRecipientAsync()
    {
        var author = await CreateMemberAsync();
        var recipient = await CreateMemberAsync();
        var boardId = await CreateBoardAsync(author.Client, "Push Board");
        await AddToBoardAsync(author, boardId, recipient);
        var columnId = await CreateColumnAsync(author.Client, boardId, "To Do");
        return new TestBoard(author, recipient, boardId, columnId);
    }

    private static async Task AddToBoardAsync(Member owner, int boardId, Member member)
    {
        var response = await owner.Client.PostAsJsonAsync($"/api/boards/{boardId}/members", new { email = member.Email });
        response.EnsureSuccessStatusCode();
    }

    private static string NewEndpoint() => $"https://fcm.googleapis.com/fcm/send/{Guid.NewGuid()}";

    private Task<HttpResponseMessage> SaveAsync(Member member, string endpoint, object? preferences = null)
        => member.Client.PutAsJsonAsync("/api/push/subscriptions", new
        {
            endpoint,
            keys = _factory.PushService.SubscriptionKeys,
            preferences
        });

    private async Task<string> RegisterDeviceAsync(Member member, object? preferences = null)
    {
        var endpoint = NewEndpoint();
        (await SaveAsync(member, endpoint, preferences)).EnsureSuccessStatusCode();
        return endpoint;
    }

    private static object Preferences(
        bool cardCreated = true,
        bool cardUpdated = true,
        bool cardMoved = true,
        bool cardDeleted = true,
        bool cardAssigned = true)
        => new { cardCreated, cardUpdated, cardMoved, cardDeleted, cardAssigned };

    private static async Task DeleteDeviceAsync(Member member, string endpoint)
    {
        var response = await member.Client.SendAsync(new HttpRequestMessage(HttpMethod.Delete, "/api/push/subscriptions")
        {
            Content = JsonContent.Create(new { endpoint })
        });
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    private static async Task UpdateCardAsync(Member member, TestBoard board, int cardId, string title,
        int? columnId = null, string? assignedToUserId = null)
    {
        var response = await member.Client.PutAsJsonAsync($"/api/boards/{board.Id}/cards/{cardId}",
            new { title, columnId = columnId ?? board.ColumnId, assignedToUserId });
        response.EnsureSuccessStatusCode();
    }

    private async Task<bool> DeviceExistsAsync(string endpoint)
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.PushDevices.AnyAsync(d => d.Endpoint == endpoint);
    }

    private async Task WaitUntilRemovedAsync(string endpoint)
    {
        for (var attempt = 0; attempt < 50 && await DeviceExistsAsync(endpoint); attempt++)
            await Task.Delay(50);

        (await DeviceExistsAsync(endpoint)).Should().BeFalse();
    }

    [Fact]
    public async Task Config_WithVapidKeys_ReturnsOnlyPublicKey()
    {
        var member = await CreateMemberAsync();

        var json = await member.Client.GetStringAsync("/api/push/config");

        json.Should().Be($$"""{"publicKey":"{{PushWebAppFactory.VapidPublicKey}}"}""");
    }

    [Fact]
    public async Task CardLifecycle_NotifiesOtherMemberAboutEachEvent()
    {
        var board = await CreateBoardWithRecipientAsync();
        await RegisterDeviceAsync(board.Author);
        var endpoint = await RegisterDeviceAsync(board.Recipient);
        var doneColumnId = await CreateColumnAsync(board.Author.Client, board.Id, "Done");
        var url = $"/board/{board.Id}";

        var cardId = await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");
        (await _factory.PushService.NextAsync()).Should().Be(new SentPush(endpoint, "Card \"Task\" was created.", url));

        await UpdateCardAsync(board.Author, board, cardId, "Renamed");
        (await _factory.PushService.NextAsync()).Should().Be(new SentPush(endpoint, "Card \"Renamed\" was updated.", url));

        await UpdateCardAsync(board.Author, board, cardId, "Renamed", doneColumnId);
        (await _factory.PushService.NextAsync()).Should().Be(new SentPush(endpoint, "Card \"Renamed\" was moved.", url));

        (await board.Author.Client.DeleteAsync($"/api/boards/{board.Id}/cards/{cardId}")).EnsureSuccessStatusCode();
        (await _factory.PushService.NextAsync()).Should().Be(new SentPush(endpoint, "Card \"Renamed\" was deleted.", url));
    }

    [Fact]
    public async Task AssigningInCardForm_NotifiesAssigneeOnceInPushAndInApp()
    {
        var board = await CreateBoardWithRecipientAsync();
        var observer = await CreateMemberAsync();
        await AddToBoardAsync(board.Author, board.Id, observer);
        var cardId = await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");
        var assigneeEndpoint = await RegisterDeviceAsync(board.Recipient);
        var observerEndpoint = await RegisterDeviceAsync(observer);

        await UpdateCardAsync(board.Author, board, cardId, "Task", assignedToUserId: board.Recipient.Id);

        var sent = new[] { await _factory.PushService.NextAsync(), await _factory.PushService.NextAsync() };
        sent.Select(push => (push.Endpoint, push.Body)).Should().BeEquivalentTo(new[]
        {
            (assigneeEndpoint, "You have been assigned to card \"Task\"."),
            (observerEndpoint, "Card \"Task\" was updated.")
        });

        var notifications = await board.Recipient.Client.GetFromJsonAsync<JsonElement>("/api/notifications");
        notifications.EnumerateArray().Should().ContainSingle()
            .Which.GetProperty("cardId").GetInt32().Should().Be(cardId);
    }

    [Fact]
    public async Task AssignEndpoint_NotifiesAssignee()
    {
        var board = await CreateBoardWithRecipientAsync();
        var cardId = await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");
        var endpoint = await RegisterDeviceAsync(board.Recipient);

        var response = await board.Author.Client.PutAsJsonAsync(
            $"/api/boards/{board.Id}/cards/{cardId}/assign", new { userId = board.Recipient.Id });
        response.EnsureSuccessStatusCode();

        (await _factory.PushService.NextAsync()).Should().Be(
            new SentPush(endpoint, "You have been assigned to card \"Task\".", $"/board/{board.Id}"));
    }

    [Fact]
    public async Task SavingCardWithoutChanges_SendsNothing()
    {
        var board = await CreateBoardWithRecipientAsync();
        var cardId = await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");
        await RegisterDeviceAsync(board.Recipient);

        await UpdateCardAsync(board.Author, board, cardId, "Task");
        await UpdateCardAsync(board.Author, board, cardId, "Renamed");

        (await _factory.PushService.NextAsync()).Body.Should().Be("Card \"Renamed\" was updated.");
    }

    [Fact]
    public async Task NonMember_ReceivesNothing()
    {
        var board = await CreateBoardWithRecipientAsync();
        await RegisterDeviceAsync(await CreateMemberAsync());
        var endpoint = await RegisterDeviceAsync(board.Recipient);

        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "First");
        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Second");

        (await _factory.PushService.NextAsync()).Endpoint.Should().Be(endpoint);
        (await _factory.PushService.NextAsync()).Endpoint.Should().Be(endpoint);
    }

    [Fact]
    public async Task Preferences_ApplyOnlyToTheirDevice()
    {
        var board = await CreateBoardWithRecipientAsync();
        var muted = await RegisterDeviceAsync(board.Recipient, Preferences(cardCreated: false));
        var active = await RegisterDeviceAsync(board.Recipient);

        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "First");
        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Second");

        (await _factory.PushService.NextAsync()).Should().Match<SentPush>(p => p.Endpoint == active && p.Body.Contains("First"));
        (await _factory.PushService.NextAsync()).Should().Match<SentPush>(p => p.Endpoint == active && p.Body.Contains("Second"));
        (await DeviceExistsAsync(muted)).Should().BeTrue();
    }

    [Fact]
    public async Task EachPreference_DisablesItsOwnEvent()
    {
        var board = await CreateBoardWithRecipientAsync();
        var doneColumnId = await CreateColumnAsync(board.Author.Client, board.Id, "Done");
        await RegisterDeviceAsync(board.Recipient, Preferences(false, false, false, false, false));
        var cardId = await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Muted");
        await UpdateCardAsync(board.Author, board, cardId, "Muted 2");
        await UpdateCardAsync(board.Author, board, cardId, "Muted 2", doneColumnId);
        await UpdateCardAsync(board.Author, board, cardId, "Muted 2", doneColumnId, board.Recipient.Id);
        await board.Author.Client.DeleteAsync($"/api/boards/{board.Id}/cards/{cardId}");

        var author = await RegisterDeviceAsync(board.Author);
        await CreateCardAsync(board.Recipient.Client, board.Id, board.ColumnId, "Audible");

        (await _factory.PushService.NextAsync()).Should().Match<SentPush>(p => p.Endpoint == author && p.Body.Contains("Audible"));
    }

    [Fact]
    public async Task SavingDeviceWithoutPreferences_KeepsCurrentOnes()
    {
        var member = await CreateMemberAsync();
        var endpoint = await RegisterDeviceAsync(member, Preferences(cardMoved: false));

        var response = await SaveAsync(member, endpoint);

        var preferences = await response.Content.ReadFromJsonAsync<JsonElement>();
        preferences.GetProperty("cardMoved").GetBoolean().Should().BeFalse();
        preferences.GetProperty("cardCreated").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task DeviceTakenOverByAnotherUser_StartsWithDefaultPreferences()
    {
        var board = await CreateBoardWithRecipientAsync();
        var previousUser = await CreateMemberAsync();
        var endpoint = await RegisterDeviceAsync(previousUser, Preferences(cardCreated: false));

        var response = await SaveAsync(board.Recipient, endpoint);

        var preferences = await response.Content.ReadFromJsonAsync<JsonElement>();
        preferences.GetProperty("cardCreated").GetBoolean().Should().BeTrue();
        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");
        (await _factory.PushService.NextAsync()).Endpoint.Should().Be(endpoint);
    }

    [Theory]
    [InlineData(HttpStatusCode.NotFound)]
    [InlineData(HttpStatusCode.Gone)]
    public async Task ExpiredSubscription_IsRemoved(HttpStatusCode statusCode)
    {
        var board = await CreateBoardWithRecipientAsync();
        var endpoint = await RegisterDeviceAsync(board.Recipient);
        _factory.PushService.Failures[endpoint] = () => new HttpResponseMessage(statusCode);

        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");

        (await _factory.PushService.NextAsync()).Endpoint.Should().Be(endpoint);
        await WaitUntilRemovedAsync(endpoint);
    }

    public static TheoryData<Func<HttpResponseMessage>> TemporaryFailures => new()
    {
        () => new HttpResponseMessage(HttpStatusCode.InternalServerError),
        () => new HttpResponseMessage(HttpStatusCode.TooManyRequests) { Headers = { { "Retry-After", "3600" } } },
        () => throw new HttpRequestException(),
        () => throw new TaskCanceledException()
    };

    [Theory]
    [MemberData(nameof(TemporaryFailures))]
    public async Task TemporaryFailure_KeepsDeviceAndStillNotifiesOthers(Func<HttpResponseMessage> failure)
    {
        var board = await CreateBoardWithRecipientAsync();
        var failing = await RegisterDeviceAsync(board.Recipient);
        var working = await RegisterDeviceAsync(board.Recipient);
        _factory.PushService.Failures[failing] = failure;

        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");

        var sent = new[] { await _factory.PushService.NextAsync(), await _factory.PushService.NextAsync() };
        sent.Select(push => push.Endpoint).Should().BeEquivalentTo([failing, working]);
        (await DeviceExistsAsync(failing)).Should().BeTrue();
    }

    [Fact]
    public async Task DeviceWithBrokenKeys_DoesNotBlockOthers()
    {
        var board = await CreateBoardWithRecipientAsync();
        var broken = await board.Recipient.Client.PutAsJsonAsync("/api/push/subscriptions",
            new { endpoint = NewEndpoint(), keys = new { p256dh = "broken", auth = "broken" } });
        broken.EnsureSuccessStatusCode();
        var working = await RegisterDeviceAsync(board.Recipient);

        await CreateCardAsync(board.Author.Client, board.Id, board.ColumnId, "Task");

        (await _factory.PushService.NextAsync()).Endpoint.Should().Be(working);
    }

    [Fact]
    public async Task RemovingOneDevice_KeepsOthers()
    {
        var member = await CreateMemberAsync();
        var removed = await RegisterDeviceAsync(member);
        var kept = await RegisterDeviceAsync(member);

        await DeleteDeviceAsync(member, removed);

        (await DeviceExistsAsync(removed)).Should().BeFalse();
        (await DeviceExistsAsync(kept)).Should().BeTrue();
    }

    [Fact]
    public async Task RemovingDevice_OfAnotherUser_DoesNothing()
    {
        var endpoint = await RegisterDeviceAsync(await CreateMemberAsync());

        await DeleteDeviceAsync(await CreateMemberAsync(), endpoint);

        (await DeviceExistsAsync(endpoint)).Should().BeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-url")]
    [InlineData("http://fcm.googleapis.com/fcm/send/x")]
    [InlineData("https://localhost/x")]
    [InlineData("https://169.254.169.254/latest/meta-data")]
    [InlineData("https://fcm.googleapis.com:8443/x")]
    [InlineData("https://fcm.googleapis.com.example.com/x")]
    [InlineData("https://evilfcm.googleapis.com/x")]
    [InlineData("https://fcm.googleapis.com@example.com/x")]
    public async Task SavingDevice_WithUnknownPushService_ReturnsBadRequest(string endpoint)
    {
        var member = await CreateMemberAsync();

        var response = await SaveAsync(member, endpoint);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("https://updates.push.services.mozilla.com/wpush/v2/x")]
    [InlineData("https://web.push.apple.com/x")]
    [InlineData("https://wns2-par02p.notify.windows.com/w/?token=x")]
    public async Task SavingDevice_WithKnownPushService_ReturnsOk(string endpoint)
    {
        var member = await CreateMemberAsync();

        var response = await SaveAsync(member, endpoint);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task SavingDevice_WithoutKeys_ReturnsBadRequest()
    {
        var member = await CreateMemberAsync();

        var response = await member.Client.PutAsJsonAsync("/api/push/subscriptions", new { endpoint = NewEndpoint() });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}

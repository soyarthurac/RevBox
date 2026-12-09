using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http;
using RevBox.Agent;
using Xunit;

public sealed class MsTodoServiceTests : IDisposable
{
    private const string ClientId = "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rb-mstodo-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTime _time = new(DateTimeOffset.Parse("2026-12-08T12:00:00Z"));
    private readonly FakeGraph _graph = new();
    private readonly ListLogger<MsTodoService> _log = new();

    public MsTodoServiceTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static string Json(bool enabled = true, string? clientId = ClientId, bool widget = true) =>
        JsonSerializer.Serialize(new
        {
            msTodo = new { enabled, clientId },
            pages = new[]
            {
                new { id = "home", title = "Home", enabled = true, widgets = widget ? new object[] { new { id = "t", type = "mstodo", x = 0, y = 0, w = 6, h = 6 } } : [] },
            },
        });

    private MsTodoService Start(string json, bool signedIn = true, long? expires = null)
    {
        var path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, json);
        var service = new MsTodoService(new ConfigStore(path), _log, _graph, _time);
        if (signedIn)
            File.WriteAllText(service.CredentialPath, JsonSerializer.Serialize(new
            {
                clientId = ClientId, refresh = "refresh-1", access = "access-1",
                expires = expires ?? _time.GetUtcNow().AddHours(1).ToUnixTimeMilliseconds(),
            }));
        return service;
    }

    private static JsonObject Snapshot(MsTodoService s) => JsonSerializer.SerializeToNode(s.PhoneView(), new JsonSerializerOptions(JsonSerializerDefaults.Web))!.AsObject();

    [Fact]
    public async Task Reads_every_list_with_its_open_tasks()
    {
        var s = Start(Json());
        await s.Tick(CancellationToken.None);
        var view = Snapshot(s);
        Assert.True(view["signedIn"]!.GetValue<bool>());
        var snap = view["snapshot"]!;
        Assert.True(snap["connected"]!.GetValue<bool>());
        var lists = snap["lists"]!.AsArray();
        // the default list first, then Microsoft's order
        Assert.Equal(["Tasks", "Work", "Groceries"], lists.Select(l => l!["name"]!.GetValue<string>()));
        var tasks = lists[0]!["tasks"]!.AsArray();
        // important first, then by due day, undated last
        Assert.Equal(["Pay rent", "Call the bank", "Water the plants"], tasks.Select(t => t!["title"]!.GetValue<string>()));
        Assert.Equal("2026-12-10", tasks[1]!["due"]!.GetValue<string>());
        Assert.All(_graph.Calls.Where(c => c.Uri.Host == "graph.microsoft.com"), c => Assert.Equal("Bearer access-1", c.Auth));
        // the filter asks only for open tasks
        Assert.Contains(_graph.Calls, c => c.Uri.Query.Contains("status%20ne%20%27completed%27", StringComparison.Ordinal)
            || Uri.UnescapeDataString(c.Uri.Query).Contains("status ne 'completed'", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false, ClientId, true, true)]  // off
    [InlineData(true, null, true, true)]       // no client ID
    [InlineData(true, ClientId, false, true)]  // no widget
    [InlineData(true, ClientId, true, false)]  // not signed in
    public async Task Never_calls_Microsoft_unless_on_signed_in_and_shown(bool enabled, string? clientId, bool widget, bool signedIn)
    {
        var s = Start(Json(enabled, clientId, widget), signedIn);
        await s.Tick(CancellationToken.None);
        Assert.Empty(_graph.Calls);
    }

    [Fact]
    public async Task Reads_again_only_after_the_poll_interval()
    {
        var s = Start(Json());
        await s.Tick(CancellationToken.None);
        var first = _graph.Calls.Count;
        await s.Tick(CancellationToken.None);
        Assert.Equal(first, _graph.Calls.Count);
        _time.Now += MsTodoService.PollEvery;
        await s.Tick(CancellationToken.None);
        Assert.True(_graph.Calls.Count > first);
    }

    [Fact]
    public async Task Refreshes_an_expired_access_token_and_keeps_the_rotated_refresh_token()
    {
        var s = Start(Json(), expires: _time.GetUtcNow().AddMinutes(-1).ToUnixTimeMilliseconds());
        await s.Tick(CancellationToken.None);
        var token = Assert.Single(_graph.Calls, c => c.Uri.Host == "login.microsoftonline.com");
        Assert.Contains("grant_type=refresh_token", token.Body);
        Assert.Contains("refresh_token=refresh-1", token.Body);
        Assert.All(_graph.Calls.Where(c => c.Uri.Host == "graph.microsoft.com"), c => Assert.Equal("Bearer access-2", c.Auth));
        var saved = JsonNode.Parse(File.ReadAllText(s.CredentialPath))!;
        Assert.Equal("refresh-2", saved["refresh"]!.GetValue<string>());
    }

    [Fact]
    public async Task A_revoked_sign_in_signs_out_and_clears_the_lists()
    {
        _graph.TokenError = "invalid_grant";
        var s = Start(Json(), expires: 0);
        await s.Tick(CancellationToken.None);
        Assert.False(File.Exists(s.CredentialPath));
        var snap = Snapshot(s)["snapshot"]!;
        Assert.Empty(snap["lists"]!.AsArray());
    }

    [Fact]
    public async Task Ticks_a_task_in_the_list_and_keeps_the_tick()
    {
        var s = Start(Json());
        await s.Tick(CancellationToken.None);
        Assert.Null(await s.Toggle("list-tasks", "task-bank", true, CancellationToken.None));
        var patch = Assert.Single(_graph.Calls, c => c.Method == HttpMethod.Patch);
        Assert.Equal("/v1.0/me/todo/lists/list-tasks/tasks/task-bank", patch.Uri.AbsolutePath);
        Assert.Equal("completed", JsonNode.Parse(patch.Body!)!["status"]!.GetValue<string>());
        var task = Snapshot(s)["snapshot"]!["lists"]![0]!["tasks"]!.AsArray().Single(t => t!["id"]!.GetValue<string>() == "task-bank")!;
        Assert.True(task["done"]!.GetValue<bool>());
        // a reading that still has it open does not undo the tick
        _time.Now += MsTodoService.PollEvery;
        await s.Tick(CancellationToken.None);
        task = Snapshot(s)["snapshot"]!["lists"]![0]!["tasks"]!.AsArray().Single(t => t!["id"]!.GetValue<string>() == "task-bank")!;
        Assert.True(task["done"]!.GetValue<bool>());
        Assert.Null(await s.Toggle("list-tasks", "task-bank", false, CancellationToken.None));
        Assert.Equal("notStarted", JsonNode.Parse(_graph.Calls.Last(c => c.Method == HttpMethod.Patch).Body!)!["status"]!.GetValue<string>());
    }

    [Theory]
    [InlineData("list-tasks", "not-a-task")]
    [InlineData("other-list", "task-bank")]
    [InlineData(null, "task-bank")]
    [InlineData("list-tasks", null)]
    public async Task Refuses_a_task_the_phone_was_not_given(string? list, string? task)
    {
        var s = Start(Json());
        await s.Tick(CancellationToken.None);
        Assert.NotNull(await s.Toggle(list, task, true, CancellationToken.None));
        Assert.DoesNotContain(_graph.Calls, c => c.Method == HttpMethod.Patch);
    }

    [Fact]
    public async Task Refuses_a_tick_without_a_widget()
    {
        var s = Start(Json(widget: false));
        Assert.NotNull(await s.Toggle("list-tasks", "task-bank", true, CancellationToken.None));
        Assert.Empty(_graph.Calls);
    }

    [Fact]
    public async Task Follows_next_links_only_to_graph()
    {
        _graph.EvilNextLink = true;
        var s = Start(Json());
        await s.Tick(CancellationToken.None);
        Assert.All(_graph.Calls, c => Assert.Contains(c.Uri.Host, new[] { "graph.microsoft.com", "login.microsoftonline.com" }));
    }

    [Fact]
    public void Sign_out_deletes_the_saved_sign_in()
    {
        var s = Start(Json());
        Assert.Equal("signedIn", s.SignInState().State);
        s.SignOut();
        Assert.False(File.Exists(s.CredentialPath));
        Assert.Equal("signedOut", s.SignInState().State);
    }

    [Theory]
    [InlineData("0F1E2D3C-4B5A-6978-8796-A5B4C3D2E1F0", true)]
    [InlineData(ClientId, true)]
    [InlineData("not-a-guid", false)]
    [InlineData("", false)]
    public void Accepts_only_a_guid_client_id(string id, bool valid) =>
        Assert.Equal(valid, MsTodoConfig.ValidClientId(MsTodoConfig.Normalized(new MsTodoConfig { ClientId = id }).ClientId));

    [Fact]
    public void Due_day_reads_graph_dates()
    {
        Assert.Equal("2026-12-10", MsTodoService.DueDay(JsonNode.Parse("""{"dateTime":"2026-12-10T00:00:00.0000000","timeZone":"UTC"}""")));
        Assert.Null(MsTodoService.DueDay(JsonNode.Parse("""{"dateTime":"soon"}""")));
        Assert.Null(MsTodoService.DueDay(null));
    }

    [Fact]
    public void The_phone_reaches_the_lists_and_ticks_over_wifi_but_not_the_sign_in()
    {
        Assert.True(Lan.AllowedOverLan(new PathString("/api/mstodo")));
        Assert.True(Lan.AllowedOverLan(new PathString("/api/mstodo/toggle")));
        Assert.False(Lan.AllowedOverLan(new PathString("/api/settings/mstodo")));
        Assert.False(Lan.AllowedOverLan(new PathString("/api/settings/mstodo/signin")));
    }

    // ---------------------------------------------------------------- fakes

    private sealed class FakeTime(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Microsoft's token endpoint and Graph's To Do API as far as the service uses them.</summary>
    private sealed class FakeGraph : HttpMessageHandler
    {
        public readonly List<(HttpMethod Method, Uri Uri, string? Auth, string? Body)> Calls = [];
        public string? TokenError;
        public bool EvilNextLink;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var uri = request.RequestUri!;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            lock (Calls) Calls.Add((request.Method, uri, request.Headers.Authorization?.ToString(), body));
            if (uri.Host == "login.microsoftonline.com")
                return TokenError is null
                    ? Reply(new JsonObject { ["access_token"] = "access-2", ["refresh_token"] = "refresh-2", ["expires_in"] = 3600 })
                    : Reply(new JsonObject { ["error"] = TokenError }, HttpStatusCode.BadRequest);
            if (request.Method == HttpMethod.Patch) return Reply(new JsonObject { ["id"] = "x" });
            var path = uri.AbsolutePath;
            if (path == "/v1.0/me/todo/lists")
            {
                var page = new JsonObject
                {
                    ["value"] = new JsonArray(
                        new JsonObject { ["id"] = "list-work", ["displayName"] = "Work", ["wellknownListName"] = "none" },
                        new JsonObject { ["id"] = "list-tasks", ["displayName"] = "Tasks", ["wellknownListName"] = "defaultList" },
                        new JsonObject { ["id"] = "list-shop", ["displayName"] = "Groceries" }),
                };
                if (EvilNextLink) page["@odata.nextLink"] = "https://evil.example/steal";
                return Reply(page);
            }
            if (path == "/v1.0/me/todo/lists/list-tasks/tasks")
                return Reply(new JsonObject
                {
                    ["value"] = new JsonArray(
                        Item("task-plants", "Water the plants"),
                        Item("task-bank", "Call the bank", due: "2026-12-10T00:00:00.0000000"),
                        Item("task-rent", "Pay rent", important: true, due: "2026-12-20T00:00:00.0000000")),
                });
            if (path.StartsWith("/v1.0/me/todo/lists/", StringComparison.Ordinal) && path.EndsWith("/tasks", StringComparison.Ordinal))
                return Reply(new JsonObject { ["value"] = new JsonArray(Item(path.Split('/')[5] + "-1", "Something")) });
            throw new InvalidOperationException("unexpected call " + uri);
        }

        private static JsonObject Item(string id, string title, bool important = false, string? due = null)
        {
            var t = new JsonObject { ["id"] = id, ["title"] = title, ["status"] = "notStarted", ["importance"] = important ? "high" : "normal" };
            if (due is not null) t["dueDateTime"] = new JsonObject { ["dateTime"] = due, ["timeZone"] = "UTC" };
            return t;
        }

        private static HttpResponseMessage Reply(JsonNode body, HttpStatusCode status = HttpStatusCode.OK) =>
            new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
    }
}

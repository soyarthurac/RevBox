using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using RevBox.Agent;
using Xunit;

/// <summary>Outlook, Teams presence, "I'm running late" and To Do's add, sign-in and sign-out, against a fake Microsoft.</summary>
public sealed class Microsoft365Tests : IDisposable
{
    private const string ClientId = "0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0";
    private const string AllScopes = "Tasks.ReadWrite offline_access Mail.Read Calendars.Read Presence.Read Presence.ReadWrite Mail.Send";
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rb-m365-" + Guid.NewGuid().ToString("N"));
    private readonly FakeTime _time = new(DateTimeOffset.Parse("2026-12-08T12:00:00Z"));
    private readonly FakeMicrosoft _ms = new();
    private static readonly DateTimeOffset Now = DateTimeOffset.Parse("2026-12-08T12:00:00Z");

    public Microsoft365Tests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        try { Directory.Delete(_dir, true); } catch { }
    }

    private static string Json(bool outlook = true, bool presence = true, bool write = true, bool mailSend = true, string widget = "myday", string? clientId = ClientId) =>
        JsonSerializer.Serialize(new
        {
            msTodo = new { enabled = true, clientId, outlook, presence, presenceWrite = write, mailSend },
            pages = new[]
            {
                new { id = "home", title = "Home", enabled = true, widgets = new object[] { new { id = "m", type = widget, x = 0, y = 0, w = 6, h = 6 } } },
            },
        });

    private (MsTodoService Todo, Microsoft365 M365) Start(string json, string? scope = AllScopes, bool signedIn = true)
    {
        var path = Path.Combine(_dir, Guid.NewGuid().ToString("N") + ".json");
        File.WriteAllText(path, json);
        var config = new ConfigStore(path);
        var todo = new MsTodoService(config, new ListLogger<MsTodoService>(), _ms, _time);
        if (signedIn)
            File.WriteAllText(todo.CredentialPath, JsonSerializer.Serialize(new
            {
                clientId = ClientId, refresh = "refresh-1", access = "access-1",
                expires = _time.GetUtcNow().AddHours(1).ToUnixTimeMilliseconds(), scope,
            }));
        return (todo, new Microsoft365(todo, config, new ListLogger<Microsoft365>()));
    }

    [Fact]
    public async Task Reads_unread_mail_the_calendar_and_the_presence()
    {
        var (_, m) = Start(Json());
        await m.Tick(Now, CancellationToken.None);
        Assert.Equal(3, m.Mail!.Unread);
        Assert.Equal(["Weekly sync", "Lunch with Ana"], m.Events.Select(e => e.Title));
        Assert.Equal("https://teams.microsoft.com/l/meetup-join/abc", m.Events[0].Join);
        Assert.Equal(["Ana", "Bo"], m.Messages.Select(x => x.From));
        Assert.False(m.Messages[1].Focused);
        var (state, presence) = m.PresenceView();
        Assert.Equal("ok", state);
        Assert.Equal("Busy", presence!.Availability);
        Assert.Equal("Ana", m.OrganizerOf(m.Events[0].Start, "Weekly sync"));
        Assert.Null(m.OrganizerOf(m.Events[1].Start, "Lunch with Ana")); // my own meeting: nobody to tell
        // the calendar is asked in UTC and its next page followed only on Graph
        Assert.Contains(_ms.Calls, c => c.Prefer == "outlook.timezone=\"UTC\"");
        Assert.DoesNotContain(_ms.Calls, c => c.Uri.Host == "evil.example");
    }

    [Fact]
    public async Task Reads_again_only_when_each_interval_has_passed()
    {
        var (_, m) = Start(Json());
        await m.Tick(Now, CancellationToken.None);
        var first = _ms.Calls.Count;
        await m.Tick(Now.AddSeconds(5), CancellationToken.None);
        Assert.Equal(first, _ms.Calls.Count);
        await m.Tick(Now + Microsoft365.PresenceEvery, CancellationToken.None);
        Assert.Single(_ms.Calls.Skip(first)); // only the presence
        await m.Tick(Now + Microsoft365.OutlookEvery, CancellationToken.None);
        Assert.True(_ms.Calls.Count > first + 2);
    }

    [Fact]
    public async Task Without_its_permissions_nothing_is_read_and_the_state_says_why()
    {
        var (_, m) = Start(Json(), scope: "Tasks.ReadWrite offline_access");
        await m.Tick(Now, CancellationToken.None);
        Assert.Empty(_ms.Calls);
        Assert.Empty(m.Events);
        Assert.Equal("auth", m.Mail!.ErrorKind);
        Assert.Equal("moreAccess", m.PresenceView().State);
    }

    [Fact]
    public async Task Off_switches_read_nothing()
    {
        var (_, m) = Start(Json(outlook: false, presence: false));
        await m.Tick(Now, CancellationToken.None);
        Assert.Empty(_ms.Calls);
        Assert.Null(m.Mail);
        Assert.Empty(m.Messages);
        Assert.Equal("off", m.PresenceView().State);
    }

    [Fact]
    public async Task A_failed_read_keeps_the_count_marked_as_an_error_and_waits()
    {
        var (_, m) = Start(Json());
        await m.Tick(Now, CancellationToken.None);
        _ms.Fail = true;
        await m.Tick(Now + Microsoft365.OutlookEvery, CancellationToken.None);
        Assert.Equal(MailMonitor.Error, m.Mail!.State);
        Assert.Equal(3, m.Mail.Unread);
        Assert.Null(m.PresenceView().Presence);
    }

    [Fact]
    public async Task Sets_and_resets_the_Teams_status()
    {
        var (_, m) = Start(Json());
        Assert.True(m.CanSetPresence());
        Assert.Null(await m.SetPresence("donotdisturb", CancellationToken.None));
        var set = Assert.Single(_ms.Calls, c => c.Uri.AbsolutePath.EndsWith("/setUserPreferredPresence", StringComparison.Ordinal));
        var body = JsonNode.Parse(set.Body!)!;
        Assert.Equal("DoNotDisturb", body["availability"]!.GetValue<string>());
        Assert.Equal("PT8H", body["expirationDuration"]!.GetValue<string>());
        Assert.Null(await m.SetPresence("Reset", CancellationToken.None));
        Assert.Contains(_ms.Calls, c => c.Uri.AbsolutePath.EndsWith("/clearUserPreferredPresence", StringComparison.Ordinal));
        Assert.Equal("Unknown status", await m.SetPresence("Sleeping", CancellationToken.None));
        _ms.Fail = true;
        Assert.NotNull(await m.SetPresence("Away", CancellationToken.None));
    }

    [Fact]
    public async Task The_status_needs_the_widget_or_a_shortcut_and_the_switch()
    {
        var (_, m) = Start(Json(widget: "note"));
        Assert.Equal("Add the My day widget to a page first", await m.SetPresence("Busy", CancellationToken.None));
        Assert.Null(await m.SetPresence("Busy", CancellationToken.None, fromShortcut: true));
        var (_, off) = Start(Json(write: false));
        Assert.False(off.CanSetPresence());
        Assert.NotNull(await off.SetPresence("Busy", CancellationToken.None));
    }

    [Fact]
    public async Task Tells_the_organizer_of_someone_elses_meeting_I_am_late()
    {
        var (_, m) = Start(Json());
        await m.Tick(Now, CancellationToken.None);
        var meeting = m.Events[0];
        Assert.True(m.CanSendLate());
        Assert.Null(await m.SendLate(meeting.Start, meeting.Title, "Running 5 minutes late", CancellationToken.None));
        var mail = JsonNode.Parse(Assert.Single(_ms.Calls, c => c.Uri.AbsolutePath == "/v1.0/me/sendMail").Body!)!;
        Assert.Equal("ana@contoso.com", mail["message"]!["toRecipients"]![0]!["emailAddress"]!["address"]!.GetValue<string>());
        Assert.StartsWith("Running 5 minutes late · Weekly sync", mail["message"]!["subject"]!.GetValue<string>());
        Assert.Equal("That meeting has no organizer to tell", await m.SendLate(m.Events[1].Start, m.Events[1].Title, "late", CancellationToken.None));
        Assert.Equal("The message is empty or too long", await m.SendLate(meeting.Start, meeting.Title, "  ", CancellationToken.None));
        _ms.Fail = true;
        Assert.NotNull(await m.SendLate(meeting.Start, meeting.Title, "late", CancellationToken.None));
        var (_, off) = Start(Json(mailSend: false));
        Assert.False(off.CanSendLate());
        Assert.NotNull(await off.SendLate(meeting.Start, meeting.Title, "late", CancellationToken.None));
    }

    [Fact]
    public async Task Opens_a_listed_message_only_by_its_https_link()
    {
        var (_, m) = Start(Json());
        await m.Tick(Now, CancellationToken.None);
        Uri? opened = null;
        Assert.Null(m.OpenMessage(m.Messages[0].Id, u => opened = u));
        Assert.Equal("https://outlook.office.com/mail/m1", opened!.AbsoluteUri);
        Assert.NotNull(m.OpenMessage("unknown", u => opened = u));
        Assert.NotNull(m.OpenMessage(null));
        Assert.Equal("Could not open Outlook on the computer", m.OpenMessage(m.Messages[0].Id, _ => throw new InvalidOperationException()));
    }

    [Fact]
    public void Reads_Graph_items_defensively()
    {
        Assert.Null(Microsoft365.Event(new JsonObject { ["isCancelled"] = true }));
        Assert.Null(Microsoft365.Event(new JsonObject { ["start"] = new JsonObject { ["dateTime"] = "bad" } }));
        var allDay = Microsoft365.Event(new JsonObject
        {
            ["subject"] = "Holiday", ["isAllDay"] = true,
            ["start"] = new JsonObject { ["dateTime"] = "2026-12-24T05:00:00.0000000" },
            ["end"] = new JsonObject { ["dateTime"] = "2026-12-25T05:00:00.0000000" },
        })!;
        Assert.True(allDay.AllDay);
        Assert.Equal(DateTimeOffset.Parse("2026-12-24T00:00:00Z").ToUnixTimeMilliseconds(), allDay.Start);
        Assert.Null(Microsoft365.Message(new JsonObject { ["subject"] = "no id" }));
        var bare = Microsoft365.Message(new JsonObject { ["id"] = "x1", ["webLink"] = "http://not-https" })!;
        Assert.Equal("…", bare.From);
        Assert.Null(bare.Link);
        Assert.Null(Microsoft365.Time(null, false));
    }

    [Fact]
    public async Task To_Do_adds_a_task_to_a_listed_list()
    {
        var (todo, _) = Start(Json(widget: "mstodo"));
        await todo.Tick(CancellationToken.None);
        Assert.Equal("list-tasks", todo.DefaultListId());
        Assert.Null(await todo.Add("list-tasks", "Buy milk", CancellationToken.None));
        var post = Assert.Single(_ms.Calls, c => c.Method == HttpMethod.Post && c.Uri.Host == "graph.microsoft.com");
        Assert.Equal("Buy milk", JsonNode.Parse(post.Body!)!["title"]!.GetValue<string>());
        Assert.Equal("Write the task first", await todo.Add("list-tasks", "  ", CancellationToken.None));
        Assert.Equal("That list is no longer in Microsoft To Do", await todo.Add("list-gone", "x", CancellationToken.None));
        _ms.Fail = true;
        Assert.NotNull(await todo.Add("list-tasks", "x", CancellationToken.None));
        Assert.NotNull(await todo.Toggle("list-tasks", "task-1", true, CancellationToken.None));
    }

    [Fact]
    public async Task To_Do_add_and_toggle_need_the_widget_and_the_sign_in()
    {
        var (todo, _) = Start(Json(widget: "note"));
        Assert.Equal("Microsoft To Do is off", await todo.Add("list-tasks", "x", CancellationToken.None));
        Assert.Equal("Microsoft To Do is off", await todo.Toggle("list-tasks", "t", true, CancellationToken.None));
        var (signedOut, _) = Start(Json(widget: "mstodo"), signedIn: false);
        Assert.NotNull(await signedOut.Add("list-tasks", "x", CancellationToken.None));
        Assert.NotNull(await signedOut.Toggle("list-tasks", "t", true, CancellationToken.None));
        Assert.Equal("signedOut", signedOut.SignInState().State);
    }

    [Fact]
    public async Task Sign_in_state_asks_again_for_new_permissions_and_sign_out_forgets()
    {
        var (todo, m) = Start(Json(), scope: "Tasks.ReadWrite offline_access");
        Assert.Equal("moreAccess", todo.SignInState().State);
        var (full, _) = Start(Json());
        Assert.Equal("signedIn", full.SignInState().State);
        full.SignOut();
        Assert.Equal("signedOut", full.SignInState().State);
        Assert.False(File.Exists(full.CredentialPath));
        await Assert.ThrowsAsync<MsTodoException>(() => full.GraphGet(MsTodoService.GraphRoot + "v1.0/me/presence", CancellationToken.None));
        _ = m;
    }

    [Fact]
    public async Task Device_code_sign_in_shows_the_code_and_saves_the_granted_permissions()
    {
        var (todo, _) = Start(Json(), signedIn: false);
        var waiting = await todo.StartSignIn(CancellationToken.None);
        Assert.Equal("waiting", waiting.State);
        Assert.Equal("ABCD-1234", waiting.UserCode);
        Assert.Equal("https://microsoft.com/devicelogin", waiting.VerificationUri);
        var device = Assert.Single(_ms.Calls, c => c.Uri.AbsolutePath.EndsWith("/devicecode", StringComparison.Ordinal));
        Assert.Contains("Presence.ReadWrite", Uri.UnescapeDataString(device.Body!.Replace('+', ' ')));
        // the wait polls on the provider's clock: move it on until Microsoft answers with the tokens
        for (var i = 0; i < 200 && todo.SignInState().State == "waiting"; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(10);
        }
        Assert.Equal("signedIn", todo.SignInState().State);
        Assert.Contains("Mail.Send", File.ReadAllText(todo.CredentialPath));
    }

    [Fact]
    public async Task Device_code_errors_are_said_plainly()
    {
        var (bad, _) = Start(Json(clientId: "not-a-guid"), signedIn: false);
        Assert.Equal("error", (await bad.StartSignIn(CancellationToken.None)).State);
        _ms.DeviceCodeError = "invalid_client";
        var (todo, _) = Start(Json(), signedIn: false);
        var r = await todo.StartSignIn(CancellationToken.None);
        Assert.Equal("error", r.State);
        Assert.False(string.IsNullOrEmpty(r.Error));
        _ms.DeviceCodeError = null;
        _ms.Unreachable = true;
        Assert.Equal("error", (await todo.StartSignIn(CancellationToken.None)).State);
    }

    [Theory]
    [InlineData("authorization_declined")]
    [InlineData("expired_token")]
    [InlineData("something_else")]
    public async Task A_refused_device_code_ends_the_wait_with_an_error(string error)
    {
        _ms.TokenPollError = error;
        var (todo, _) = Start(Json(), signedIn: false);
        Assert.Equal("waiting", (await todo.StartSignIn(CancellationToken.None)).State);
        for (var i = 0; i < 200 && todo.SignInState().State == "waiting"; i++)
        {
            _time.Advance(TimeSpan.FromSeconds(1));
            await Task.Delay(10);
        }
        Assert.Equal("error", todo.SignInState().State);
        Assert.False(File.Exists(todo.CredentialPath));
    }

    [Fact]
    public async Task My_day_shows_the_mail_state_and_the_presence()
    {
        var path = Path.Combine(_dir, "myday.json");
        File.WriteAllText(path, Json());
        var config = new ConfigStore(path);
        var (_, m) = Start(Json());
        var calendar = new CalendarMonitor(config, Microsoft.Extensions.Logging.Abstractions.NullLogger<CalendarMonitor>.Instance);
        Assert.Equal("loading", MyDay.View(config.Get(), m, calendar).Mail.State);
        await m.Tick(Now, CancellationToken.None);
        var view = MyDay.View(config.Get(), m, calendar);
        Assert.Equal("ok", view.Mail.State);
        Assert.Equal(3, view.Mail.Unread);
        Assert.Equal("ok", view.PresenceState);
        Assert.True(view.CanSetPresence);
        _ms.Fail = true;
        await m.Tick(Now + Microsoft365.OutlookEvery, CancellationToken.None);
        Assert.Equal("error", MyDay.View(config.Get(), m, calendar).Mail.State);
        File.WriteAllText(path, Json(outlook: false));
        var off = new ConfigStore(path);
        Assert.Equal("off", MyDay.View(off.Get(), m, calendar).Mail.State);
    }

    // ---------------------------------------------------------------- fakes

    /// <summary>A clock whose timers fire when it is moved on, so the device-code wait can be run in a test.</summary>
    private sealed class FakeTime(DateTimeOffset now) : TimeProvider
    {
        private readonly List<FakeTimer> _timers = [];
        public DateTimeOffset Now { get; private set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;

        public void Advance(TimeSpan by)
        {
            Now += by;
            FakeTimer[] due;
            lock (_timers) due = _timers.Where(t => t.Due <= Now).ToArray();
            foreach (var t in due) t.Fire();
        }

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var t = new FakeTimer(this, callback, state);
            t.Change(dueTime, period);
            return t;
        }

        private sealed class FakeTimer(FakeTime owner, TimerCallback callback, object? state) : ITimer
        {
            public DateTimeOffset Due = DateTimeOffset.MaxValue;

            public bool Change(TimeSpan dueTime, TimeSpan period)
            {
                lock (owner._timers)
                {
                    owner._timers.Remove(this);
                    if (dueTime == Timeout.InfiniteTimeSpan) { Due = DateTimeOffset.MaxValue; return true; }
                    Due = owner.Now + dueTime;
                    owner._timers.Add(this);
                }
                return true;
            }

            public void Fire()
            {
                lock (owner._timers) owner._timers.Remove(this);
                callback(state);
            }

            public void Dispose() { lock (owner._timers) owner._timers.Remove(this); }
            public ValueTask DisposeAsync() { Dispose(); return ValueTask.CompletedTask; }
        }
    }

    /// <summary>Microsoft's sign-in endpoints and the Graph calls of Outlook, Teams and To Do.</summary>
    private sealed class FakeMicrosoft : HttpMessageHandler
    {
        public readonly List<(HttpMethod Method, Uri Uri, string? Body, string? Prefer)> Calls = [];
        public bool Fail, Unreachable;
        public string? DeviceCodeError, TokenPollError;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var uri = request.RequestUri!;
            var body = request.Content is null ? null : await request.Content.ReadAsStringAsync(ct);
            var prefer = request.Headers.TryGetValues("Prefer", out var p) ? p.FirstOrDefault() : null;
            lock (Calls) Calls.Add((request.Method, uri, body, prefer));
            if (Unreachable) throw new HttpRequestException("offline");
            var path = uri.AbsolutePath;
            if (uri.Host == "login.microsoftonline.com")
            {
                if (path.EndsWith("/devicecode", StringComparison.Ordinal))
                    return DeviceCodeError is null
                        ? Reply(new JsonObject { ["device_code"] = "dev-1", ["user_code"] = "ABCD-1234", ["verification_uri"] = "https://microsoft.com/devicelogin", ["expires_in"] = 900, ["interval"] = 1 })
                        : Reply(new JsonObject { ["error"] = DeviceCodeError, ["error_description"] = "AADSTS700016: no such app" }, HttpStatusCode.BadRequest);
                if (body?.Contains("device_code", StringComparison.Ordinal) == true)
                {
                    if (TokenPollError is not null) return Reply(new JsonObject { ["error"] = TokenPollError }, HttpStatusCode.BadRequest);
                    if (Calls.Count(c => c.Body?.Contains("device_code=dev-1", StringComparison.Ordinal) == true) < 2)
                        return Reply(new JsonObject { ["error"] = "authorization_pending" }, HttpStatusCode.BadRequest);
                    return Reply(new JsonObject { ["access_token"] = "a", ["refresh_token"] = "r", ["expires_in"] = 3600, ["scope"] = AllScopes.Replace(" offline_access", "") });
                }
                return Reply(new JsonObject { ["access_token"] = "access-2", ["refresh_token"] = "refresh-2", ["expires_in"] = 3600 });
            }
            if (Fail) return Reply(new JsonObject { ["error"] = new JsonObject { ["code"] = "ServiceUnavailable" } }, HttpStatusCode.ServiceUnavailable);
            if (request.Method == HttpMethod.Post)
                return path.EndsWith("/tasks", StringComparison.Ordinal) ? Reply(new JsonObject { ["id"] = "task-new" }) : new HttpResponseMessage(HttpStatusCode.Accepted);
            if (request.Method == HttpMethod.Patch) return Reply(new JsonObject { ["id"] = "x" });
            switch (path)
            {
                case "/v1.0/me/mailFolders/inbox":
                    return Reply(new JsonObject { ["unreadItemCount"] = 3 });
                case "/v1.0/me/mailFolders/inbox/messages":
                    return Reply(new JsonObject
                    {
                        ["value"] = new JsonArray(
                            new JsonObject { ["id"] = "m2", ["subject"] = "Invoice", ["from"] = new JsonObject { ["emailAddress"] = new JsonObject { ["address"] = "bo@x.com", ["name"] = "Bo" } }, ["receivedDateTime"] = "2026-12-08T09:00:00Z", ["inferenceClassification"] = "other" },
                            new JsonObject { ["id"] = "m1", ["subject"] = "Plan", ["from"] = new JsonObject { ["emailAddress"] = new JsonObject { ["name"] = "Ana" } }, ["receivedDateTime"] = "2026-12-08T11:00:00Z", ["webLink"] = "https://outlook.office.com/mail/m1", ["inferenceClassification"] = "focused" },
                            new JsonObject { ["subject"] = "no id" }),
                    });
                case "/v1.0/me/calendarView":
                    if (uri.Query.Contains("page2", StringComparison.Ordinal))
                        return Reply(new JsonObject
                        {
                            ["value"] = new JsonArray(Meeting("Lunch with Ana", "13:00", "14:00", mine: true)),
                            ["@odata.nextLink"] = "https://evil.example/next",
                        });
                    return Reply(new JsonObject
                    {
                        ["value"] = new JsonArray(Meeting("Weekly sync", "10:00", "11:00", mine: false), new JsonObject { ["subject"] = "Gone", ["isCancelled"] = true }),
                        ["@odata.nextLink"] = MsTodoService.GraphRoot + "v1.0/me/calendarView?page2=1",
                    });
                case "/v1.0/me/presence":
                    return Reply(new JsonObject { ["availability"] = "Busy", ["activity"] = "InAMeeting" });
                case "/v1.0/me/todo/lists":
                    return Reply(new JsonObject
                    {
                        ["value"] = new JsonArray(
                            new JsonObject { ["id"] = "list-work", ["displayName"] = "Work" },
                            new JsonObject { ["id"] = "list-tasks", ["displayName"] = "Tasks", ["wellknownListName"] = "defaultList" }),
                    });
            }
            if (path.StartsWith("/v1.0/me/todo/lists/", StringComparison.Ordinal) && path.EndsWith("/tasks", StringComparison.Ordinal))
                return Reply(new JsonObject { ["value"] = new JsonArray(new JsonObject { ["id"] = "task-1", ["title"] = "Something", ["status"] = "notStarted" }) });
            throw new InvalidOperationException("unexpected call " + uri);
        }

        private static JsonObject Meeting(string title, string from, string to, bool mine) => new()
        {
            ["subject"] = title,
            ["start"] = new JsonObject { ["dateTime"] = $"2026-12-08T{from}:00.0000000", ["timeZone"] = "UTC" },
            ["end"] = new JsonObject { ["dateTime"] = $"2026-12-08T{to}:00.0000000", ["timeZone"] = "UTC" },
            ["onlineMeeting"] = new JsonObject { ["joinUrl"] = "https://teams.microsoft.com/l/meetup-join/abc" },
            ["isOrganizer"] = mine,
            ["organizer"] = new JsonObject { ["emailAddress"] = new JsonObject { ["address"] = "ana@contoso.com", ["name"] = "Ana" } },
        };

        private static HttpResponseMessage Reply(JsonNode body, HttpStatusCode status = HttpStatusCode.OK) =>
            new(status) { Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json") };
    }
}

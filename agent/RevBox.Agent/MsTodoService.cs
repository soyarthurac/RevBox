using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace RevBox.Agent;

/// <summary>A task as the phone gets it: its id, title, whether it is completed or important, and its due day ("yyyy-MM-dd", or null).</summary>
public sealed record MsTodoTask(string Id, string Title, bool Done, bool Important, string? Due);

/// <summary>A list ("section" in Microsoft To Do) with its open tasks. Kind is Microsoft's wellknownListName ("defaultList", "flaggedEmails" or "none").</summary>
public sealed record MsTodoList(string Id, string Name, string Kind, IReadOnlyList<MsTodoTask> Tasks);

/// <summary>Connected: the last reading worked. Updated: when the lists were read (ms).</summary>
public sealed record MsTodoSnapshot(bool Connected, string? Error, long? Updated, IReadOnlyList<MsTodoList> Lists);

/// <summary>
/// The sign-in as the settings page sees it. State: "signedOut", "waiting" (a code is shown: the user enters it at
/// VerificationUri), "signedIn" or "error". Never a token.
/// </summary>
public sealed record MsTodoSignIn(string State, string? UserCode = null, string? VerificationUri = null, long? ExpiresAt = null, string? Error = null);

/// <summary>
/// Microsoft To Do through Microsoft Graph, for the To Do widget: every list (section) with its open tasks, read every
/// <see cref="PollEvery"/> while To Do is on and a To Do widget is on an enabled page, and a task marked completed (or
/// not) from the phone. The sign-in is the OAuth device code flow with the user's own app registration (a public client,
/// no secret; docs/MSTODO.md): the settings page shows a code, the user enters it at microsoft.com/devicelogin, and the
/// agent keeps the refresh token in a file only its owner can read. Only Tasks.ReadWrite (and offline_access) is asked
/// for, plus Mail.Read and Calendars.Read when Outlook is on and Presence.Read when Teams presence is on (read by
/// <see cref="Microsoft365"/> through the same sign-in). Tokens go only to login.microsoftonline.com and graph.microsoft.com, in a header or a form body.
/// </summary>
public sealed class MsTodoService : BackgroundService
{
    internal const string WidgetType = "mstodo";
    internal const string Authority = "https://login.microsoftonline.com/common/oauth2/v2.0/";
    internal const string GraphRoot = "https://graph.microsoft.com/";
    internal const string Graph = GraphRoot + "v1.0/me/todo/";
    internal const string Scope = "Tasks.ReadWrite offline_access";
    internal const int MaxLists = 50;
    internal const int MaxTasks = 200;
    internal const int MaxName = 200;
    internal const string SignInFirst = "Sign in to Microsoft To Do in Settings › General › Microsoft To Do.";
    internal static readonly TimeSpan PollEvery = TimeSpan.FromMinutes(2);
    /// <summary>How long a task ticked on the phone keeps its new state in the list, whatever a reading that was already under way says.</summary>
    internal static readonly TimeSpan TickHold = TimeSpan.FromMinutes(3);

    /// <param name="Scope">The permissions Microsoft granted (null: a sign-in from before 1.0.9, To Do only).</param>
    internal sealed record Credential(string ClientId, string Refresh, string? Access, long Expires, string? Scope = null);

    internal const string OutlookScope = "Mail.Read Calendars.Read";
    internal const string PresenceScope = "Presence.Read";
    /// <summary>Changing the Teams status from the My day widget (Settings › General › Microsoft 365, off by default).</summary>
    internal const string PresenceWriteScope = "Presence.ReadWrite";
    /// <summary>"I'm running late" from the My day widget: a short mail to the meeting's organizer (off by default).</summary>
    internal const string MailSendScope = "Mail.Send";

    /// <summary>What a sign-in asks for: To Do always, Outlook and Teams presence when they are on.</summary>
    internal static string ScopeFor(MsTodoConfig c) =>
        "Tasks.ReadWrite" + (c.Outlook ? " " + OutlookScope : "") + (c.Presence ? " " + PresenceScope : "")
        + (c.Presence && c.PresenceWrite ? " " + PresenceWriteScope : "") + (c.Outlook && c.MailSend ? " " + MailSendScope : "") + " offline_access";

    /// <summary>Whether <paramref name="granted"/> holds every permission of <paramref name="wanted"/> (letter case and Graph's URL prefix aside).</summary>
    internal static bool Covers(string? granted, string wanted)
    {
        static HashSet<string> Split(string s) => s.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x[(x.LastIndexOf('/') + 1)..]).Where(x => !x.Equals("offline_access", StringComparison.OrdinalIgnoreCase))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var have = Split(granted ?? Scope);
        return Split(wanted).All(have.Contains);
    }

    /// <summary>Signed in with the client ID of the settings and allowed <paramref name="wanted"/>.</summary>
    internal bool Allows(string wanted)
    {
        var clientId = _config.Get().MsTodo.ClientId;
        return SignedInAs(clientId) && LoadCredential() is { } cred && Covers(cred.Scope, wanted);
    }

    private readonly ConfigStore _config;
    private readonly ILogger<MsTodoService> _log;
    private readonly HttpClient _http;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _tokenGate = new(1, 1);
    private readonly SemaphoreSlim _readGate = new(1, 1);
    private readonly object _gate = new();
    private Credential? _credential;
    private bool _credentialRead;
    private volatile MsTodoSnapshot _snapshot = Empty(null);
    private string? _snapshotClient;
    private volatile MsTodoSignIn _signIn = new("signedOut");
    private CancellationTokenSource? _signInStop;
    private DateTimeOffset _nextPoll = DateTimeOffset.MinValue;
    private int _failures;
    private readonly Dictionary<string, (bool Done, DateTimeOffset Until)> _ticked = new(StringComparer.Ordinal);

    public MsTodoService(ConfigStore config, ILogger<MsTodoService> log)
        : this(config, log, new HttpClientHandler { AllowAutoRedirect = false }, TimeProvider.System) { }

    /// <summary>No redirects: tokens go to Microsoft's two hosts and nowhere else.</summary>
    internal MsTodoService(ConfigStore config, ILogger<MsTodoService> log, HttpMessageHandler handler, TimeProvider time)
    {
        _config = config;
        _log = log;
        _time = time;
        _http = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 8 * 1024 * 1024 };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("RevBox/" + AppPaths.Version);
    }

    internal string CredentialPath => _config.Path + ".mstodo.json";
    private long Now => _time.GetUtcNow().ToUnixTimeMilliseconds();

    internal static MsTodoSnapshot Empty(string? error) => new(false, error, null, []);

    /// <summary>A To Do widget on an enabled page, or a My day widget that shows tasks.</summary>
    internal static bool Wanted(AgentConfig c) => c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType || w.Type == "copilot" || MyDay.ShowsTasks(w));

    /// <summary>The list new tasks from the meeting copilot go to: the default "Tasks" list, else the first one.</summary>
    public string? DefaultListId()
    {
        var lists = _snapshot.Lists;
        return (lists.FirstOrDefault(l => l.Kind == "defaultList") ?? lists.FirstOrDefault())?.Id;
    }

    // ------------------------------------------------------------------ what the phone and the settings page read

    /// <summary>What GET /api/mstodo answers: never calls Microsoft.</summary>
    public object PhoneView()
    {
        var c = _config.Get();
        var signedIn = SignedInAs(c.MsTodo.ClientId);
        return new { enabled = c.MsTodo.Enabled, signedIn, snapshot = c.MsTodo.Enabled && signedIn && _snapshotClient == c.MsTodo.ClientId ? _snapshot : Empty(null) };
    }

    /// <summary>The sign-in state for the settings page.</summary>
    public MsTodoSignIn SignInState()
    {
        var current = _signIn;
        if (current.State is "waiting" or "error") return current;
        var c = _config.Get().MsTodo;
        if (!SignedInAs(c.ClientId)) return new("signedOut");
        // Outlook or Teams presence turned on after the sign-in: Microsoft has to be asked again for them
        return Covers(LoadCredential()?.Scope, ScopeFor(c)) ? new("signedIn") : new("moreAccess");
    }

    private bool SignedInAs(string? clientId) => clientId is not null && LoadCredential() is { } cred && cred.ClientId == clientId;

    // ------------------------------------------------------------------ sign-in (device code flow)

    /// <summary>Asks Microsoft for a device code and waits for the user to enter it, in the background.</summary>
    public async Task<MsTodoSignIn> StartSignIn(CancellationToken ct)
    {
        var c = _config.Get().MsTodo;
        if (!MsTodoConfig.ValidClientId(c.ClientId))
            return _signIn = new("error", Error: "Paste the Application (client) ID of your app registration first, then Save. See docs/MSTODO.md.");
        var clientId = c.ClientId!;
        var scope = ScopeFor(c);
        CancellationTokenSource stop;
        lock (_gate)
        {
            _signInStop?.Cancel();
            stop = _signInStop = new CancellationTokenSource();
        }
        try
        {
            var (status, body) = await PostForm(Authority + "devicecode", new() { ["client_id"] = clientId, ["scope"] = scope }, ct);
            if (status != 200 || body is null || Text(body["device_code"]) is not { } deviceCode || Text(body["user_code"]) is not { } userCode)
                return _signIn = new("error", Error: SignInError(body));
            var verification = Text(body["verification_uri"]) is { } v && IsMicrosoftPage(v) ? v : "https://microsoft.com/devicelogin";
            var expiresAt = Now + Math.Clamp(Number(body["expires_in"]) ?? 900, 60, 3600) * 1000;
            var interval = Math.Clamp(Number(body["interval"]) ?? 5, 1, 60);
            var waiting = new MsTodoSignIn("waiting", userCode, verification, expiresAt);
            _signIn = waiting;
            _ = Task.Run(() => WaitForSignIn(clientId, scope, deviceCode, interval, expiresAt, waiting, stop.Token));
            return waiting;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        {
            return _signIn = new("error", Error: "Could not reach Microsoft. Check the internet connection and try again.");
        }
    }

    private async Task WaitForSignIn(string clientId, string scope, string deviceCode, long interval, long expiresAt, MsTodoSignIn waiting, CancellationToken ct)
    {
        try
        {
            while (!ct.IsCancellationRequested && Now < expiresAt)
            {
                await Task.Delay(TimeSpan.FromSeconds(interval), _time, ct);
                var (status, body) = await PostForm(Authority + "token", new()
                {
                    ["grant_type"] = "urn:ietf:params:oauth:grant-type:device_code",
                    ["client_id"] = clientId,
                    ["device_code"] = deviceCode,
                }, ct);
                if (ct.IsCancellationRequested) return;
                if (status == 200 && body is not null && Text(body["refresh_token"]) is { Length: > 0 } refresh)
                {
                    SaveCredential(new(clientId, refresh, Text(body["access_token"]), Now + (Number(body["expires_in"]) ?? 3600) * 1000,
                        Text(body["scope"]) is { Length: > 0 } granted ? granted + " offline_access" : scope));
                    lock (_gate) _nextPoll = DateTimeOffset.MinValue;
                    if (ReferenceEquals(_signIn, waiting)) _signIn = new("signedIn");
                    _log.LogInformation("mstodo: signed in");
                    return;
                }
                switch (Text(body?["error"]))
                {
                    case "authorization_pending": continue;
                    case "slow_down": interval += 5; continue;
                    case "authorization_declined":
                        Fail(waiting, "The sign-in was declined. Try again.");
                        return;
                    case "expired_token":
                        Fail(waiting, "The code expired. Click Sign in again.");
                        return;
                    default:
                        Fail(waiting, SignInError(body));
                        return;
                }
            }
            if (!ct.IsCancellationRequested) Fail(waiting, "The code expired. Click Sign in again.");
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            Fail(waiting, "Could not reach Microsoft. Check the internet connection and try again.");
        }
    }

    private void Fail(MsTodoSignIn waiting, string error)
    {
        if (ReferenceEquals(_signIn, waiting)) _signIn = new("error", Error: error);
    }

    /// <summary>Forgets the sign-in: the token file is deleted and the lists leave the phone.</summary>
    public void SignOut()
    {
        lock (_gate)
        {
            _signInStop?.Cancel();
            _signInStop = null;
            _ticked.Clear();
        }
        _tokenGate.Wait();
        try
        {
            _credential = null;
            _credentialRead = true;
            try { File.Delete(CredentialPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
        finally { _tokenGate.Release(); }
        _snapshot = Empty(null);
        _snapshotClient = null;
        _signIn = new("signedOut");
        _log.LogInformation("mstodo: signed out");
    }

    private static string SignInError(JsonNode? body)
    {
        var code = Text(body?["error"]);
        var description = Text(body?["error_description"]) ?? "";
        // AADSTS700016: no such app; AADSTS7000218: the app is not a public client; AADSTS50059/90002: the tenant
        if (description.Contains("AADSTS700016", StringComparison.Ordinal))
            return "Microsoft does not know this client ID. Check the Application (client) ID of your app registration (docs/MSTODO.md).";
        if (description.Contains("AADSTS7000218", StringComparison.Ordinal))
            return "Turn on \"Allow public client flows\" in your app registration's Authentication page (docs/MSTODO.md).";
        if (description.Contains("AADSTS50194", StringComparison.Ordinal) || description.Contains("AADSTS50020", StringComparison.Ordinal))
            return "Your app registration must accept personal Microsoft accounts: choose \"Accounts in any organizational directory and personal Microsoft accounts\" (docs/MSTODO.md).";
        // AADSTS65001 / 90094 / 90095: the organization lets only an administrator allow these permissions
        if (description.Contains("AADSTS65001", StringComparison.Ordinal) || description.Contains("AADSTS90094", StringComparison.Ordinal)
            || description.Contains("AADSTS90095", StringComparison.Ordinal))
            return "Your organization asks an administrator to allow these permissions once (Enterprise applications › your app › Permissions › Grant admin consent). See docs/MSTODO.md.";
        return code is null ? "Microsoft refused the sign-in. See docs/MSTODO.md." : $"Microsoft refused the sign-in ({code}). See docs/MSTODO.md.";
    }

    private static bool IsMicrosoftPage(string url) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps
        && (u.Host == "microsoft.com" || u.Host.EndsWith(".microsoft.com", StringComparison.Ordinal) || u.Host == "login.microsoftonline.com");

    // ------------------------------------------------------------------ tokens

    private Credential? LoadCredential()
    {
        if (_credentialRead) return _credential;
        try
        {
            if (File.Exists(CredentialPath))
                _credential = JsonSerializer.Deserialize<Credential>(File.ReadAllText(CredentialPath), JsonOptions);
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException) { _credential = null; }
        _credentialRead = true;
        return _credential;
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private void SaveCredential(Credential credential)
    {
        var temporary = CredentialPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        Directory.CreateDirectory(Path.GetDirectoryName(CredentialPath)!);
        AppPaths.WriteAllTextPrivate(temporary, JsonSerializer.Serialize(credential, JsonOptions));
        File.Move(temporary, CredentialPath, overwrite: true);
        _credential = credential;
        _credentialRead = true;
    }

    /// <summary>A valid access token for <paramref name="clientId"/>, refreshed when it is about to expire (or <paramref name="force"/>).</summary>
    private async Task<string> Access(string clientId, bool force, CancellationToken ct)
    {
        await _tokenGate.WaitAsync(ct);
        try
        {
            if (LoadCredential() is not { } cred || cred.ClientId != clientId) throw new MsTodoException(SignInFirst, auth: true);
            if (!force && cred.Access is { Length: > 0 } access && cred.Expires - Now > 60_000) return access;
            var (status, body) = await PostForm(Authority + "token", new()
            {
                ["grant_type"] = "refresh_token",
                ["client_id"] = clientId,
                ["refresh_token"] = cred.Refresh,
                ["scope"] = cred.Scope ?? Scope,
            }, ct);
            if (status == 200 && body is not null && Text(body["access_token"]) is { Length: > 0 } fresh)
            {
                SaveCredential(new(clientId, Text(body["refresh_token"]) is { Length: > 0 } rotated ? rotated : cred.Refresh, fresh,
                    Now + (Number(body["expires_in"]) ?? 3600) * 1000, cred.Scope));
                return fresh;
            }
            if (Text(body?["error"]) is "invalid_grant" or "interaction_required" or "invalid_client" or "unauthorized_client")
            {
                _credential = null;
                try { File.Delete(CredentialPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                throw new MsTodoException("The Microsoft sign-in expired or was revoked. Sign in again in Settings › General › Microsoft To Do.", auth: true);
            }
            throw new MsTodoException("Microsoft did not renew the sign-in. The agent will retry automatically.");
        }
        finally { _tokenGate.Release(); }
    }

    // ------------------------------------------------------------------ reading

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try { await Tick(ct); }
            catch (OperationCanceledException) when (ct.IsCancellationRequested) { return; }
            catch (Exception ex) { _log.LogWarning("mstodo: {Msg}", ex.GetType().Name); }
            try { await Task.Delay(TimeSpan.FromSeconds(5), _time, ct); } catch (OperationCanceledException) { return; }
        }
    }

    /// <summary>One turn of the loop: read the lists when To Do is on, signed in, used by a widget and a reading is due.</summary>
    internal async Task Tick(CancellationToken ct)
    {
        var c = _config.Get();
        var clientId = c.MsTodo.ClientId;
        if (!c.MsTodo.Enabled || !MsTodoConfig.ValidClientId(clientId) || !SignedInAs(clientId))
        {
            if (_snapshotClient is not null) { _snapshot = Empty(null); _snapshotClient = null; }
            return;
        }
        if (!Wanted(c)) return;
        DateTimeOffset next;
        lock (_gate) next = _nextPoll;
        if (_time.GetUtcNow() < next) return;
        await Refresh(clientId!, ct);
    }

    /// <summary>Reads every list and its open tasks now, and publishes them.</summary>
    internal async Task Refresh(string clientId, CancellationToken ct)
    {
        await _readGate.WaitAsync(ct);
        try
        {
            var lists = await Read(clientId, ct);
            var now = _time.GetUtcNow();
            lock (_gate)
            {
                _snapshot = new(true, null, now.ToUnixTimeMilliseconds(), WithTicks(lists, now));
                _snapshotClient = clientId;
                _failures = 0;
                _nextPoll = now + PollEvery;
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            var now = _time.GetUtcNow();
            var message = UserError(ex);
            lock (_gate)
            {
                _failures++;
                _nextPoll = now + SteamMonitor.RateLimitDelay(_failures, null);
                var kept = _snapshotClient == clientId && ex is not MsTodoException { Auth: true } ? _snapshot : Empty(null);
                _snapshot = kept with { Connected = false, Error = message };
                _snapshotClient = clientId;
            }
            _log.LogInformation("mstodo: {Msg}", message); // never a token, a list or a task
        }
        finally { _readGate.Release(); }
    }

    /// <summary>The tasks ticked on the phone keep their new state for <see cref="TickHold"/>: a reading begun before the tick may not undo it.</summary>
    private List<MsTodoList> WithTicks(List<MsTodoList> lists, DateTimeOffset now)
    {
        foreach (var stale in _ticked.Where(t => t.Value.Until <= now).Select(t => t.Key).ToList()) _ticked.Remove(stale);
        if (_ticked.Count == 0) return lists;
        return lists.Select(l => l with
        {
            Tasks = l.Tasks.Select(t => _ticked.TryGetValue(t.Id, out var tick) && tick.Done != t.Done ? t with { Done = tick.Done } : t).ToList(),
        }).ToList();
    }

    private async Task<List<MsTodoList>> Read(string clientId, CancellationToken ct)
    {
        var result = new List<MsTodoList>();
        await foreach (var list in Pages(Graph + "lists", clientId, MaxLists, ct))
        {
            if (Text(list["id"]) is not { } id || !IsId(id)) continue;
            var name = Clean(Text(list["displayName"])) ?? "…";
            var kind = Text(list["wellknownListName"]) is { } k && k is "defaultList" or "flaggedEmails" ? k : "none";
            var tasks = new List<(MsTodoTask Task, int Index)>();
            var filter = Uri.EscapeDataString("status ne 'completed'");
            await foreach (var task in Pages($"{Graph}lists/{Uri.EscapeDataString(id)}/tasks?$filter={filter}&$top=100", clientId, MaxTasks, ct))
            {
                if (Text(task["id"]) is not { } taskId || !IsId(taskId)) continue;
                tasks.Add((new(taskId, Clean(Text(task["title"])) ?? "…", Text(task["status"]) == "completed",
                    Text(task["importance"]) == "high", DueDay(task["dueDateTime"])), tasks.Count));
            }
            // important first, then by due day (undated last), then in Microsoft's order
            var ordered = tasks.OrderBy(t => t.Task.Important ? 0 : 1).ThenBy(t => t.Task.Due ?? "9999").ThenBy(t => t.Index).Select(t => t.Task).ToList();
            result.Add(new(id, name, kind, ordered));
        }
        // the default "Tasks" list first, then the others in Microsoft's order
        return result.OrderBy(l => l.Kind == "defaultList" ? 0 : 1).ToList();
    }

    /// <summary>The items of a Graph collection, following @odata.nextLink (only to graph.microsoft.com) up to <paramref name="max"/>.</summary>
    private async IAsyncEnumerable<JsonObject> Pages(string url, string clientId, int max, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        var count = 0;
        string? next = url;
        while (next is not null && count < max)
        {
            var page = await Send(HttpMethod.Get, next, null, clientId, ct) as JsonObject;
            foreach (var item in (page?["value"] as JsonArray ?? []).OfType<JsonObject>())
            {
                if (count++ >= max) yield break;
                yield return item;
            }
            next = Text(page?["@odata.nextLink"]) is { } link && link.StartsWith(GraphRoot, StringComparison.Ordinal) ? link : null;
        }
    }

    /// <summary>A Graph read for Outlook and Teams presence (<see cref="Microsoft365"/>), with the sign-in of the settings.</summary>
    internal async Task<JsonNode?> GraphGet(string url, CancellationToken ct, string? prefer = null)
    {
        var clientId = _config.Get().MsTodo.ClientId;
        if (!MsTodoConfig.ValidClientId(clientId) || !SignedInAs(clientId)) throw new MsTodoException(SignInFirst, auth: true);
        return await Send(HttpMethod.Get, url, null, clientId!, ct, prefer);
    }

    /// <summary>A Graph write for the My day widget (the Teams status), with the sign-in of the settings.</summary>
    internal async Task<JsonNode?> GraphPost(string url, JsonNode body, CancellationToken ct)
    {
        var clientId = _config.Get().MsTodo.ClientId;
        if (!MsTodoConfig.ValidClientId(clientId) || !SignedInAs(clientId)) throw new MsTodoException(SignInFirst, auth: true);
        return await Send(HttpMethod.Post, url, body, clientId!, ct);
    }

    private async Task<JsonNode?> Send(HttpMethod method, string url, JsonNode? body, string clientId, CancellationToken ct, string? prefer = null)
    {
        for (var attempt = 0; attempt < 2; attempt++)
        {
            var access = await Access(clientId, attempt > 0, ct);
            using var request = new HttpRequestMessage(method, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", access);
            if (prefer is not null) request.Headers.TryAddWithoutValidation("Prefer", prefer);
            if (body is not null) request.Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json");
            using var response = await _http.SendAsync(request, ct);
            if (response.StatusCode == HttpStatusCode.Unauthorized && attempt == 0) continue;
            if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                throw new MsTodoException("Microsoft refused access to To Do. Sign in again in Settings › General › Microsoft To Do.", auth: true);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new MsTodoException("That task or list is no longer in Microsoft To Do.", missing: true);
            if (response.StatusCode == HttpStatusCode.TooManyRequests)
                throw new MsTodoException("Microsoft To Do is rate limiting requests. The agent will retry automatically.");
            if (!response.IsSuccessStatusCode)
                throw new MsTodoException($"Microsoft To Do is temporarily unavailable (HTTP {(int)response.StatusCode}).");
            var text = await response.Content.ReadAsStringAsync(ct);
            try { return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text); }
            catch (JsonException) { throw new MsTodoException("Microsoft To Do returned an unreadable response."); }
        }
        throw new MsTodoException("Microsoft refused access to To Do. Sign in again in Settings › General › Microsoft To Do.", auth: true);
    }

    private async Task<(int Status, JsonNode? Body)> PostForm(string url, Dictionary<string, string> form, CancellationToken ct)
    {
        using var response = await _http.PostAsync(url, new FormUrlEncodedContent(form), ct);
        var text = await response.Content.ReadAsStringAsync(ct);
        JsonNode? body = null;
        try { body = string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text); } catch (JsonException) { }
        return ((int)response.StatusCode, body);
    }

    // ------------------------------------------------------------------ ticking a task from the phone

    /// <summary>
    /// Marks a task completed (or not) in Microsoft To Do, by its list and id: only a task in the list the phone was given,
    /// while a To Do widget is on an enabled page. Returns an error message, or null when it worked.
    /// </summary>
    public async Task<string?> Toggle(string? listId, string? taskId, bool done, CancellationToken ct)
    {
        var c = _config.Get();
        var clientId = c.MsTodo.ClientId;
        if (!c.MsTodo.Enabled || !Wanted(c)) return "Microsoft To Do is off";
        if (!MsTodoConfig.ValidClientId(clientId) || !SignedInAs(clientId)) return SignInFirst;
        var snapshot = _snapshot;
        if (_snapshotClient != clientId || string.IsNullOrEmpty(listId) || string.IsNullOrEmpty(taskId)
            || snapshot.Lists.FirstOrDefault(l => l.Id == listId) is not { } list || list.Tasks.All(t => t.Id != taskId))
            return "That task is no longer in the list";
        try
        {
            await Send(HttpMethod.Patch, $"{Graph}lists/{Uri.EscapeDataString(listId)}/tasks/{Uri.EscapeDataString(taskId)}",
                new JsonObject { ["status"] = done ? "completed" : "notStarted" }, clientId!, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _log.LogInformation("mstodo: a task could not be changed: {Msg}", UserError(ex));
            if (ex is MsTodoException { Missing: true }) lock (_gate) _nextPoll = DateTimeOffset.MinValue;
            return UserError(ex);
        }
        var now = _time.GetUtcNow();
        lock (_gate)
        {
            _ticked[taskId] = (done, now + TickHold);
            var current = _snapshot;
            _snapshot = current with
            {
                Lists = current.Lists.Select(l => l.Id != listId ? l : l with
                {
                    Tasks = l.Tasks.Select(t => t.Id == taskId ? t with { Done = done } : t).ToList(),
                }).ToList(),
            };
        }
        return null;
    }

    /// <summary>
    /// Adds a task with <paramref name="title"/> to a list the phone was given (the My day widget's "+ Add"), while a widget
    /// shows To Do. Returns an error message, or null when it worked; the new task is in the lists at once.
    /// </summary>
    public async Task<string?> Add(string? listId, string? title, CancellationToken ct)
    {
        var c = _config.Get();
        var clientId = c.MsTodo.ClientId;
        if (!c.MsTodo.Enabled || !Wanted(c)) return "Microsoft To Do is off";
        if (!MsTodoConfig.ValidClientId(clientId) || !SignedInAs(clientId)) return SignInFirst;
        var name = Clean(title);
        if (name is null) return "Write the task first";
        var snapshot = _snapshot;
        if (_snapshotClient != clientId || string.IsNullOrEmpty(listId) || snapshot.Lists.All(l => l.Id != listId))
            return "That list is no longer in Microsoft To Do";
        JsonNode? created;
        try
        {
            created = await Send(HttpMethod.Post, $"{Graph}lists/{Uri.EscapeDataString(listId)}/tasks", new JsonObject { ["title"] = name }, clientId!, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { throw; }
        catch (Exception ex)
        {
            _log.LogInformation("mstodo: a task could not be added: {Msg}", UserError(ex));
            return UserError(ex);
        }
        lock (_gate)
        {
            if (Text(created?["id"]) is { } id && IsId(id))
            {
                var current = _snapshot;
                _snapshot = current with
                {
                    Lists = current.Lists.Select(l => l.Id != listId ? l : l with { Tasks = [.. l.Tasks, new MsTodoTask(id, name, false, false, null)] }).ToList(),
                };
            }
            _nextPoll = DateTimeOffset.MinValue; // and read again soon, in Microsoft's own order
        }
        return null;
    }

    // ------------------------------------------------------------------ helpers

    internal static string UserError(Exception ex) => ex switch
    {
        MsTodoException safe => safe.Message,
        HttpRequestException => "Could not reach Microsoft To Do. Check the internet connection and try again.",
        OperationCanceledException => "Microsoft To Do did not respond in time. Try again later.",
        _ => "Could not read Microsoft To Do. Check its settings and try again.",
    };

    /// <summary>A Graph id: letters, digits and the few signs Graph uses (base64 with "=", "-" and "_"), at most 512 characters.</summary>
    internal static bool IsId(string id) => id.Length is > 0 and <= 512 && id.All(ch => char.IsAsciiLetterOrDigit(ch) || ch is '=' or '-' or '_' or '+' or '/');

    /// <summary>The due day of a dueDateTime ({ "dateTime": "2026-12-10T00:00:00.0000000", "timeZone": "UTC" }) as "yyyy-MM-dd".</summary>
    internal static string? DueDay(JsonNode? due)
    {
        if (Text(due?["dateTime"]) is not { Length: >= 10 } text) return null;
        return DateTime.TryParseExact(text[..10], "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _) ? text[..10] : null;
    }

    /// <summary>One line, at most <see cref="MaxName"/> characters, never cut inside a surrogate pair; null when empty.</summary>
    internal static string? Clean(string? text) => TrelloMonitor.Clean(text);

    private static string? Text(JsonNode? value) => value is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static long? Number(JsonNode? value) =>
        value is JsonValue v ? v.TryGetValue<long>(out var n) ? n : v.TryGetValue<int>(out var i) ? i
            : v.TryGetValue<string>(out var s) && long.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out var p) ? p : null : null;
}

internal sealed class MsTodoException(string message, bool auth = false, bool missing = false) : Exception(message)
{
    /// <summary>The sign-in no longer works: the lists leave the phone until the user signs in again.</summary>
    public bool Auth { get; } = auth;
    /// <summary>Graph answered 404: the task or list was deleted elsewhere.</summary>
    public bool Missing { get; } = missing;
}

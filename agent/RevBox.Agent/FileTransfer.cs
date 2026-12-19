using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace RevBox.Agent;

/// <summary>
/// Settings › General › Files: where the files sent from the phone land on this computer, and how big one may be. The
/// folder never goes to the phone (it is not in <see cref="AgentConfig.ToPublic"/>).
/// </summary>
public sealed class FilesConfig
{
    /// <summary>The folder files from the phone land in; null or empty = Downloads\RevBox.</summary>
    public string? Folder { get; set; }
    /// <summary>Open the folder (with the file selected) when one arrives.</summary>
    public bool OpenFolder { get; set; }
    /// <summary>"Send to › RevBox" in the right-click menu of Windows' File Explorer.</summary>
    public bool SendToMenu { get; set; } = true;
    /// <summary>The largest file either way, in MB.</summary>
    public int MaxMb { get; set; } = 2048;

    internal const int MinMb = 1, MaxMaxMb = 16 * 1024;

    internal static FilesConfig Normalized(FilesConfig? c)
    {
        c ??= new();
        c.Folder = string.IsNullOrWhiteSpace(c.Folder) ? null : c.Folder.Trim();
        c.MaxMb = Math.Clamp(c.MaxMb, MinMb, MaxMaxMb);
        return c;
    }
}

/// <summary>A file sent either way, as the Files widget lists it: never the folder or the path, only the name.</summary>
/// <param name="Dir">"in": from the phone to this computer; "out": from this computer to the phone.</param>
/// <param name="State">"part" (on its way), "done" (arrived here), "text" (put on the clipboard), "link" (opened here, the
/// name is its site), "ready" (waiting for the phone) or "sent" (on the phone).</param>
public sealed record FileItem(string Id, string Name, long Size, string Dir, long At, string State, long Done);

/// <summary>What GET /api/files answers.</summary>
public sealed record FilesView(string Computer, int MaxMb, IReadOnlyList<FileItem> Items);

/// <summary>
/// The Files widget: files, a text or a link from the phone to this computer, and files from this computer to the phone.
///  - Phone → computer: the app sends a file in pieces of at most <see cref="MaxChunk"/> (a WebView cannot send a request
///    body, and a phone keeps little memory), each at the offset the computer has so far, so a dropped connection resumes.
///    The pieces gather in a hidden ".part" file in the folder, which gets the file's own name (never over another file)
///    once all of it is there.
///  - Computer → phone: Explorer's "Send to › RevBox" (or the settings page) offers files by their path; the phone fetches
///    each by the id it was given, only while it is offered (a day), and never any other file of this computer.
///  - A text goes onto this computer's clipboard; a link (http or https only) opens in the default browser.
/// Everything travels over the USB tunnel or the paired Wi-Fi connection, never the internet. Only with a Files widget on
/// an enabled page.
/// </summary>
public sealed partial class FileTransfer(ConfigStore config, ILogger<FileTransfer> log)
{
    public const string WidgetType = "files";
    internal const int MaxChunk = 8 * 1024 * 1024;
    internal const int MaxItems = 30;
    internal const int MaxText = 100_000;
    internal const int MaxNameLength = 120;
    internal static readonly TimeSpan OfferFor = TimeSpan.FromDays(1);

    private readonly object _gate = new();
    private readonly List<FileItem> _items = [];
    private readonly Dictionary<string, string> _offered = new(StringComparer.Ordinal); // id → path on this computer
    private readonly Dictionary<string, string> _arrived = new(StringComparer.Ordinal); // id → path, for Show in folder

    /// <summary>A file arrived from the phone: its name (the tray says so).</summary>
    public event Action<string>? Received;

    /// <summary>Tests: the folder instead of the settings' and Downloads.</summary>
    internal string? FolderOverride { get; init; }
    /// <summary>Tests: what opening the folder, a link or the clipboard does.</summary>
    internal Action<string>? ShowInFolder { get; init; }
    internal Action<Uri>? OpenLink { get; init; }

    /// <summary>A Files widget on an enabled page (or an enabled card of a Smart Stack there).</summary>
    internal static bool Wanted(AgentConfig c) => c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType);

    /// <summary>The folder files from the phone land in: the settings' own, or Downloads\RevBox.</summary>
    public string Folder() => FolderOverride ?? config.Get().Files.Folder ?? Path.Combine(DownloadsFolder(), "RevBox");

    public FilesView View()
    {
        lock (_gate)
        {
            Expire(DateTimeOffset.UtcNow);
            return new(Environment.MachineName, config.Get().Files.MaxMb, _items.ToList());
        }
    }

    // ------------------------------------------------------------------ phone → computer

    /// <summary>
    /// One piece of a file from the phone. <paramref name="id"/> is the phone's own id for the file (32 hex digits),
    /// <paramref name="offset"/> where this piece starts, <paramref name="total"/> the whole file's size. Answers the
    /// status and either the bytes the computer has so far (to send the next piece from) or an error.
    /// </summary>
    public async Task<(int Status, object Body)> Upload(string? id, string? name, long offset, long total, Stream body, CancellationToken ct)
    {
        var c = config.Get();
        if (!Wanted(c)) return (403, new { error = "Add the Files widget to a page first" });
        if (id is null || !IdShape().IsMatch(id)) return (400, new { error = "Bad file id" });
        var max = (long)c.Files.MaxMb * 1024 * 1024;
        if (total < 0 || total > max) return (413, new { error = $"Files up to {c.Files.MaxMb} MB can be sent (Settings › Widgets & data › Files)" });
        var fileName = SafeName(name);
        string folder;
        try { folder = Folder(); Directory.CreateDirectory(folder); }
        catch (Exception ex) { log.LogWarning("files: the folder could not be made: {Msg}", ex.GetType().Name); return (500, new { error = "The folder for received files cannot be used" }); }
        var part = Path.Combine(folder, ".revbox-" + id + ".part");
        lock (_gate)
        {
            if (_items.FirstOrDefault(i => i.Id == id) is { State: "done" } done) return (200, new { done = done.Size, complete = true, name = done.Name });
        }
        var have = File.Exists(part) ? new FileInfo(part).Length : 0;
        if (offset != have) return (409, new { done = have });
        var buffer = new byte[81920];
        long written = 0;
        try
        {
            await using (var file = new FileStream(part, FileMode.Append, FileAccess.Write, FileShare.None))
            {
                int read;
                while ((read = await body.ReadAsync(buffer, ct)) > 0)
                {
                    written += read;
                    if (written > MaxChunk || have + written > total) return (413, new { error = "The piece is larger than announced" });
                    await file.WriteAsync(buffer.AsMemory(0, read), ct);
                }
            }
        }
        catch (IOException ex)
        {
            log.LogWarning("files: a piece could not be written: {Msg}", ex.GetType().Name);
            return (500, new { error = "The file could not be written on the computer (is the disk full?)" });
        }
        have += written;
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (have < total)
        {
            Remember(new FileItem(id, fileName, total, "in", now, "part", have));
            return (200, new { done = have, complete = false });
        }
        string final;
        try
        {
            final = FreeName(folder, fileName);
            File.Move(part, final);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.LogWarning("files: a received file could not be renamed: {Msg}", ex.GetType().Name);
            return (500, new { error = "The file could not be saved on the computer" });
        }
        var shown = Path.GetFileName(final);
        Remember(new FileItem(id, shown, total, "in", now, "done", total));
        lock (_gate) _arrived[id] = final;
        log.LogInformation("files: a file arrived from the phone ({Kb} KB)", total / 1024);
        try { Received?.Invoke(shown); } catch { }
        if (c.Files.OpenFolder) Show(final);
        return (200, new { done = total, complete = true, name = shown });
    }

    /// <summary>The phone's text onto this computer's clipboard. Null when done, else why not.</summary>
    public string? Text(string? text)
    {
        if (!Wanted(config.Get())) return "Add the Files widget to a page first";
        if (string.IsNullOrEmpty(text)) return "The phone's clipboard has no text";
        if (text.Length > MaxText) return "The text is too long";
        try { Clipboard.SetText(text); }
        catch (Exception ex) { log.LogWarning("files: clipboard: {Msg}", ex.GetType().Name); return "The computer's clipboard could not be used"; }
        var preview = text.Length > 60 ? text[..60] + "…" : text;
        Remember(new FileItem(Guid.NewGuid().ToString("N"), "«" + preview.ReplaceLineEndings(" ") + "»", text.Length, "in", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), "text", text.Length));
        return null;
    }

    /// <summary>Opens a web link from the phone in this computer's browser (http and https only). Null when done, else why not.</summary>
    public string? Link(string? url)
    {
        if (!Wanted(config.Get())) return "Add the Files widget to a page first";
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            return "Copy a web link (http or https) on the phone first";
        try { (OpenLink ?? FeedMonitor.OpenInBrowser)(uri); }
        catch (Exception ex) { log.LogWarning("files: a link could not be opened: {Msg}", ex.GetType().Name); return "The link could not be opened on the computer"; }
        Remember(new FileItem(Guid.NewGuid().ToString("N"), uri.Host, 0, "in", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), "link", 0));
        return null;
    }

    /// <summary>Shows a received file in its folder on this computer (the widget's tap on it). Null when done, else why not.</summary>
    public string? Reveal(string? id)
    {
        string? path;
        lock (_gate) path = id is not null && _arrived.TryGetValue(id, out var p) ? p : null;
        if (path is null || !File.Exists(path)) return "That file is no longer in the folder";
        Show(path);
        return null;
    }

    // ------------------------------------------------------------------ computer → phone

    /// <summary>
    /// Offers files of this computer to the phone (Explorer's Send to, the settings page): each must exist and be no bigger
    /// than the settings allow. Answers how many were offered and why any was not.
    /// </summary>
    public (int Offered, string? Error) Offer(IEnumerable<string> paths)
    {
        var c = config.Get();
        var max = (long)c.Files.MaxMb * 1024 * 1024;
        var offered = 0;
        string? error = Wanted(c) ? null : "Add the Files widget to a page of the phone to receive files there";
        foreach (var raw in paths.Take(50))
        {
            string full;
            try { full = Path.GetFullPath(raw); } catch { error ??= "A path could not be read"; continue; }
            var info = new FileInfo(full);
            if (!info.Exists) { error ??= Directory.Exists(full) ? "Folders cannot be sent, only files" : "A file was not found"; continue; }
            if (info.Length > max) { error ??= $"Files up to {c.Files.MaxMb} MB can be sent (Settings › Widgets & data › Files)"; continue; }
            var id = Guid.NewGuid().ToString("N");
            lock (_gate) _offered[id] = full;
            Remember(new FileItem(id, SafeName(info.Name), info.Length, "out", DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), "ready", 0));
            offered++;
        }
        if (offered > 0) log.LogInformation("files: {Count} file(s) offered to the phone", offered);
        return (offered, error);
    }

    /// <summary>An offered file, opened for reading, with its name and size; null when it is no longer offered or gone.</summary>
    public (Stream Stream, string Name, long Size)? Open(string? id)
    {
        if (!Wanted(config.Get()) || id is null) return null;
        string? path;
        FileItem? item;
        lock (_gate)
        {
            Expire(DateTimeOffset.UtcNow);
            path = _offered.TryGetValue(id, out var p) ? p : null;
            item = _items.FirstOrDefault(i => i.Id == id);
        }
        if (path is null || item is null) return null;
        try { return (new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 81920, useAsync: true), item.Name, new FileInfo(path).Length); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>The phone has saved an offered file: it shows as sent, and is not offered again.</summary>
    public bool Got(string? id)
    {
        if (id is null) return false;
        lock (_gate)
        {
            if (!_offered.Remove(id)) return false;
            var i = _items.FindIndex(x => x.Id == id);
            if (i >= 0) _items[i] = _items[i] with { State = "sent", Done = _items[i].Size };
            return true;
        }
    }

    // ------------------------------------------------------------------ helpers

    private void Remember(FileItem item)
    {
        lock (_gate)
        {
            _items.RemoveAll(i => i.Id == item.Id);
            _items.Insert(0, item);
            while (_items.Count > MaxItems)
            {
                var old = _items[^1];
                _items.RemoveAt(_items.Count - 1);
                _offered.Remove(old.Id);
                _arrived.Remove(old.Id);
            }
        }
    }

    /// <summary>Offers older than a day end (under the lock).</summary>
    private void Expire(DateTimeOffset now)
    {
        var limit = (now - OfferFor).ToUnixTimeMilliseconds();
        foreach (var old in _items.Where(i => i.State == "ready" && i.At < limit).ToList())
        {
            _offered.Remove(old.Id);
            _items.Remove(old);
        }
    }

    private void Show(string path)
    {
        try
        {
            if (ShowInFolder is { } show) { show(path); return; }
            if (OperatingSystem.IsWindows())
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true });
            else
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.GetDirectoryName(path)!) { UseShellExecute = true });
        }
        catch (Exception ex) { log.LogInformation("files: the folder could not be shown: {Msg}", ex.GetType().Name); }
    }

    [GeneratedRegex("^[0-9a-f]{32}$", RegexOptions.CultureInvariant)]
    private static partial Regex IdShape();

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL", "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    /// <summary>
    /// A name that is safe in any folder of Windows, macOS and Linux: no folder part, no characters Windows refuses, no
    /// control characters, no leading dot (a hidden file) or trailing dot or space, not a device name, at most
    /// <see cref="MaxNameLength"/> characters with the extension kept. "file" when nothing is left.
    /// </summary>
    internal static string SafeName(string? name)
    {
        var text = (name ?? "").Replace('\\', '/');
        text = text[(text.LastIndexOf('/') + 1)..];
        var chars = text.Where(ch => !char.IsControl(ch) && ch is not ('<' or '>' or ':' or '"' or '|' or '?' or '*')).ToArray();
        var clean = new string(chars).Trim().TrimStart('.').TrimEnd('.', ' ');
        if (clean.Length > MaxNameLength)
        {
            var ext = Path.GetExtension(clean);
            if (ext.Length > 16) ext = "";
            var stem = clean[..(MaxNameLength - ext.Length)];
            if (char.IsHighSurrogate(stem[^1])) stem = stem[..^1];
            clean = stem.TrimEnd('.', ' ') + ext;
        }
        if (clean.Length == 0) return "file";
        var bare = Path.GetFileNameWithoutExtension(clean);
        return ReservedNames.Contains(bare) ? "_" + clean : clean;
    }

    /// <summary>The name in <paramref name="folder"/>, or "name (2).ext", "name (3).ext"… when it is taken: never over a file.</summary>
    internal static string FreeName(string folder, string name)
    {
        var path = Path.Combine(folder, name);
        if (!File.Exists(path) && !Directory.Exists(path)) return path;
        var stem = Path.GetFileNameWithoutExtension(name);
        var ext = Path.GetExtension(name);
        for (var n = 2; n < 10_000; n++)
        {
            path = Path.Combine(folder, $"{stem} ({n}){ext}");
            if (!File.Exists(path) && !Directory.Exists(path)) return path;
        }
        return Path.Combine(folder, $"{stem} ({Guid.NewGuid():N}){ext}");
    }

    /// <summary>The user's Downloads folder (Windows' own, wherever it was moved), or ~/Downloads.</summary>
    internal static string DownloadsFolder()
    {
        if (OperatingSystem.IsWindows())
        {
            try
            {
                if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, 0, out var ptr) == 0)
                {
                    try { if (Marshal.PtrToStringUni(ptr) is { Length: > 0 } path) return path; }
                    finally { Marshal.FreeCoTaskMem(ptr); }
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid rfid, uint flags, nint token, out nint path);
}

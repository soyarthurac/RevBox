using System.Text.Json.Serialization;

namespace RevBox.Agent;

/// <summary>A copy: a text, or a picture (PNG, kept in memory; the phone fetches it by id) with its size in pixels.</summary>
public sealed record ClipItem(int Id, string Text, int Chars, long At, [property: JsonIgnore] byte[]? Png = null, int Width = 0, int Height = 0)
{
    public bool Image => Png is not null;
}

/// <summary>
/// Clipboard history widget: the last <see cref="MaxItems"/> texts and pictures copied on this computer, so the phone can
/// put one back (pictures since 1.0.1: a screenshot or a copied image, at most <see cref="MaxImageBytes"/> as PNG).
/// Nothing is recorded unless a Clipboard history widget on an enabled page has "Remember what is copied" switched on
/// (off by default); turning it off, or removing or hiding the widget, forgets the list. The texts are kept in memory
/// only: never written to disk and never logged. A copy that Windows marks as private
/// (ExcludeClipboardContentFromMonitorProcessing, CanIncludeInClipboardHistory = 0 or Clipboard Viewer Ignore, which
/// password managers that support them set) is never taken; a program that sets none of them is not recognised.
/// Pasting into the window in front (Ctrl+V) is a second option of the tapped widget, also off by default: it types on
/// the computer.
/// Windows only for now: elsewhere the widget says so.
/// </summary>
public sealed class ClipboardHistory(ConfigStore config, ILogger<ClipboardHistory> log) : BackgroundService
{
    internal const int MaxItems = 10;
    internal const int MaxChars = 20_000;
    internal const int MaxImageBytes = 8 << 20, MaxImages = 5;
    /// <summary>What the phone gets of each text: the start, enough to recognise it.</summary>
    internal const int ShownChars = 300;
    private readonly object _gate = new();
    private readonly List<ClipItem> _items = [];
    private int _nextId = 1;
    /// <summary>Goes up on each <see cref="Clear"/>, so a copy read before the clear is not added after it.</summary>
    private int _generation;

    internal int Generation { get { lock (_gate) return _generation; } }

    private IEnumerable<WidgetConfig> Widgets() =>
        config.Get().Widgets(enabledPagesOnly: true).Where(w => w.Type == "clipboard");

    /// <summary>Recording is on while a widget on an enabled page allows it.</summary>
    public bool Recording => OperatingSystem.IsWindows() && Widgets().Any(w => w.Bool("record") == true);

    /// <summary>
    /// The tapped widget ("pageId/widgetId", see <see cref="PanelWidgets.Find"/>) on an enabled page this phone shows, when
    /// its "Remember" option is on. No other clipboard widget counts: each widget's own options decide.
    /// </summary>
    internal static WidgetConfig? Tapped(AgentConfig c, string? deviceId, string? widget) =>
        PanelWidgets.Find(c, deviceId, widget, "clipboard") is { } w && w.Bool("record") == true ? w : null;

    /// <summary>
    /// The list goes only to a phone that shows a recording Clipboard history widget itself: another phone paired with
    /// the same computer, whose pages have no such widget, gets nothing.
    /// </summary>
    internal static bool Shows(AgentConfig c, string? deviceId) => c.PagesFor(deviceId).Where(p => p.Enabled)
        .SelectMany(p => (p.Widgets ?? []).SelectMany(w => new[] { w }.Concat(StackWidgets.Children(w).Where(ch => ch.Enabled)
            .Select(ch => new WidgetConfig { Id = ch.Id, Type = ch.Type, Options = ch.Options }))))
        .Any(w => w.Type == "clipboard" && w.Bool("record") == true);

    /// <summary>Putting an item back also pastes it only when the tapped widget's own "paste" option is on.</summary>
    internal static bool Pastes(WidgetConfig w) => w.Bool("record") == true && w.Bool("paste") == true;

    public IReadOnlyList<ClipItem> Snapshot()
    {
        lock (_gate) return _items.Select(i => i with { Text = i.Text.Length > ShownChars ? i.Text[..ShownChars] + "…" : i.Text }).ToList();
    }

    /// <summary>Adds a copy at the top; an equal text already in the list moves up instead of showing twice.</summary>
    internal static List<ClipItem> Add(List<ClipItem> items, string text, int id, long at)
    {
        if (string.IsNullOrWhiteSpace(text) || text.Length > MaxChars) return items;
        var next = items.Where(i => i.Text != text).ToList();
        next.Insert(0, new ClipItem(id, text, text.Length, at));
        if (next.Count > MaxItems) next.RemoveRange(MaxItems, next.Count - MaxItems);
        return next;
    }

    /// <summary>
    /// Adds a copied picture at the top; the same picture already in the list moves up. Only the newest
    /// <see cref="MaxImages"/> pictures stay, so the list never holds more than a few megabytes.
    /// </summary>
    internal static List<ClipItem> AddImage(List<ClipItem> items, byte[] png, int width, int height, int id, long at)
    {
        if (png.Length is 0 or > MaxImageBytes || width <= 0 || height <= 0) return items;
        var next = items.Where(i => i.Png is null || !i.Png.AsSpan().SequenceEqual(png)).ToList();
        next.Insert(0, new ClipItem(id, "", 0, at, png, width, height));
        var pictures = 0;
        next = next.Where(i => i.Png is null || ++pictures <= MaxImages).ToList();
        if (next.Count > MaxItems) next.RemoveRange(MaxItems, next.Count - MaxItems);
        return next;
    }

    /// <summary>A picture of the list by id, for the phone (null when it is gone or is a text).</summary>
    public byte[]? Picture(int id) { lock (_gate) return _items.FirstOrDefault(i => i.Id == id)?.Png; }

    /// <summary>Adds a copied picture, unless the list was cleared since it was seen.</summary>
    internal void RememberImage(byte[] png, int width, int height, int? generation = null) =>
        Change(generation, items => AddImage(items, png, width, height, _nextId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

    /// <summary>Adds a copy, unless the list was cleared since it was seen (<paramref name="generation"/>).</summary>
    internal void Remember(string text, int? generation = null) =>
        Change(generation, items => Add(items, text, _nextId, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()));

    private void Change(int? generation, Func<List<ClipItem>, List<ClipItem>> add)
    {
        lock (_gate)
        {
            if (generation is { } g && g != _generation) return;
            var next = add(_items);
            if (ReferenceEquals(next, _items)) return;
            _nextId++;
            _items.Clear();
            _items.AddRange(next);
        }
    }

    public void Clear() { lock (_gate) { _items.Clear(); _generation++; } }

    /// <summary>Puts an item back on the clipboard (and pastes it when the tapped widget allows); false when it is gone.</summary>
    public UseResult Use(int id, WidgetConfig tapped) => Use(id, () => tapped);

    /// <summary>
    /// As above, with the tapped widget looked up again after the wait (<paramref name="tapped"/> answers null once it
    /// no longer remembers copies), so a tap queued behind another uses the widget's options as they are now.
    /// </summary>
    public UseResult Use(int id, Func<WidgetConfig?> tapped)
    {
        // one tap at a time from putting the text back to the Ctrl+V: a second tap in between would otherwise put its
        // own text on the clipboard first, and the first tap's Ctrl+V would paste that one. The item is looked up after
        // the wait, so a tap queued behind another never brings back text that Clear or turning Remember off removed.
        _using.Wait();
        try
        {
            if (!Recording || tapped() is not { } widget) return UseResult.Refused;
            string? text;
            lock (_gate) text = _items.FirstOrDefault(i => i.Id == id)?.Text;
            byte[]? png;
            lock (_gate) png = _items.FirstOrDefault(i => i.Id == id)?.Png;
            if (text is null) return UseResult.Gone;
            try { if (png is not null) SetPicture(png); else Clipboard.SetText(text); }
            catch (Exception ex) { log.LogDebug("clipboard history: {Msg}", ex.Message); return UseResult.Busy; } // never the text itself
            if (Pastes(widget)) Paste?.Invoke();
            return UseResult.Done;
        }
        finally { _using.Release(); }
    }

    /// <summary>What a tap did: done, refused (the widget no longer remembers copies), gone (no such item) or busy (the clipboard could not be written).</summary>
    public enum UseResult { Done, Refused, Gone, Busy }

    private readonly SemaphoreSlim _using = new(1, 1);

    /// <summary>Ctrl+V into the window in front, after a moment for the clipboard to settle; tests watch it instead.</summary>
    internal Action? Paste =
#if WINDOWS
        () => { Thread.Sleep(80); KeySender.SendKeys("ctrl+v"); };
#else
        null;
#endif

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
#if WINDOWS
        uint seen = 0;
        while (!ct.IsCancellationRequested)
        {
            await Task.Delay(500, ct);
            if (!Recording) { if (seen != 0) { Clear(); seen = 0; } continue; }
            var seq = GetClipboardSequenceNumber();
            if (seq == seen) continue;
            var first = seen == 0;
            seen = seq;
            if (first) continue; // only what is copied after recording starts, not what was on the clipboard before
            var generation = Generation; // a Clear() during the read below discards this copy
            var (text, picture) = ReadAllowed();
            if (text is not null) Remember(text, generation);
            else if (picture is { } p) RememberImage(p.Png, p.Width, p.Height, generation);
        }
#else
        log.LogDebug("clipboard history: Windows only");
        await Task.CompletedTask;
#endif
    }

#if WINDOWS
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern uint GetClipboardSequenceNumber();

    /// <summary>The copied text or picture, unless the app that copied it asked for it to be left out of clipboard history.</summary>
    private (string? Text, (byte[] Png, int Width, int Height)? Picture) ReadAllowed()
    {
        string? text = null;
        (byte[], int, int)? picture = null;
        var thread = new Thread(() =>
        {
            // another app may hold the clipboard for a moment: a few tries, then this copy is skipped
            for (int attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    var (t, marked) = ReadUnmarked();
                    text = t;
                    if (t is null && !marked) picture = ReadPicture();
                    return;
                }
                catch (System.Runtime.InteropServices.ExternalException) { Thread.Sleep(60); }
                catch (Exception ex) { log.LogDebug("clipboard history: {Msg}", ex.Message); return; }
            }
        });
        thread.SetApartmentState(ApartmentState.STA); // the clipboard is reached from a single-threaded apartment
        thread.IsBackground = true;
        thread.Start();
        thread.Join(3000);
        return (text, picture);
    }

    /// <summary>A copied picture as PNG (on an STA thread), at most 3840 pixels on its longer side, or null.</summary>
    private static (byte[] Png, int Width, int Height)? ReadPicture()
    {
        if (!System.Windows.Forms.Clipboard.ContainsImage()) return null;
        using var image = System.Windows.Forms.Clipboard.GetImage();
        if (image is null || image.Width <= 0 || image.Height <= 0) return null;
        var scale = Math.Min(1.0, 3840.0 / Math.Max(image.Width, image.Height));
        using var bitmap = scale < 1 ? new System.Drawing.Bitmap(image, (int)(image.Width * scale), (int)(image.Height * scale)) : new System.Drawing.Bitmap(image);
        using var ms = new MemoryStream();
        bitmap.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        return ms.Length > MaxImageBytes ? null : (ms.ToArray(), bitmap.Width, bitmap.Height);
    }

    /// <summary>Puts a picture back on the clipboard, from an STA thread as Windows wants.</summary>
    private static void SetPicture(byte[] png)
    {
        Exception? failed = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var ms = new MemoryStream(png);
                using var image = System.Drawing.Image.FromStream(ms);
                System.Windows.Forms.Clipboard.SetImage(image);
            }
            catch (Exception ex) { failed = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        thread.Join(3000);
        if (failed is not null) throw failed;
    }

    /// <summary>The clipboard's text (on an STA thread), or Marked when the app that copied it, a password manager say,
    /// asked for it to be left out of clipboard history and monitors.</summary>
    internal static (string? Text, bool Marked) ReadUnmarked()
    {
        var data = System.Windows.Forms.Clipboard.GetDataObject();
        if (data is null) return (null, false);
        if (data.GetDataPresent("ExcludeClipboardContentFromMonitorProcessing") || data.GetDataPresent("Clipboard Viewer Ignore")) return (null, true);
        if (data.GetDataPresent("CanIncludeInClipboardHistory") && data.GetData("CanIncludeInClipboardHistory") is MemoryStream ms
            && ms.Length >= 4 && BitConverter.ToInt32(ms.ToArray(), 0) == 0) return (null, true);
        return (data.GetDataPresent(System.Windows.Forms.DataFormats.UnicodeText)
            ? data.GetData(System.Windows.Forms.DataFormats.UnicodeText) as string : null, false);
    }
#else
    private static void SetPicture(byte[] png) => throw new PlatformNotSupportedException();
#endif
}

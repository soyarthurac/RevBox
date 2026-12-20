namespace RevBox.Agent;

/// <summary>
/// builtin:to-phone ("Continue on the phone"): the web page in front on the computer, or the link the key carries,
/// opens in the phone's browser. The address is read the way a person would: the browser's address bar is selected
/// (Ctrl+L), copied and left again (Esc); the clipboard is put back as it was.
/// </summary>
public static class ContinueOnPhone
{
    internal static readonly string[] Browsers = ["msedge", "chrome", "firefox", "brave", "opera", "vivaldi", "arc", "chromium", "librewolf", "zen"];

    /// <summary>Tests replace how the address bar is read.</summary>
    internal static Func<string?>? ReadAddress;

    internal static string? AsWebLink(string? text)
    {
        var t = (text ?? "").Trim();
        if (t.Length == 0 || t.Length > 4096 || t.Contains('\n')) return null;
        if (!t.Contains("://", StringComparison.Ordinal) && t.Contains('.') && !t.Contains(' ')) t = "https://" + t;
        return Uri.TryCreate(t, UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp) ? u.AbsoluteUri : null;
    }

    public static string? Link(string? args)
    {
        if (AsWebLink(args) is { } given) return given;
        if (ReadAddress is { } fake) return AsWebLink(fake());
#if WINDOWS
        var front = FrontWindow.Current()?.Process?.ToLowerInvariant() ?? "";
        if (!Browsers.Any(b => front.Contains(b, StringComparison.Ordinal))) return null;
        string? before = null;
        try { before = Clipboard.GetText(); } catch (Exception ex) when (ex is InvalidOperationException or TimeoutException) { }
        try
        {
            Shortcuts.PressKeysNow("ctrl+l"); Thread.Sleep(120);
            Shortcuts.PressKeysNow("ctrl+c"); Thread.Sleep(180);
            Shortcuts.PressKeysNow("escape");
            return AsWebLink(Clipboard.GetText());
        }
        finally
        {
            if (before is not null) try { Clipboard.SetText(before); } catch (Exception ex) when (ex is InvalidOperationException or TimeoutException) { }
        }
#else
        return null;
#endif
    }
}

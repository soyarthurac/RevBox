namespace RevBox.Agent;

/// <summary>
/// "Send to › RevBox" in the right-click menu of Windows' File Explorer (Settings › General › Files, on by default): a
/// shortcut in the user's SendTo folder that starts the agent with <see cref="Argument"/> and the chosen files. A second
/// start hands them to the running agent (<see cref="HandOver"/>), which offers them to the phone's Files widget.
/// Only the installed agent keeps the shortcut (a development run with --port leaves it alone). Windows only.
/// </summary>
public static class SendToMenu
{
    public const string Argument = "--send-to-phone";
    internal const string ShortcutName = "RevBox (phone).lnk";

    /// <summary>The paths after <see cref="Argument"/> in a start's arguments; empty without it.</summary>
    internal static List<string> PathsIn(string[] args) =>
        args.SkipWhile(a => a != Argument).Skip(1).TakeWhile(a => !a.StartsWith("--", StringComparison.Ordinal))
            .Where(a => a.Length > 0).ToList();

    internal static string? ShortcutPath() =>
        OperatingSystem.IsWindows() && Environment.GetFolderPath(Environment.SpecialFolder.SendTo) is { Length: > 0 } dir
            ? Path.Combine(dir, ShortcutName) : null;

    /// <summary>Makes or removes the shortcut to match the setting; errors are logged, never thrown.</summary>
    public static void Sync(bool wanted, ILogger log)
    {
        if (ShortcutPath() is not { } path || Environment.ProcessPath is not { } exe) return;
        try
        {
            if (!wanted)
            {
                if (File.Exists(path)) File.Delete(path);
                return;
            }
            if (File.Exists(path)) return;
            var shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType is null) return;
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic lnk = shell.CreateShortcut(path);
            lnk.TargetPath = exe;
            lnk.Arguments = Argument;
            lnk.WorkingDirectory = Path.GetDirectoryName(exe);
            lnk.IconLocation = exe + ",0";
            lnk.Description = "Send to the RevBox phone";
            lnk.Save();
        }
        catch (Exception ex) { log.LogInformation("send to: the shortcut could not be changed: {Msg}", ex.GetType().Name); }
    }

    /// <summary>A second start with files: gives them to the running agent on its local port. True when it took them.</summary>
    public static bool HandOver(int port, IReadOnlyList<string> paths)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
            var body = System.Text.Json.JsonSerializer.Serialize(new { paths = paths.Select(Path.GetFullPath).ToArray() });
            using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
            using var response = http.PostAsync($"http://127.0.0.1:{port}/api/settings/files/send", content).GetAwaiter().GetResult();
            return response.IsSuccessStatusCode;
        }
        catch { return false; }
    }
}

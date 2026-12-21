using System.Text.Json;
#if WINDOWS
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
#endif

namespace RevBox.Agent;

/// <summary>One window of the Open windows widget: its handle as a number, its title, the app that owns it.</summary>
public sealed record OpenWindow(long Id, string Title, string Process, string App, bool Minimized, bool Front);

/// <summary>What the Open windows widget reads: whether it can work here, and the windows (empty while no widget asks).</summary>
public sealed record OpenWindowsView(bool Supported, bool Enabled, IReadOnlyList<OpenWindow> Windows);

/// <summary>
/// The Open windows widget (Windows): the windows on the taskbar, as Alt+Tab lists them, and from the phone bringing one
/// to the front, minimizing, maximizing or closing it. Titles reach the phone only while an Open windows widget is on an
/// enabled page, and acting on a window needs that widget's own "Allow switching and closing windows" option.
/// Closing asks the window to close (WM_CLOSE), as its X button does, so an app with unsaved work still asks first.
/// </summary>
public static class OpenWindows
{
    public const string WidgetType = "windows";
    internal static readonly string[] Actions = ["focus", "minimize", "maximize", "close"];

    /// <summary>An Open windows widget is on an enabled page (or is an enabled card of a Smart Stack there).</summary>
    internal static bool Wanted(AgentConfig c) =>
        c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType);

    /// <summary>
    /// The Open windows widget <paramref name="widgetId"/> is on the enabled page <paramref name="pageId"/> (or is an enabled
    /// card of a Smart Stack there, "stack-id:card-id") and has "Allow switching and closing windows" on.
    /// </summary>
    internal static bool ControlAllowed(AgentConfig c, string? pageId, string? widgetId)
    {
        if (string.IsNullOrEmpty(widgetId) || string.IsNullOrEmpty(pageId)) return false;
        foreach (var w in c.Pages.Where(p => p.Enabled && p.Id == pageId).SelectMany(p => p.Widgets ?? []))
        {
            if (w.Id == widgetId) return w.Type == WidgetType && w.Bool("control") == true;
            foreach (var child in StackWidgets.Children(w))
                if (w.Id + ":" + child.Id == widgetId)
                    return child.Enabled && child.Type == WidgetType && child.Options?.TryGetValue("control", out var on) == true && on.ValueKind == JsonValueKind.True;
        }
        return false;
    }

    /// <summary>The windows for the phone: none unless a widget asks for them.</summary>
    public static OpenWindowsView View(AgentConfig c)
    {
        if (!OperatingSystem.IsWindows()) return new(false, false, []);
        if (!Wanted(c)) return new(true, false, []);
#if WINDOWS
        // titles only when some widget shows them ("Show the window titles"); otherwise the app name stands in for each
        var titles = c.Widgets(enabledPagesOnly: true).Any(w => w.Type == WidgetType && w.Bool("showTitles") != false);
        var list = List();
        return new(true, true, titles ? list : list.Select(w => w with { Title = w.App }).ToList());
#else
        return new(true, true, []);
#endif
    }

    /// <summary>Does <paramref name="action"/> on window <paramref name="id"/>; null when done, else why not.</summary>
    public static string? Act(AgentConfig c, long id, string? action, string? pageId, string? widgetId)
    {
        if (!OperatingSystem.IsWindows()) return "Open windows needs Windows";
        if (!ControlAllowed(c, pageId, widgetId))
            return "Switching windows is off: turn on \"Allow switching and closing windows\" in the Open windows widget's settings";
        if (action is null || !Actions.Contains(action)) return "Unknown action";
#if WINDOWS
        // only a window the widget could list: never another process's hidden or tool window by a made-up number
        var window = List().FirstOrDefault(w => w.Id == id);
        if (window is null) return "That window is no longer open";
        var handle = (nint)id;
        switch (action)
        {
            case "focus":
                return WindowsDeckNative.FocusHandle(handle) ? null : "Windows did not let the window come to the front";
            case "minimize":
                ShowWindow(handle, 6); // SW_MINIMIZE
                return null;
            case "maximize":
                ShowWindow(handle, IsZoomed(handle) ? 9 : 3); // SW_RESTORE when maximized, else SW_MAXIMIZE
                return null;
            case "close":
                return PostMessage(handle, 0x0010, 0, 0) ? null : "Could not ask the window to close"; // WM_CLOSE
        }
#endif
        return "Unknown action";
    }

#if WINDOWS
    /// <summary>The top-level windows the taskbar shows, front-most first (the order EnumWindows gives, the z-order).</summary>
    internal static List<OpenWindow> List()
    {
        var front = GetForegroundWindow();
        var own = Environment.ProcessId;
        var found = new List<(nint Handle, uint Pid, string Title)>();
        EnumWindows((h, _) =>
        {
            if (Listed(h))
            {
                var title = Title(h);
                if (title.Length > 0 && GetWindowThreadProcessId(h, out var pid) != 0 && pid != own) found.Add((h, pid, title));
            }
            return true;
        }, 0);
        var names = new Dictionary<uint, (string Process, string App)>();
        var list = new List<OpenWindow>(found.Count);
        foreach (var (h, pid, title) in found)
        {
            if (!names.TryGetValue(pid, out var name))
            {
                var process = "";
                try { using var p = Process.GetProcessById((int)pid); process = p.ProcessName; } catch { }
                name = (process, process.Length > 0 ? ProcessMonitor.Title((int)pid, process) : "");
                names[pid] = name;
            }
            if (name.Process.Length == 0) continue; // gone meanwhile
            // a Store app's window belongs to ApplicationFrameHost: show the app by its title instead of the host
            var app = name.Process.Equals("ApplicationFrameHost", StringComparison.OrdinalIgnoreCase) ? title : name.App;
            list.Add(new OpenWindow(h, title.Length > 200 ? title[..200] : title, name.Process, app, IsIconic(h), h == front));
        }
        return list;
    }

    /// <summary>Alt+Tab's rule: visible, not cloaked (another virtual desktop, a suspended Store app), no owner, not a tool window.</summary>
    private static bool Listed(nint h)
    {
        if (!IsWindowVisible(h) || GetWindow(h, 4) != 0) return false; // GW_OWNER
        var ex = GetWindowLongPtr(h, -20).ToInt64(); // GWL_EXSTYLE
        if ((ex & 0x80) != 0 && (ex & 0x40000) == 0) return false; // WS_EX_TOOLWINDOW without WS_EX_APPWINDOW
        if ((ex & 0x08000000) != 0 && (ex & 0x40000) == 0) return false; // WS_EX_NOACTIVATE
        if (DwmGetWindowAttribute(h, 14, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return false; // DWMWA_CLOAKED
        return true;
    }

    private static string Title(nint h)
    {
        var length = GetWindowTextLength(h);
        if (length <= 0) return "";
        var sb = new StringBuilder(Math.Min(length, 1024) + 1);
        GetWindowText(h, sb, sb.Capacity);
        return sb.ToString().Trim();
    }

    private delegate bool EnumWindowsProc(nint hwnd, nint param);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, nint param);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint h);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint h);
    [DllImport("user32.dll")] private static extern bool IsZoomed(nint h);
    [DllImport("user32.dll")] private static extern nint GetWindow(nint h, uint cmd);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint h, out WinRect r);
    [StructLayout(LayoutKind.Sequential)] private struct WinRect { public int Left, Top, Right, Bottom; }

    /// <summary>The box of the window in front, for a screenshot of it alone.</summary>
    internal static System.Drawing.Rectangle? FrontBounds()
    {
        var h = GetForegroundWindow();
        if (h == 0 || !GetWindowRect(h, out var r) || r.Right <= r.Left || r.Bottom <= r.Top) return null;
        return new System.Drawing.Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
    }
    [DllImport("user32.dll")] private static extern bool ShowWindow(nint h, int mode);
    [DllImport("user32.dll")] private static extern bool PostMessage(nint h, uint msg, nint w, nint l);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] private static extern nint GetWindowLongPtr(nint h, int index);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowTextLength(nint h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(nint h, StringBuilder text, int max);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint h, int attribute, out int value, int size);
#endif
}

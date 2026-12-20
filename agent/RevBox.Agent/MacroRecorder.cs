#if WINDOWS
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RevBox.Agent;

/// <summary>
/// Records the keys and clicks of this computer for a macro while Settings › Shortcuts › Record is on, through Windows'
/// low-level keyboard and mouse hooks on a thread of its own. Nothing is kept but the list in memory, it stops by itself
/// after two minutes, and only the settings page on this computer can start it (it is not allowed over the LAN).
/// </summary>
public static class MacroRecorder
{
    private static readonly TimeSpan MaxLength = TimeSpan.FromMinutes(2);
    private const int MaxEvents = 4000;
    private static readonly object Gate = new();
    private static List<MacroRecording.Event>? _events;
    private static Thread? _thread;
    private static uint _threadId;
    private static Stopwatch _clock = new();
    // kept alive while the hooks are set: the garbage collector must not take the delegates Windows calls
    private static HookProc? _keyProc, _mouseProc;

    public static bool Recording { get { lock (Gate) return _thread is not null; } }

    /// <summary>Starts recording; null when it started, else why not.</summary>
    public static string? Start()
    {
        lock (Gate)
        {
            if (_thread is not null) return null;
            _events = [];
            _clock = Stopwatch.StartNew();
            var ready = new ManualResetEventSlim();
            string? error = null;
            _thread = new Thread(() => Run(ready, e => error = e)) { IsBackground = true, Name = "RevBox macro recorder" };
            _thread.Start();
            ready.Wait(TimeSpan.FromSeconds(3));
            if (error is not null) { _thread = null; return error; }
            return null;
        }
    }

    /// <summary>Stops and returns the recorded steps (the click on Stop itself is left out).</summary>
    public static List<string> Stop()
    {
        List<MacroRecording.Event> events;
        lock (Gate)
        {
            if (_thread is null) return [];
            PostThreadMessageW(_threadId, WmQuit, 0, 0);
            _thread.Join(TimeSpan.FromSeconds(2));
            _thread = null;
            events = _events ?? [];
            _events = null;
        }
        // the click on the settings page's Stop button, and anything after the last key or click before it
        while (events.Count > 0 && events[^1].Kind == MacroRecording.Kind.KeyUp) events.RemoveAt(events.Count - 1);
        if (events.Count > 0 && events[^1].Kind == MacroRecording.Kind.Click) events.RemoveAt(events.Count - 1);
        return MacroRecording.Steps(events);
    }

    private static void Add(MacroRecording.Event e)
    {
        lock (Gate)
        {
            if (_events is null || _events.Count >= MaxEvents) return;
            _events.Add(e);
        }
    }

    private static void Run(ManualResetEventSlim ready, Action<string> fail)
    {
        _threadId = GetCurrentThreadId();
        SetThreadDpiAwarenessContext(-4); // click positions in real pixels, as click: steps move the pointer
        _keyProc = KeyHook;
        _mouseProc = MouseHook;
        var module = GetModuleHandleW(null);
        var key = SetWindowsHookExW(WhKeyboardLl, _keyProc, module, 0);
        var mouse = SetWindowsHookExW(WhMouseLl, _mouseProc, module, 0);
        if (key == 0 || mouse == 0)
        {
            if (key != 0) UnhookWindowsHookEx(key);
            if (mouse != 0) UnhookWindowsHookEx(mouse);
            fail("Windows did not allow recording the keyboard and mouse");
            ready.Set();
            return;
        }
        // makes the thread's message queue, so Stop's WM_QUIT reaches it
        PeekMessageW(out _, 0, 0, 0, 0);
        ready.Set();
        using var timer = new System.Threading.Timer(_ => PostThreadMessageW(_threadId, WmQuit, 0, 0), null, MaxLength, Timeout.InfiniteTimeSpan);
        try
        {
            while (GetMessageW(out var msg, 0, 0, 0) > 0) { TranslateMessage(ref msg); DispatchMessageW(ref msg); }
        }
        finally
        {
            UnhookWindowsHookEx(key);
            UnhookWindowsHookEx(mouse);
        }
    }

    private static nint KeyHook(int code, nint wParam, nint lParam)
    {
        if (code >= 0)
        {
            var info = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
            // keys RevBox itself sends (a macro running meanwhile) are not recorded
            if ((info.flags & LlkhfInjected) == 0)
            {
                var msg = (int)wParam;
                if (msg is WmKeyDown or WmSysKeyDown) Add(new(_clock.ElapsedMilliseconds, MacroRecording.Kind.KeyDown, (int)info.vkCode));
                else if (msg is WmKeyUp or WmSysKeyUp) Add(new(_clock.ElapsedMilliseconds, MacroRecording.Kind.KeyUp, (int)info.vkCode));
            }
        }
        return CallNextHookEx(0, code, wParam, lParam);
    }

    private static nint MouseHook(int code, nint wParam, nint lParam)
    {
        if (code >= 0)
        {
            var info = Marshal.PtrToStructure<MsLlHookStruct>(lParam);
            if ((info.flags & LlmhfInjected) == 0)
            {
                var msg = (int)wParam;
                if (msg == WmLButtonDown) Add(new(_clock.ElapsedMilliseconds, MacroRecording.Kind.Click, X: info.x, Y: info.y));
                else if (msg == WmRButtonDown) Add(new(_clock.ElapsedMilliseconds, MacroRecording.Kind.RightClick, X: info.x, Y: info.y));
            }
        }
        return CallNextHookEx(0, code, wParam, lParam);
    }

    private delegate nint HookProc(int code, nint wParam, nint lParam);

    private const int WhKeyboardLl = 13, WhMouseLl = 14;
    private const int WmKeyDown = 0x100, WmKeyUp = 0x101, WmSysKeyDown = 0x104, WmSysKeyUp = 0x105;
    private const int WmLButtonDown = 0x201, WmRButtonDown = 0x204;
    private const uint WmQuit = 0x12, LlkhfInjected = 0x10, LlmhfInjected = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct KbdLlHookStruct { public uint vkCode, scanCode, flags, time; public nint dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct MsLlHookStruct { public int x, y; public uint mouseData, flags, time; public nint dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    private struct Msg { public nint hwnd; public uint message; public nint wParam, lParam; public uint time; public int x, y; }

    [DllImport("user32.dll", SetLastError = true)] private static extern nint SetWindowsHookExW(int idHook, HookProc fn, nint mod, uint threadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")] private static extern nint CallNextHookEx(nint hook, int code, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern int GetMessageW(out Msg msg, nint hwnd, uint min, uint max);
    [DllImport("user32.dll")] private static extern bool PeekMessageW(out Msg msg, nint hwnd, uint min, uint max, uint remove);
    [DllImport("user32.dll")] private static extern bool TranslateMessage(ref Msg msg);
    [DllImport("user32.dll")] private static extern nint DispatchMessageW(ref Msg msg);
    [DllImport("user32.dll")] private static extern bool PostThreadMessageW(uint threadId, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll")] private static extern nint SetThreadDpiAwarenessContext(nint context);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern nint GetModuleHandleW(string? name);
}
#endif

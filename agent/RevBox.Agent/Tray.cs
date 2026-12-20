using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Windows.Forms;

namespace RevBox.Agent;

/// <summary>System tray icon: status, settings, logs, start with Windows, quit.</summary>
public sealed class Tray : IHostedService
{
    private readonly string SettingsUrl;

    private readonly IHostApplicationLifetime _life;
    private readonly AdbReverse _adb;
    private readonly ConfigStore _config;
    private readonly UpdateService _updates;
    private readonly ILogger<Tray> _log;
    private readonly UsbTrust? _trust;
    private readonly FileTransfer? _files;
    private static readonly ResourceManager Strings = new("RevBox.Agent.TrayStrings", typeof(Tray).Assembly);
    private Thread? _thread;
    private ApplicationContext? _ctx;
    private Control? _invoker;
    private NotifyIcon? _icon;

    public Tray(IHostApplicationLifetime life, AdbReverse adb, AgentEndpoint endpoint, ConfigStore config, UpdateService updates, ILogger<Tray> log, UsbTrust? trust = null, FileTransfer? files = null)
    {
        _files = files;
        _log = log;
        _updates = updates;
        SettingsUrl = endpoint.SettingsUrl;
        _life = life;
        _adb = adb;
        _config = config;
        _trust = trust;
    }

    public Task StartAsync(CancellationToken ct)
    {
        _thread = new Thread(Run) { IsBackground = true, Name = "tray" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken ct)
    {
        try { _invoker?.BeginInvoke(() => { if (_icon != null) _icon.Visible = false; _ctx?.ExitThread(); }); } catch { }
        return Task.CompletedTask;
    }

    private CultureInfo UiCulture() => Culture(_config);

    private static CultureInfo Culture(ConfigStore config) => config.Get().Display.Language switch
    {
        "auto" => CultureInfo.CurrentUICulture,
        "zh" => CultureInfo.GetCultureInfo("zh-Hans"),
        var language => CultureInfo.GetCultureInfo(language),
    };

    /// <summary>Says why the agent stops before it starts (#710): its port is taken, by <paramref name="program"/> when known, or reserved.</summary>
    public static void ShowPortProblem(ConfigStore config, int port, string? program, bool reserved)
    {
        var culture = Culture(config);
        var text = program is not null ? string.Format(culture, Text("portTaken", culture), port, program)
            : string.Format(culture, Text(reserved ? "portReserved" : "portTakenUnknown", culture), port);
        var options = culture.TextInfo.IsRightToLeft ? MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading : 0;
        Application.EnableVisualStyles();
        MessageBox.Show(text, "RevBox", MessageBoxButtons.OK, MessageBoxIcon.Error, MessageBoxDefaultButton.Button1, options);
    }

    /// <summary>
    /// The tray's "Check for updates": looks for a newer GitHub release and installs it (the phone app over USB or the
    /// paired link, then the agent, which restarts), or says that RevBox is up to date.
    /// </summary>
    private async Task UpdateNowAsync()
    {
        var culture = UiCulture();
        try
        {
            await _updates.CheckAsync();
            var u = _updates.Status();
            if (u.Error is { } checkError) { Balloon(Text("updateFailed", culture) + " " + checkError, ToolTipIcon.Warning); return; }
            if (!u.AgentUpdate && !u.AppUpdate) { Balloon(string.Format(culture, Text("upToDate", culture), AppPaths.Version), ToolTipIcon.Info); return; }
            Balloon(string.Format(culture, Text("updateTo", culture), u.Latest) + "…", ToolTipIcon.Info);
            await _updates.ApplyAsync();
            if (_updates.Status().Error is { } applyError) Balloon(Text("updateFailed", culture) + " " + applyError, ToolTipIcon.Warning);
        }
        catch (Exception ex) { Balloon(Text("updateFailed", culture) + " " + ex.Message, ToolTipIcon.Warning); }
    }

    private volatile bool _firewallOffer;

    private async Task AllowFirewallAsync()
    {
        var culture = UiCulture();
        var result = await WindowsFirewall.AllowAsync(_config.Get().Lan.Port, _log);
        if (result == "ok") Balloon(Text("fwDone", culture), ToolTipIcon.Info);
        else if (result == "cancelled") Balloon(Text("fwCancelled", culture), ToolTipIcon.Warning);
    }

    /// <summary>The tray's "Send a file to the phone…": an Open dialog (several files at once), then the Files widget's offer.</summary>
    private void OpenDeskPanel()
    {
        var cfg = _config.Get().DeskPanel;
        var mouse = Cursor.Position;
        var area = Screen.FromPoint(mouse).WorkingArea;
        var (x, y) = DeskPanel.Place(mouse.X, mouse.Y, cfg.Width, cfg.Height, area.Left, area.Top, area.Right, area.Bottom);
        DeskPanel.Toggle(SettingsUrl, cfg, x, y);
    }

    /// <summary>A hidden window that owns the panel's global hotkey (RegisterHotKey) and hears WM_HOTKEY.</summary>
    private sealed class HotkeyWindow : NativeWindow
    {
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        private const int Id = 0x5242, WmHotkey = 0x0312;
        private readonly Action _pressed;
        private string _current = "";
        public HotkeyWindow(Action pressed) { _pressed = pressed; CreateHandle(new CreateParams()); }
        public void Set(string? hotkey)
        {
            hotkey ??= "";
            if (hotkey == _current) return;
            UnregisterHotKey(Handle, Id);
            _current = hotkey;
            // 0x4000 MOD_NOREPEAT: holding the keys down opens it once
            if (DeskPanel.ParseHotkey(hotkey) is { } k) RegisterHotKey(Handle, Id, k.Mods | 0x4000, k.Key);
        }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey && (int)m.WParam == Id) { try { _pressed(); } catch { } }
            base.WndProc(ref m);
        }
    }

    private void PickAndSend()
    {
        if (_files is null) return;
        var culture = UiCulture();
        using var dialog = new OpenFileDialog { Multiselect = true, Title = Text("sendFile", culture).TrimEnd('…', '.'), CheckFileExists = true };
        if (dialog.ShowDialog() != DialogResult.OK || dialog.FileNames.Length == 0) return;
        var (offered, error) = _files.Offer(dialog.FileNames);
        if (error is not null) Balloon(error, ToolTipIcon.Warning);
        else if (offered > 0) Balloon(string.Format(culture, Text("fileOffered", culture), offered), ToolTipIcon.Info);
    }

    private void Balloon(string text, ToolTipIcon icon)
    {
        try { _invoker?.BeginInvoke(() => _icon?.ShowBalloonTip(6000, "RevBox", text.Length > 250 ? text[..250] : text, icon)); } catch { }
    }

    private static string Text(string key, CultureInfo culture) =>
        Strings.GetString(key, culture) ?? throw new MissingManifestResourceException(key);

    // USB or Wi-Fi, like the settings badge (#1161)
    private string? Via() => ApprovalStore.LinkVia(_adb.Connected);

    private string Tooltip(CultureInfo culture) =>
        Text(Via() is null ? "tooltipWaiting" : "tooltipConnected", culture);

    private string Status(CultureInfo culture) => Via() switch
    {
        null => Text("disconnected", culture),
        "USB" => string.Format(culture, Text("connected", culture), _adb.Devices),
        var via => string.Format(culture, Text("connected", culture), via),
    };

    private void Run()
    {
        Application.EnableVisualStyles();
        // Invisible control used to marshal calls onto this UI thread (its handle is created here).
        var host = new Control();
        _ = host.Handle;
        _invoker = host;
        _ctx = new ApplicationContext();

        using var iconStream = AppPaths.Resource("revbox.ico");
        var status = new ToolStripMenuItem { Enabled = false };
        var autostart = new ToolStripMenuItem();
        var update = new ToolStripMenuItem();
        update.Click += (_, _) => _ = UpdateNowAsync();
        autostart.Click += (_, _) => { ToggleAutostart(UiCulture()); autostart.Checked = File.Exists(AppPaths.StartupShortcut); };

        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem($"RevBox {AppPaths.Version}") { Enabled = false });
        menu.Items.Add(status);
        menu.Items.Add(new ToolStripSeparator());
        var settings = new ToolStripMenuItem("", null, (_, _) => OpenUrl(SettingsUrl)) { Font = new Font(menu.Font, FontStyle.Bold) };
        menu.Items.Add(settings);
        // cancelled while Windows is ending the session (no adb is started then, for at most a minute): nothing to show
        var openPanel = menu.Items.Add("", null, async (_, _) => { try { await _adb.OpenPanelAsync(); } catch (OperationCanceledException) { } });
        menu.Items.Add(update);
        // the Files widget: files of this computer for the phone, as Explorer's Send to › RevBox does
        var sendFile = menu.Items.Add("", null, (_, _) => PickAndSend());
        // the panel on this computer: a small window next to the mouse (also its hotkey, General › Panel on this computer)
        var deskPanel = menu.Items.Add("", null, (_, _) => OpenDeskPanel());
        menu.Items.Add(new ToolStripSeparator());
        var editConfig = menu.Items.Add("", null, (_, _) => OpenInEditor(AppPaths.ConfigPath));
        var openLog = menu.Items.Add("", null, (_, _) => OpenInEditor(AppPaths.LogPath));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(autostart);
        menu.Items.Add(new ToolStripSeparator());
        var quit = menu.Items.Add("", null, (_, _) => _life.StopApplication());
        menu.Opening += (_, _) =>
        {
            var culture = UiCulture();
            menu.RightToLeft = culture.TextInfo.IsRightToLeft ? RightToLeft.Yes : RightToLeft.No;
            settings.Text = Text("settings", culture);
            openPanel.Text = Text("openPanel", culture);
            sendFile.Text = Text("sendFile", culture);
            sendFile.Visible = _files is not null;
            deskPanel.Text = Text("deskPanel", culture);
            editConfig.Text = Text("editConfig", culture);
            openLog.Text = Text("openLog", culture);
            autostart.Text = Text("autostart", culture);
            var u = _updates.Status();
            update.Text = u.State is not "idle" ? Text("updating", culture)
                : u.AgentUpdate || u.AppUpdate ? string.Format(culture, Text("updateTo", culture), u.Latest)
                : Text("checkUpdates", culture);
            update.Enabled = u.State is "idle";
            quit.Text = Text("quit", culture);
            status.Text = Status(culture);
            _icon!.Text = Tooltip(culture);
            autostart.Checked = File.Exists(AppPaths.StartupShortcut);
        };

        _icon = new NotifyIcon
        {
            Icon = iconStream is null ? SystemIcons.Application : new Icon(iconStream, 32, 32),
            Text = Tooltip(UiCulture()),
            ContextMenuStrip = menu,
            Visible = true,
        };
        _icon.DoubleClick += (_, _) => OpenUrl(SettingsUrl);
        _adb.StateChanged += () =>
        {
            try { host.BeginInvoke(() => _icon.Text = Tooltip(UiCulture())); } catch { }
        };
        if (_files is not null)
            _files.Received += name => Balloon(string.Format(UiCulture(), Text("fileReceived", UiCulture()), name), ToolTipIcon.Info);
        // a USB phone that waits for Trust (UsbTrust): said once each time it is plugged in; a click opens the settings
        _icon.BalloonTipClicked += (_, _) => OpenUrl(SettingsUrl);
        void Waiting(string serial)
        {
            try
            {
                host.BeginInvoke(() =>
                {
                    var culture = UiCulture();
                    _icon.ShowBalloonTip(10_000, "RevBox", string.Format(culture, Text("usbWaiting", culture), serial), ToolTipIcon.Warning);
                });
            }
            catch { }
        }
        if (_trust is not null)
        {
            _trust.Waiting += Waiting;
            // one that started waiting before this thread was up
            if (_trust.Pending.FirstOrDefault() is { } early) Waiting(early);
        }
        // a Wi-Fi phone coming or going raises no adb event: look again every few seconds (#1161)
        using var linkTimer = new System.Windows.Forms.Timer { Interval = 3000 };
        var hotkeys = new HotkeyWindow(OpenDeskPanel);
        hotkeys.Set(_config.Get().DeskPanel.Hotkey);
        linkTimer.Tick += (_, _) =>
        {
            var text = Tooltip(UiCulture());
            if (_icon.Text != text) _icon.Text = text;
            hotkeys.Set(_config.Get().DeskPanel.Hotkey);
        };
        linkTimer.Start();

        // Wi-Fi on, but Windows Firewall has no rule for its port on every network type: offer to add it (one UAC prompt)
        _icon.BalloonTipClicked += (_, _) => { if (_firewallOffer) { _firewallOffer = false; _ = AllowFirewallAsync(); } };
        _ = Task.Run(async () =>
        {
            await Task.Delay(TimeSpan.FromSeconds(15));
            var lan = _config.Get().Lan;
            if (!lan.Enabled || WindowsFirewall.Allowed(lan.Port) != false) return;
            _firewallOffer = true;
            Balloon(Text("fwBlocked", UiCulture()), ToolTipIcon.Warning);
        });

        Application.Run(_ctx);
        _icon.Visible = false;
        _icon.Dispose();
    }

    private static void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
    }

    /// <summary>
    /// Opens a file in Notepad. On a computer without Notepad (it is an optional Windows feature) the file is opened with
    /// the program Windows has for its type instead, which shows the "Open with" list when there is none.
    /// </summary>
    private static void OpenInEditor(string path)
    {
        try { Process.Start(new ProcessStartInfo("notepad.exe", $"\"{path}\"") { UseShellExecute = true }); return; } catch { }
        try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); } catch { }
    }

    /// <summary>Adds/removes a Startup-folder shortcut (only when the user clicks the menu item).</summary>
    private static void ToggleAutostart(CultureInfo culture)
    {
        try
        {
            if (File.Exists(AppPaths.StartupShortcut)) { File.Delete(AppPaths.StartupShortcut); return; }
            var shellType = Type.GetTypeFromProgID("WScript.Shell")!;
            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic lnk = shell.CreateShortcut(AppPaths.StartupShortcut);
            lnk.TargetPath = Environment.ProcessPath;
            lnk.WorkingDirectory = Path.GetDirectoryName(Environment.ProcessPath);
            lnk.Description = "RevBox agent";
            lnk.Save();
        }
        catch (Exception ex)
        {
            var options = culture.TextInfo.IsRightToLeft ? MessageBoxOptions.RightAlign | MessageBoxOptions.RtlReading : 0;
            MessageBox.Show(string.Format(culture, Text("autostartError", culture), ex.Message), "RevBox",
                MessageBoxButtons.OK, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button1, options);
        }
    }
}

/// <summary>Windows has the tray icon above; the macOS menu bar icon lives in Unix/Tray.cs and Unix/MacMenuBar.cs.</summary>
public static class MenuBarHost
{
    public static bool TryRun(WebApplication app, string[] args, AgentEndpoint endpoint, string configDir) => false;
}

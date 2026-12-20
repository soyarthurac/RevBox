using System.Net;
using System.Net.Sockets;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RevBox.Agent;
using Xunit;

/// <summary>if:incall, if:micapp:, if:meeting and if:presence: in a macro, the Teams status and OpenRGB shortcuts.</summary>
[Collection("Macro recorders")]
public sealed class MacroCallConditionTests : IDisposable
{
    private readonly List<string> _events = [];
    private List<string> _mic = [];
    private bool _meeting;
    private string? _presence;

    public MacroCallConditionTests()
    {
        Shortcuts.TestKeys = k => _events.Add(k);
        MacroFlow.MicAppsNow = () => _mic;
        MacroFlow.InMeeting = () => _meeting;
        MacroFlow.Presence = () => _presence;
    }

    public void Dispose()
    {
        Shortcuts.TestKeys = null; Shortcuts.TeamsStatus = null;
        MacroFlow.MicAppsNow = null; MacroFlow.InMeeting = null; MacroFlow.Presence = null;
        OpenRgb.Port = OpenRgb.DefaultPort;
    }

    private static string? Run(Shortcut sc) => Shortcuts.Execute(sc, NullLogger.Instance, new AgentConfig(), audio: new AudioControl(() => null));
    private static string? Macro(params string[] steps) => Run(new Shortcut { Id = "m", Label = "m", Cmd = "builtin:macro", Steps = [.. steps] });

    [Fact]
    public void InACallTheMicKeyIsPressedOtherwiseNot()
    {
        Assert.Null(Macro("if:incall", "keys:ctrl+shift+m", "endif"));
        Assert.Empty(_events);
        _mic = ["ms-teams.exe"];
        Assert.Null(Macro("if:incall", "keys:ctrl+shift+m", "endif"));
        Assert.Equal(["ctrl+shift+m"], _events);
    }

    [Fact]
    public void MicAppMatchesPartOfTheAppNameWhateverTheCase()
    {
        _mic = ["Zoom.exe"];
        Assert.Null(Macro("if:micapp:zoom", "keys:a", "else", "keys:b", "endif", "if:!micapp:teams", "keys:c", "endif"));
        Assert.Equal(["a", "c"], _events);
    }

    [Fact]
    public void MeetingAndPresenceFollowTheCalendarAndTeams()
    {
        _meeting = true; _presence = "Busy";
        Assert.Null(Macro("if:meeting", "keys:a", "endif", "if:presence:busy", "keys:b", "endif", "if:presence:Available", "keys:c", "endif"));
        Assert.Equal(["a", "b"], _events);
    }

    [Theory]
    [InlineData("if:incall:x")]
    [InlineData("if:meeting:now")]
    [InlineData("if:presence:")]
    [InlineData("if:micapp:")]
    public void BadConditionsAreRefusedBeforeAnythingRuns(string condition)
    {
        Assert.NotNull(Macro("keys:a", condition, "keys:b", "endif"));
        Assert.Empty(_events);
    }

    [Fact]
    public void TheTeamsStatusShortcutPassesItsValue()
    {
        string? asked = null;
        Shortcuts.TeamsStatus = s => { asked = s; return null; };
        Assert.Null(Run(new Shortcut { Id = "t", Label = "t", Cmd = "builtin:teams-status", Args = " DoNotDisturb " }));
        Assert.Equal("DoNotDisturb", asked);
        Shortcuts.TeamsStatus = _ => "not signed in";
        Assert.NotNull(Run(new Shortcut { Id = "t", Label = "t", Cmd = "builtin:teams-status", Args = "Busy" }));
    }

    [Fact]
    public void OpenRgbLoadsTheProfileByNameWhateverTheCase()
    {
        using var server = new FakeOpenRgb(["Gaming", "Work Calm"]);
        OpenRgb.Port = server.Port;
        Assert.Equal(["Gaming", "Work Calm"], OpenRgb.ListProfiles());
        Assert.Null(Run(new Shortcut { Id = "r", Label = "r", Cmd = "builtin:openrgb", Args = "work calm" }));
        Assert.True(server.Loaded.Wait(TimeSpan.FromSeconds(5)));
        Assert.Equal("Work Calm", server.LoadedName);
    }

    [Fact]
    public void AnUnknownProfileSaysWhichOnesThereAre()
    {
        using var server = new FakeOpenRgb(["Gaming"]);
        OpenRgb.Port = server.Port;
        var error = OpenRgb.LoadProfile("Party");
        Assert.Contains("Gaming", error);
    }

    [Fact]
    public void WithoutOpenRgbRunningItSaysHowToStartItsServer()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        OpenRgb.Port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        Assert.Contains("SDK", OpenRgb.LoadProfile("Gaming"));
        Assert.Null(OpenRgb.ListProfiles());
    }

    /// <summary>Answers like OpenRGB's SDK server: protocol version, profile list, and records a profile load.</summary>
    private sealed class FakeOpenRgb : IDisposable
    {
        private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
        private readonly string[] _profiles;
        public readonly ManualResetEventSlim Loaded = new();
        public string? LoadedName;
        public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

        public FakeOpenRgb(string[] profiles)
        {
            _profiles = profiles;
            _listener.Start();
            _ = Task.Run(Serve);
        }

        private async Task Serve()
        {
            try
            {
                while (true)
                {
                    using var client = await _listener.AcceptTcpClientAsync();
                    var s = client.GetStream();
                    try
                    {
                        while (true)
                        {
                            var head = new byte[16];
                            await s.ReadExactlyAsync(head);
                            var id = BitConverter.ToUInt32(head, 8);
                            var body = new byte[BitConverter.ToUInt32(head, 12)];
                            await s.ReadExactlyAsync(body);
                            if (id == 40) Answer(s, 40, BitConverter.GetBytes(4u));
                            else if (id == 150)
                            {
                                var list = new List<byte>();
                                list.AddRange(BitConverter.GetBytes((ushort)_profiles.Length));
                                foreach (var p in _profiles)
                                {
                                    var b = Encoding.UTF8.GetBytes(p + "\0");
                                    list.AddRange(BitConverter.GetBytes((ushort)b.Length));
                                    list.AddRange(b);
                                }
                                Answer(s, 150, [.. BitConverter.GetBytes((uint)list.Count + 4), .. list]);
                            }
                            else if (id == 152) { LoadedName = Encoding.UTF8.GetString(body).TrimEnd('\0'); Loaded.Set(); }
                        }
                    }
                    catch (EndOfStreamException) { }
                    catch (IOException) { }
                }
            }
            catch (ObjectDisposedException) { }
            catch (SocketException) { }
        }

        private static void Answer(NetworkStream s, uint id, byte[] body)
        {
            var head = new byte[16];
            "ORGB"u8.CopyTo(head);
            BitConverter.GetBytes(id).CopyTo(head, 8);
            BitConverter.GetBytes((uint)body.Length).CopyTo(head, 12);
            s.Write(head);
            s.Write(body);
        }

        public void Dispose() => _listener.Stop();
    }
}

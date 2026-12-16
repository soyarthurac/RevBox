using Xunit;

namespace RevBox.Agent.Tests;

public sealed class OpenWindowsTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "revbox-windows-" + Guid.NewGuid().ToString("N"));

    public OpenWindowsTests() => Directory.CreateDirectory(_dir);
    public void Dispose() { try { Directory.Delete(_dir, true); } catch { } }

    private AgentConfig Config(string widgetType, string options = "{}", bool pageEnabled = true)
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, $$"""{"pages":[{"id":"p","title":"P","enabled":{{(pageEnabled ? "true" : "false")}},"widgets":[{"id":"w","type":"{{widgetType}}","x":0,"y":0,"w":6,"h":4,"options":{{options}}}]},{"id":"q","title":"Q","widgets":[{"id":"c","type":"clock","x":0,"y":0,"w":6,"h":4}]}]}""");
        return new ConfigStore(path).Get();
    }

    [Fact]
    public void ListedOnlyWhileAWidgetIsOnAnEnabledPage()
    {
        Assert.True(OpenWindows.Wanted(Config("windows")));
        Assert.False(OpenWindows.Wanted(Config("windows", pageEnabled: false)));
        Assert.False(OpenWindows.Wanted(Config("clock")));
        var off = OpenWindows.View(Config("clock"));
        Assert.False(off.Enabled);
        Assert.Empty(off.Windows);
    }

    [Fact]
    public void ActingNeedsTheAskingWidgetsOwnOption()
    {
        Assert.False(OpenWindows.ControlAllowed(Config("windows"), "p", "w"));
        Assert.True(OpenWindows.ControlAllowed(Config("windows", """{"control":true}"""), "p", "w"));
        Assert.False(OpenWindows.ControlAllowed(Config("windows", """{"control":true}"""), "q", "w"));
        Assert.False(OpenWindows.ControlAllowed(Config("windows", """{"control":true}"""), "p", "other"));
        Assert.False(OpenWindows.ControlAllowed(Config("windows", """{"control":true}""", pageEnabled: false), "p", "w"));
        Assert.False(OpenWindows.ControlAllowed(Config("clock", """{"control":true}"""), "p", "w"));
        Assert.NotNull(OpenWindows.Act(Config("windows"), 1, "close", "p", "w"));
    }

    [Fact]
    public void UnknownActionsAndWindowsAreRefused()
    {
        var c = Config("windows", """{"control":true}""");
        Assert.NotNull(OpenWindows.Act(c, 1, "kill", "p", "w"));
        Assert.NotNull(OpenWindows.Act(c, 1, null, "p", "w"));
        Assert.NotNull(OpenWindows.Act(c, 0x7fff_fff1, "close", "p", "w")); // not a listed window (or not Windows at all)
    }
}

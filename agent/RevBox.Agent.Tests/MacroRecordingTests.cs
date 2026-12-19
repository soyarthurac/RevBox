using Microsoft.Extensions.Logging.Abstractions;
using RevBox.Agent;
using Xunit;
using static RevBox.Agent.MacroRecording;

/// <summary>What a recording on the computer becomes as macro steps, and click: steps played back.</summary>
[Collection("Macro recorders")]
public sealed class MacroRecordingTests : IDisposable
{
    private readonly List<string> _mouse = [];

    public MacroRecordingTests() => KeySender.TestMouseSink = c => _mouse.Add(c.Action is "moveto" ? $"moveto {c.Dx},{c.Dy}" : c.Action);
    public void Dispose() => KeySender.TestMouseSink = null;

    private static Event Down(long ms, int vk) => new(ms, Kind.KeyDown, vk);
    private static Event Up(long ms, int vk) => new(ms, Kind.KeyUp, vk);

    [Fact]
    public void TypedLettersBecomeOneTextStepWithShiftForCapitals()
    {
        var steps = Steps([Down(0, 0xA0), Down(10, 'H'), Up(20, 'H'), Up(30, 0xA0), Down(40, 'O'), Down(50, 'L'), Down(60, 'A'), Down(70, 0x20), Down(80, '1')]);
        Assert.Equal(["text:Hola 1"], steps);
    }

    [Fact]
    public void CombosAndOtherKeysBecomeKeysSteps()
    {
        var steps = Steps([Down(0, 0xA2), Down(10, 'C'), Up(20, 'C'), Up(30, 0xA2), Down(40, 0x0D), Down(50, 0xA4), Down(60, 0x09), Up(70, 0xA4)]);
        Assert.Equal(["keys:ctrl+c", "keys:enter", "keys:alt+tab"], steps);
    }

    [Fact]
    public void PausesBecomeWaitStepsAndClicksKeepTheirPlace()
    {
        var steps = Steps([Down(0, 'A'), new(1000, Kind.Click, X: 120, Y: 340), new(1100, Kind.RightClick, X: -5, Y: 10), Down(13_000, 'B')]);
        Assert.Equal(["text:a", "wait:1000", "click:120,340", "rightclick:-5,10", "wait:10000", "text:b"], steps);
    }

    [Fact]
    public void SpacesAtTheEndsArePressedAsTheSpaceKey()
    {
        Assert.Equal(["keys:space", "text:hi", "keys:space", "keys:enter"], Steps([Down(0, 0x20), Down(1, 'H'), Down(2, 'I'), Down(3, 0x20), Down(4, 0x0D)]));
    }

    [Fact]
    public void KeysRevBoxCannotPressAreLeftOut() => Assert.Empty(Steps([Down(0, 0xFF), Down(10, 0x5D)]));

    [Fact]
    public void ARecordedMacroClicksWhereItWasRecorded()
    {
        var sc = new Shortcut { Id = "m", Label = "m", Cmd = "builtin:macro", Steps = ["click:120,340", "rightclick", "click"] };
        Assert.Null(Shortcuts.Execute(sc, NullLogger.Instance, new AgentConfig()));
        Assert.Equal(["moveto 120,340", "click", "rightClick", "click"], _mouse);
    }

    [Fact]
    public void AClickWithAnUnreadablePlaceIsRefused()
    {
        var sc = new Shortcut { Id = "m", Label = "m", Cmd = "builtin:macro", Steps = ["click:here"] };
        Assert.NotNull(Shortcuts.Execute(sc, NullLogger.Instance, new AgentConfig()));
        Assert.Empty(_mouse);
    }
}

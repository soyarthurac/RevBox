using Microsoft.Extensions.Logging.Abstractions;
using RevBox.Agent;
using Xunit;

namespace RevBox.Agent.Tests;

/// <summary>The 1.0.2 helpers: voice commands, monitor control, the scanner's PDF, active breaks, the phone-away lock,
/// "For you", the project timer, continue on the phone, the live screen part, the AI helpers and the desk panel.</summary>
[Collection("AiAssist")]
public sealed class Release102Tests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rbx102-" + Guid.NewGuid().ToString("N"));

    public Release102Tests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        AiAssist.Fake = null;
        try { Directory.Delete(_dir, true); } catch { }
    }

    private ConfigStore Store()
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, "{}");
        return new ConfigStore(path);
    }

    private static Shortcut Key(string id, string label) => new() { Id = id, Label = label, Cmd = "notepad" };

    [Theory]
    [InlineData("RevBox, modo reunión", "meeting")]
    [InlineData("revbox modo reunion por favor", "meeting")]
    [InlineData("Abre Excel", "excel")]
    [InlineData("hey revbox, lock the computer", "lock")]
    public void AVoiceCommandFindsTheKeyByItsName(string heard, string id)
    {
        var keys = new[] { Key("meeting", "Modo reunión"), Key("excel", "Excel"), Key("lock", "Lock the computer") };
        Assert.Equal(id, VoiceCommands.Match(heard, keys)?.Id);
    }

    [Fact]
    public void AVoiceCommandWithNoMatchingNameRunsNothing()
    {
        var keys = new[] { Key("meeting", "Modo reunión"), Key("excel", "Excel") };
        Assert.Null(VoiceCommands.Match("RevBox", keys));
        Assert.Null(VoiceCommands.Match("play some music", keys));
    }

    [Theory]
    [InlineData("brightness 70", 0x10, 70u, 0)]
    [InlineData("contraste 40 2", 0x12, 40u, 2)]
    [InlineData("input hdmi2", 0x60, 0x12u, 0)]
    [InlineData("input 0x0f", 0x60, 0x0Fu, 0)]
    public void MonitorArgsBecomeAVcpCode(string args, int code, uint value, int display)
    {
        var p = MonitorControl.Parse(args);
        Assert.Null(p.Error);
        Assert.Equal((byte)code, p.Code);
        Assert.Equal(value, p.Value);
        Assert.Equal(display, p.Display);
    }

    [Theory]
    [InlineData("")]
    [InlineData("brightness 140")]
    [InlineData("loudness 20")]
    [InlineData("input vga9")]
    [InlineData("brightness 50 40")]
    public void BadMonitorArgsSayWhy(string args) => Assert.NotNull(MonitorControl.Parse(args).Error);

    private static byte[] TinyJpeg(int w, int h) =>
    [
        0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x04, 0x00, 0x00,
        0xFF, 0xC0, 0x00, 0x11, 0x08, (byte)(h >> 8), (byte)h, (byte)(w >> 8), (byte)w, 0x03, 1, 0x22, 0, 2, 0x11, 1, 3, 0x11, 1,
        0xFF, 0xD9,
    ];

    [Fact]
    public void TheScannerReadsAJpegsSizeAndMakesOnePdfPagePerPhoto()
    {
        Assert.Equal((640, 480), ScanToPdf.JpegSize(TinyJpeg(640, 480)));
        Assert.Null(ScanToPdf.JpegSize([1, 2, 3]));
        var pdf = ScanToPdf.Build([TinyJpeg(640, 480), TinyJpeg(480, 640)]);
        Assert.NotNull(pdf);
        var text = System.Text.Encoding.Latin1.GetString(pdf!);
        Assert.StartsWith("%PDF-", text);
        Assert.Contains("/Count 2", text);
        Assert.EndsWith("%%EOF\n", text);
        Assert.Null(ScanToPdf.Build([[1, 2, 3]]));
    }

    [Fact]
    public void TheScannerSavesThePdfInTheFolder()
    {
        var (path, error) = ScanToPdf.Save(_dir, [TinyJpeg(100, 100)], new DateTime(2026, 12, 20, 9, 30, 0));
        Assert.Null(error);
        Assert.True(File.Exists(path));
        Assert.EndsWith(".pdf", path);
    }

    [Fact]
    public void ABreakReminderComesAfterItsMinutesAndWaitsDuringAMeeting()
    {
        var busy = false;
        var idle = 0.0;
        var b = new BreakReminders(Store(), new PushStore(NullLogger<PushStore>.Instance, Path.Combine(_dir, "events.json")))
        { Busy = () => busy, IdleSeconds = () => idle };
        var cfg = new BreaksConfig { Enabled = true, WaterMin = 2, StretchMin = 0, EyesMin = 0 };
        Assert.Empty(b.Step(cfg, 60));
        busy = true;
        Assert.Empty(b.Step(cfg, 60));
        busy = false;
        Assert.Equal(["water"], b.Step(cfg, 30));
        Assert.Empty(b.Step(cfg, 60));
        // five minutes away is a break: it starts over
        idle = 400;
        Assert.Empty(b.Step(cfg, 60));
        idle = 0;
        Assert.Empty(b.Step(cfg, 60));
        Assert.Empty(new BreakReminders(Store(), new PushStore(NullLogger<PushStore>.Instance, Path.Combine(_dir, "e2.json"))) { Busy = () => false, IdleSeconds = () => 0 }
            .Step(new BreaksConfig { Enabled = false, WaterMin = 1 }, 600));
    }

    [Fact]
    public void ThePhoneAwayLockLocksOnceAfterThePhoneWasThereAndLeft()
    {
        long seen = 0;
        var locks = 0;
        var lk = new PhoneAwayLock(Store(), NullLogger<PhoneAwayLock>.Instance) { LastSeen = () => seen == 0 ? [] : [seen], LockNow = () => locks++ };
        var c = new PhoneAwayConfig { Lock = true, AfterSec = 60 };
        Assert.False(lk.Check(c, 1_000_000));          // never there
        seen = 1_000_000;
        Assert.False(lk.Check(c, 1_030_000));          // here
        Assert.True(lk.Check(c, 1_070_000));           // gone for 70 s
        Assert.False(lk.Check(c, 1_200_000));          // once per absence
        seen = 1_300_000;
        Assert.False(lk.Check(c, 1_300_500));
        Assert.True(lk.Check(c, 1_400_000));
        Assert.Equal(2, locks);
        Assert.False(lk.Check(new PhoneAwayConfig { Lock = false }, 2_000_000));
    }

    [Fact]
    public void ForYouPrefersTheKeysUsedAtThisHourWithThisApp()
    {
        var app = "excel";
        var usage = new KeyUsage(Store()) { FrontApp = () => app };
        var nine = new DateTime(2026, 12, 21, 9, 0, 0);
        for (var i = 0; i < 3; i++) usage.Used("sum", nine);
        app = "chrome";
        for (var i = 0; i < 5; i++) usage.Used("tabs", nine.AddHours(8));
        usage.Used("gone", nine);
        app = "excel";
        var best = usage.Suggest(["sum", "tabs"], 2, nine);
        Assert.Equal(["sum", "tabs"], best);
        Assert.DoesNotContain("gone", usage.Suggest(["sum", "tabs"], 5, nine));
    }

    [Fact]
    public void TheProjectTimerAddsUpAndWritesCsvWithoutFormulas()
    {
        var t = new TimeTracking(Store());
        var start = new DateTimeOffset(DateTime.Today.AddHours(10)).ToUnixTimeMilliseconds();
        t.Toggle("Client A", start);
        t.Toggle("=Evil", start + 30 * 60_000);   // switching stops Client A
        t.Toggle("=Evil", start + 45 * 60_000);   // tapping the same one stops it
        var csv = t.Csv(start + 60 * 60_000);
        Assert.StartsWith("Project,Date,Start,End,Minutes\r\n", csv);
        Assert.Contains("\"Client A\",", csv);
        Assert.Contains(",30\r\n", csv);
        Assert.Contains("\"'=Evil\",", csv);
        Assert.Contains(",15\r\n", csv);
    }

    [Theory]
    [InlineData("https://example.com/a?b=1", "https://example.com/a?b=1")]
    [InlineData("example.com/page", "https://example.com/page")]
    [InlineData("hello world", null)]
    [InlineData("file:///C:/secret.txt", null)]
    [InlineData("", null)]
    public void ContinueOnThePhoneOnlyHandsOverWebLinks(string text, string? link) => Assert.Equal(link, ContinueOnPhone.AsWebLink(text));

    [Fact]
    public void TheLiveScreenPartIsClippedToTheScreen()
    {
        var screen = new DisplayRect(1920, 0, 1920, 1080);
        Assert.Equal(new DisplayRect(1920 + 100, 50, 400, 300), CameraFeeds.ScreenPart("100,50,400,300", screen));
        Assert.Equal(new DisplayRect(1920 + 1800, 1000, 120, 80), CameraFeeds.ScreenPart("1800 1000 500 500", screen));
        Assert.Null(CameraFeeds.ScreenPart("", screen));
        Assert.Null(CameraFeeds.ScreenPart("1,2,3", screen));
        Assert.Null(CameraFeeds.ScreenPart("0,0,8,8", screen));
        Assert.Null(CameraFeeds.ScreenPart("-5,0,100,100", screen));
    }

    [Theory]
    [InlineData("", "Summarize")]
    [InlineData("fix", "Correct")]
    [InlineData("translate:Spanish", "into Spanish")]
    [InlineData("custom:Make it rhyme", "Make it rhyme")]
    public void TheAiKeysArgumentBecomesAnInstruction(string args, string part) => Assert.Contains(part, AiAssist.Instruction(args));

    [Fact]
    public void AnUnknownAiActionIsRefused() => Assert.Null(AiAssist.Instruction("dance"));

    [Fact]
    public void TheAiNeedsTheUsersOwnKey() =>
        Assert.Throws<InvalidOperationException>(() => AiAssist.Ask("", "system", "text"));

    [Fact]
    public void TheMeetingCopilotReadsClaudesNotes()
    {
        AiAssist.Fake = (_, _) => "Here you go:\n{\"summary\": \"We agreed on the launch.\", \"decisions\": [\"Launch on Monday\"], \"tasks\": [\"Ana: send the deck\", \"\"]}";
        var notes = AiAssist.Meeting("key", "We talked about the launch and Ana will send the deck.");
        Assert.Equal("We agreed on the launch.", notes.Summary);
        Assert.Equal(["Launch on Monday"], notes.Decisions);
        Assert.Equal(["Ana: send the deck"], notes.Tasks);
        Assert.Throws<InvalidOperationException>(() => AiAssist.Meeting("key", "too short"));
        AiAssist.Fake = (_, _) => "no json here";
        Assert.Throws<InvalidOperationException>(() => AiAssist.Meeting("key", "A long enough transcript of the meeting."));
    }

    [Theory]
    [InlineData("ctrl+alt+space", 0x3u, 0x20u)]
    [InlineData("Win+Shift+P", 0xCu, (uint)'P')]
    [InlineData("ctrl+f12", 0x2u, 0x7Bu)]
    public void TheDeskPanelHotkeyIsRead(string text, uint mods, uint key) => Assert.Equal((mods, key), DeskPanel.ParseHotkey(text));

    [Theory]
    [InlineData("")]
    [InlineData("space")]
    [InlineData("ctrl+a+b")]
    [InlineData("ctrl+enter")]
    public void ABadDeskPanelHotkeyIsNone(string text) => Assert.Null(DeskPanel.ParseHotkey(text));

    [Fact]
    public void TheDeskPanelOpensNextToTheMouseInsideTheScreen()
    {
        Assert.Equal((720, 516), DeskPanel.Place(1000, 500, 560, 360, 0, 0, 1920, 1040));
        Assert.Equal((1360, 664), DeskPanel.Place(1900, 1040, 560, 360, 0, 0, 1920, 1040));
        Assert.Equal((0, 16), DeskPanel.Place(10, 0, 560, 360, 0, 0, 1920, 1040));
    }
}

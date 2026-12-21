using Microsoft.Extensions.Logging.Abstractions;
using RevBox.Agent;
using Xunit;

namespace RevBox.Agent.Tests;

/// <summary>More of 1.0.2: the AI helpers' edge cases (Claude faked), Create with AI, the sensor history and the daily backups.</summary>
[Collection("AiAssist")]
public sealed class Release102CoverageTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "rbx102c-" + Guid.NewGuid().ToString("N"));

    public Release102CoverageTests() => Directory.CreateDirectory(_dir);

    public void Dispose()
    {
        AiAssist.Fake = null;
        try { Directory.Delete(_dir, true); } catch { }
    }

    [Fact]
    public void WithoutAKeyOrWithTooMuchTextClaudeIsNotAsked()
    {
        AiAssist.Fake = null;
        Assert.Contains("API key", Assert.Throws<InvalidOperationException>(() => AiAssist.Ask(" ", "s", "u")).Message);
        Assert.Contains("too long", Assert.Throws<InvalidOperationException>(() => AiAssist.Ask("sk-ant-x", "s", new string('a', AiAssist.MaxInputChars + 1))).Message);
    }

    [Fact]
    public void TheAiKeyTransformsTheClipboardWithItsInstruction()
    {
        string? asked = null;
        AiAssist.Fake = (system, user) => { asked = system; return "Hola"; };
        Assert.Equal("Hola", AiAssist.Transform("k", "translate: Spanish", "Hello"));
        Assert.Contains("Spanish", asked);
        Assert.Throws<InvalidOperationException>(() => AiAssist.Transform("k", "dance", "Hello"));
        Assert.Throws<InvalidOperationException>(() => AiAssist.Transform("k", "fix", "  "));
    }

    [Theory]
    [InlineData("short")]
    [InlineData(null)]
    public void TheCopilotWantsSomeTextFirst(string? transcript) =>
        Assert.Throws<InvalidOperationException>(() => AiAssist.Meeting("k", transcript));

    [Theory]
    [InlineData("I could not do that.")]
    [InlineData("{not json at all}")]
    public void AnUnreadableCopilotAnswerSaysSo(string reply)
    {
        AiAssist.Fake = (_, _) => reply;
        Assert.Contains("could not be read", Assert.Throws<InvalidOperationException>(() => AiAssist.Meeting("k", "We talked about the launch for a long while today.")).Message);
    }

    [Fact]
    public void ACopilotAnswerWithoutListsGivesEmptyOnes()
    {
        AiAssist.Fake = (_, _) => "{\"summary\": 5, \"decisions\": \"none\"}";
        var notes = AiAssist.Meeting("k", "We talked about the launch for a long while today.");
        Assert.Equal("", notes.Summary);
        Assert.Empty(notes.Decisions);
        Assert.Empty(notes.Tasks);
    }

    [Fact]
    public void CreateWithAiDraftsAPageFromTheCatalog()
    {
        string? system = null;
        AiAssist.Fake = (s, _) => { system = s; return "```json\n{\"page\": {\"title\": \"Premiere\", \"widgets\": []}}\n```"; };
        var json = AiBuilder.Build("k", "A page to edit video", "page", ["save", "undo"]);
        Assert.Contains("\"Premiere\"", json);
        Assert.Contains("shortcuts", system); // the catalog is in the instructions
        Assert.Contains("save, undo", system);
        Assert.NotEmpty(AiBuilder.CatalogSummary());
    }

    [Fact]
    public void CreateWithAiDraftsAKey()
    {
        AiAssist.Fake = (_, _) => "{\"shortcut\": {\"label\": \"Excel\", \"cmd\": \"excel\"}}";
        Assert.Contains("\"Excel\"", AiBuilder.Build("k", "open Excel", "shortcut", []));
    }

    [Theory]
    [InlineData("no object here", "did not answer")]
    [InlineData("{\"something\": 1}", "did not answer")]
    [InlineData("{\"page\": [1, }", "not valid JSON")]
    public void CreateWithAiRefusesWhatIsNotAPage(string reply, string message)
    {
        AiAssist.Fake = (_, _) => reply;
        Assert.Contains(message, Assert.Throws<InvalidOperationException>(() => AiBuilder.Build("k", "a page", "page", [])).Message);
    }

    [Fact]
    public void CreateWithAiNeedsADescription()
    {
        Assert.Throws<InvalidOperationException>(() => AiBuilder.Build("k", "", "page", []));
        Assert.Throws<InvalidOperationException>(() => AiBuilder.Build("k", new string('x', 2001), "page", []));
    }

    private static PcSnapshot Snap(double cpu, double? gpuTemp) => new(cpu, 50, "CPU", 8, 16,
        gpuTemp is null ? null : new GpuInfo("GPU", 40, gpuTemp, null, null, null, null, 30, null), 2048, 1024, [], 100);

    [Fact]
    public void TheSensorHistoryAveragesTheLastMinutes()
    {
        var history = new SensorHistory(new SystemMonitor(NullLogger<SystemMonitor>.Instance));
        Assert.Empty(((dynamic)history.Range("cpu", 60)!).values);
        for (var i = 0; i < 6; i++) history.Add(Snap(10 * i, i % 2 == 0 ? 60 : null));
        history.Add(null);
        var cpu = (double?[])((dynamic)history.Range("cpu", 5)!).values;
        Assert.Equal(7, cpu.Length);
        Assert.Equal(50, cpu[5]);
        Assert.Null(cpu[6]); // nothing was read then
        var gpu = (double?[])((dynamic)history.Range("gpuTemp", 5)!).values;
        Assert.Null(gpu[1]);
        Assert.Equal(60, gpu[0]);
        Assert.Null(history.Range("nope", 5));
        Assert.Null(history.Range(null, 5));
        Assert.Equal(50, SensorHistory.Value(Snap(1, 60), "mem"));
        Assert.Equal(2, SensorHistory.Value(Snap(1, 60), "netDown"));
        Assert.Equal(1, SensorHistory.Value(Snap(1, 60), "netUp"));
        Assert.Equal(30, SensorHistory.Value(Snap(1, 60), "gpuFan"));
        Assert.Equal(40, SensorHistory.Value(Snap(1, 60), "gpu"));
        Assert.Equal(50, SensorHistory.Value(Snap(1, 60), "cpuTemp"));
        Assert.Null(SensorHistory.Value(Snap(1, 60), "other"));
    }

    [Fact]
    public void TheSensorHistoryAveragesALongRangeIntoFewerPoints()
    {
        var history = new SensorHistory(new SystemMonitor(NullLogger<SystemMonitor>.Instance));
        for (var i = 0; i < 600; i++) history.Add(Snap(i % 2 == 0 ? 0 : 100, 50));
        var cpu = (double?[])((dynamic)history.Range("cpu", 120)!).values;
        Assert.Equal(240, cpu.Length);
        Assert.All(cpu, v => Assert.InRange(v!.Value, 0, 100));
        Assert.Equal(50, cpu.Average(v => v!.Value), 0);
    }

    private ConfigStore Store(string json = "{}")
    {
        var path = Path.Combine(_dir, "config.json");
        File.WriteAllText(path, json);
        return new ConfigStore(path);
    }

    [Fact]
    public void ADailyBackupIsKeptAndCanBeRestored()
    {
        var store = Store("{\"pages\": [{\"id\": \"old\", \"title\": \"Old\", \"widgets\": []}]}");
        var backups = new ConfigBackups(store, NullLogger<ConfigBackups>.Instance);
        var day = new DateTime(2026, 12, 20);
        Assert.NotNull(backups.SaveToday(day));
        Assert.NotNull(backups.SaveToday(day)); // the same day again keeps the first copy
        Assert.Single(backups.List());
        Assert.Null(store.Save("{\"pages\": [{\"id\": \"new\", \"title\": \"New\", \"widgets\": []}]}"));
        Assert.Null(backups.Restore("2026-12-20"));
        Assert.Equal("old", store.Get().Pages[0].Id);
        Assert.Contains(Directory.GetFiles(backups.Folder), f => f.Contains("before-restore", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(null, "Pick a day")]
    [InlineData("yesterday", "Pick a day")]
    [InlineData("2026-01-01", "no copy")]
    public void ARestoreNeedsADayThatHasACopy(string? day, string message)
    {
        var backups = new ConfigBackups(Store(), NullLogger<ConfigBackups>.Instance);
        Assert.Contains(message, backups.Restore(day));
    }

    [Fact]
    public void ABrokenCopyIsNotRestored()
    {
        var store = Store();
        var backups = new ConfigBackups(store, NullLogger<ConfigBackups>.Instance);
        Directory.CreateDirectory(backups.Folder);
        File.WriteAllText(Path.Combine(backups.Folder, ConfigBackups.NameFor(new DateTime(2026, 12, 1))), "{broken");
        Assert.Contains("could not be read", backups.Restore("2026-12-01"));
        File.WriteAllText(Path.Combine(backups.Folder, ConfigBackups.NameFor(new DateTime(2026, 12, 2))), "null");
        Assert.Contains("empty", backups.Restore("2026-12-02"));
    }

    [Fact]
    public void OnlyThirtyDaysOfCopiesAreKept()
    {
        var backups = new ConfigBackups(Store(), NullLogger<ConfigBackups>.Instance);
        for (var d = 0; d < ConfigBackups.KeepDays + 5; d++) backups.SaveToday(new DateTime(2026, 10, 1).AddDays(d));
        Assert.Equal(ConfigBackups.KeepDays, backups.List().Count);
    }

    [Fact]
    public void ThePhoneAwayLockDoesNothingWhileOff()
    {
        var locked = 0;
        var lockIt = new PhoneAwayLock(Store(), NullLogger<PhoneAwayLock>.Instance) { LastSeen = () => [1000], LockNow = () => locked++ };
        Assert.False(lockIt.Check(new PhoneAwayConfig { Lock = false }, 999_999));
        Assert.False(lockIt.Check(new PhoneAwayConfig { Lock = true, AfterSec = 10 }, 999_999)); // never seen here first
        Assert.Equal(0, locked);
    }
}

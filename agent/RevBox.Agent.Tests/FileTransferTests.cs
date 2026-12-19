using System.Text.Json;
using RevBox.Agent;
using Xunit;

// Files widget: nothing moves without the widget, pieces must follow each other, names are made safe and never
// overwrite a file, and offered files are handed out by id only.
public sealed class FileTransferTests
{
    private static (FileTransfer Files, string Folder) With(bool widget = true, int maxMb = 2048)
    {
        var dir = Directory.CreateTempSubdirectory("rb-files-").FullName;
        var path = Path.Combine(dir, "config.json");
        var w = widget ? JsonSerializer.Serialize(new { id = "f", type = "files", x = 0, y = 0, w = 8, h = 4 }) : "";
        File.WriteAllText(path, "{\"files\":{\"maxMb\":" + maxMb + "},\"pages\":[{\"id\":\"p\",\"title\":\"p\",\"enabled\":true,\"widgets\":[" + w + "]}]}");
        var folder = Path.Combine(dir, "in");
        var files = new FileTransfer(new ConfigStore(path), Microsoft.Extensions.Logging.Abstractions.NullLogger<FileTransfer>.Instance)
        { FolderOverride = folder, ShowInFolder = _ => { }, OpenLink = _ => { } };
        return (files, folder);
    }

    private static readonly string Id = new('a', 32);
    private static MemoryStream Bytes(int n, byte b = 1) => new(Enumerable.Repeat(b, n).ToArray());

    [Theory]
    [InlineData("photo.jpg", "photo.jpg")]
    [InlineData("a/b\\c:d*e?.txt", "cde.txt")]
    [InlineData("..hidden", "hidden")]
    [InlineData("CON.txt", "_CON.txt")]
    [InlineData("", "file")]
    [InlineData(null, "file")]
    public void NamesAreMadeSafe(string? name, string expected) => Assert.Equal(expected, FileTransfer.SafeName(name));

    [Fact]
    public void LongNamesKeepTheirExtension()
    {
        var safe = FileTransfer.SafeName(new string('x', 300) + ".pdf");
        Assert.True(safe.Length <= FileTransfer.MaxNameLength);
        Assert.EndsWith(".pdf", safe);
    }

    [Fact]
    public void ATakenNameGetsANumber()
    {
        var dir = Directory.CreateTempSubdirectory("rb-free-").FullName;
        Assert.Equal(Path.Combine(dir, "a.txt"), FileTransfer.FreeName(dir, "a.txt"));
        File.WriteAllText(Path.Combine(dir, "a.txt"), "1");
        Assert.Equal(Path.Combine(dir, "a (2).txt"), FileTransfer.FreeName(dir, "a.txt"));
    }

    [Fact]
    public async Task NothingIsReceivedWithoutTheWidget()
    {
        var (files, folder) = With(widget: false);
        var (status, _) = await files.Upload(Id, "a.txt", 0, 3, Bytes(3), default);
        Assert.Equal(403, status);
        Assert.False(Directory.Exists(folder));
        Assert.NotNull(files.Link("https://example.com"));
    }

    [Fact]
    public async Task BadIdsAndOversizedFilesAreRefused()
    {
        var (files, _) = With(maxMb: 1);
        Assert.Equal(400, (await files.Upload("../x", "a.txt", 0, 3, Bytes(3), default)).Status);
        Assert.Equal(413, (await files.Upload(Id, "a.txt", 0, 2 * 1024 * 1024, Bytes(3), default)).Status);
        Assert.Equal(413, (await files.Upload(Id, "a.txt", 0, 2, Bytes(3), default)).Status); // more than announced
    }

    [Fact]
    public async Task PiecesArriveInOrderAndTheFileLandsUnderAFreeName()
    {
        var (files, folder) = With();
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "note.txt"), "already here");
        string? arrived = null;
        files.Received += n => arrived = n;

        Assert.Equal(200, (await files.Upload(Id, "note.txt", 0, 6, Bytes(4), default)).Status);
        Assert.Equal("part", files.View().Items.Single().State);
        var (wrong, _) = await files.Upload(Id, "note.txt", 0, 6, Bytes(2), default); // the phone lost track
        Assert.Equal(409, wrong);
        Assert.Equal(200, (await files.Upload(Id, "note.txt", 4, 6, Bytes(2, 2), default)).Status);

        Assert.Equal("note (2).txt", arrived);
        Assert.Equal(new byte[] { 1, 1, 1, 1, 2, 2 }, File.ReadAllBytes(Path.Combine(folder, "note (2).txt")));
        Assert.Equal("already here", File.ReadAllText(Path.Combine(folder, "note.txt")));
        Assert.Empty(Directory.GetFiles(folder, ".revbox-*"));
        var item = files.View().Items.Single();
        Assert.Equal(("done", "in", 6L), (item.State, item.Dir, item.Size));
        // a repeated last piece (the answer was lost) is answered as done, not written twice
        Assert.Equal(200, (await files.Upload(Id, "note.txt", 4, 6, Bytes(2, 2), default)).Status);
        Assert.Equal(2, Directory.GetFiles(folder).Length);
    }

    [Fact]
    public void OnlyWebLinksAreOpened()
    {
        var (files, _) = With();
        Assert.NotNull(files.Link("file:///C:/Windows/System32/cmd.exe"));
        Assert.NotNull(files.Link("javascript:alert(1)"));
        Assert.Null(files.Link("https://example.com/page"));
        Assert.Equal("link", files.View().Items.Single().State);
    }

    [Fact]
    public void OfferedFilesAreHandedOutByIdOnly()
    {
        var (files, _) = With();
        var src = Path.Combine(Directory.CreateTempSubdirectory("rb-out-").FullName, "report.pdf");
        File.WriteAllBytes(src, [1, 2, 3]);
        var (offered, error) = files.Offer([src, src + ".missing"]);
        Assert.Equal(1, offered);
        Assert.NotNull(error);
        var item = files.View().Items.Single(i => i.Dir == "out");
        Assert.Equal(("ready", "report.pdf", 3L), (item.State, item.Name, item.Size));
        Assert.Null(files.Open(new string('b', 32)));
        var open = files.Open(item.Id);
        Assert.NotNull(open);
        using (open.Value.Stream) Assert.Equal(3, open.Value.Size);
        files.Got(item.Id);
        Assert.Equal("sent", files.View().Items.Single(i => i.Dir == "out").State);
    }

    [Fact]
    public void FoldersAreNotOffered()
    {
        var (files, _) = With();
        var (offered, error) = files.Offer([Directory.CreateTempSubdirectory("rb-dir-").FullName]);
        Assert.Equal(0, offered);
        Assert.Equal("Folders cannot be sent, only files", error);
    }
}

// My day: timed events of today and tomorrow only, soonest first, a meeting in two calendars once (with its Join link).
public sealed class MyDayTests
{
    private static CalendarEvent Ev(string title, long start, long end, bool allDay = false, string? join = null) =>
        new(title, start, end, allDay, null, "Outlook", "#2979ff") { Join = join };

    [Fact]
    public void KeepsTheComingTimedEventsOnce()
    {
        const long now = 1_000_000, until = 2_000_000;
        var list = MyDay.Events([
            Ev("Ended", 100, 900_000),
            Ev("All day", 900_000, 1_900_000, allDay: true),
            Ev("Later", 1_500_000, 1_600_000),
            Ev("Sync", 1_200_000, 1_300_000),
            Ev("Sync", 1_200_000, 1_300_000, join: "https://teams.microsoft.com/l/meetup-join/x"),
            Ev("Now", 990_000, 1_100_000),
            Ev("After tomorrow", 2_100_000, 2_200_000),
        ], now, until);
        Assert.Equal(["Now", "Sync", "Later"], list.Select(e => e.Title));
        Assert.Equal("https://teams.microsoft.com/l/meetup-join/x", list[1].Join);
    }

    [Fact]
    public void ShowsAtMostSix()
    {
        var many = Enumerable.Range(0, 10).Select(i => Ev("E" + i, 1_000_000 + i * 1000, 1_000_500 + i * 1000));
        Assert.Equal(MyDay.MaxEvents, MyDay.Events(many, 0, long.MaxValue).Count);
    }

    [Fact]
    public void TomorrowEndsAtTheSecondMidnight()
    {
        var now = DateTimeOffset.Now;
        var end = DateTimeOffset.FromUnixTimeMilliseconds(MyDay.EndOfTomorrow(now)).ToLocalTime();
        Assert.Equal(now.ToLocalTime().Date.AddDays(2), end.Date);
        Assert.Equal(TimeSpan.Zero, end.TimeOfDay);
    }
}

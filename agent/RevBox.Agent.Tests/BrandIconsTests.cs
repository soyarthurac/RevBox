using RevBox.Agent;
using Xunit;

public sealed class BrandIconsTests
{
    [Theory]
    [InlineData(@"shell:AppsFolder\Microsoft.VisualStudioCode", null, "VS Code", "vscode")]
    [InlineData("code", null, "Editor", "vscode")]
    [InlineData("open", "-a \"Visual Studio Code\"", "VS Code", "vscode")]
    [InlineData(@"C:\Program Files\Google\Chrome\Application\chrome.exe", null, "Web", "googlechrome")]
    [InlineData("/usr/bin/firefox", null, "", "firefoxbrowser")]
    [InlineData("spotify:", null, "Music", "spotify")]
    [InlineData("open", "-a Spotify", "", "spotify")]
    [InlineData("https://www.youtube.com/feed/subscriptions", null, "", "youtube")]
    [InlineData("https://music.youtube.com", null, "", "youtubemusic")]
    [InlineData("steam://rungameid/570", null, "Dota", "steam")]
    [InlineData("https://discord.com/channels/@me", null, "", "discord")]
    [InlineData("https://github.com", null, "Browser", "github")]
    [InlineData("some-launcher.exe", null, "Spotify", "spotify")]
    [InlineData(@"shell:AppsFolder\Microsoft.Todos_8wekyb3d8bbwe!App", null, "Tareas", "microsofttodo")]
    [InlineData("https://to-do.office.com/tasks/", null, "", "microsofttodo")]
    [InlineData("other.exe", null, "To Do", "microsofttodo")]
    [InlineData(@"shell:AppsFolder\MSTeams_8wekyb3d8bbwe!MSTeams", null, "", "microsoftteams")]
    [InlineData(@"shell:AppsFolder\Microsoft.OutlookForWindows_8wekyb3d8bbwe!Microsoft.OutlookforWindows", null, "", "microsoftoutlook")]
    [InlineData("https://outlook.office.com/mail/", null, "", "microsoftoutlook")]
    [InlineData(@"C:\Program Files\Microsoft Office\root\Office16\WINWORD.EXE", null, "", "microsoftword")]
    [InlineData(@"C:\Program Files\Microsoft Office\root\Office16\EXCEL.EXE", null, "", "microsoftexcel")]
    [InlineData("msedge", "https://example.com", "", "microsoftedge")]
    [InlineData("https://www.office.com", null, "", "microsoft365")]
    [InlineData("ms-windows-store:", null, "", "microsoftstore")]
    [InlineData(@"shell:AppsFolder\Microsoft.GamingApp_8wekyb3d8bbwe!Microsoft.Xbox.App", null, "", "xbox")]
    [InlineData("https://github.com/copilot", null, "", "githubcopilot")]
    [InlineData("https://play.google.com/store", null, "", "googleplay")]
    [InlineData("https://docs.google.com/spreadsheets/d/1", null, "", "googlesheets")]
    [InlineData("https://www.google.com", null, "", "google")]
    public void FindsTheAppAShortcutOpens(string cmd, string? args, string label, string expected) =>
        Assert.Equal(expected, BrandIcons.Find(cmd, args, label, BrandIcons.Brands)?.Id);

    [Theory]
    [InlineData("builtin:lock", null, "Lock")]
    [InlineData("builtin:mute", null, "Spotify")]
    [InlineData("calc.exe", null, "Calculator")]
    [InlineData("ms-settings:", null, "Settings")]
    [InlineData(@"C:\code\build.ps1", null, "Build")]
    [InlineData("https://notfirefoxish.example", null, "")]
    public void LeavesOtherShortcutsAlone(string cmd, string? args, string label) =>
        Assert.Null(BrandIcons.Find(cmd, args, label, BrandIcons.Brands));

    [Fact]
    public void EveryBrandLoadsAndDrawsAnSvg()
    {
        Assert.True(BrandIcons.Brands.Count > 50);
        Assert.Equal(BrandIcons.Brands.Count, BrandIcons.Brands.Select(b => b.Id).Distinct().Count());
        foreach (var b in BrandIcons.Brands)
        {
            var svg = System.Text.Encoding.UTF8.GetString(BrandIcons.Svg(b));
            Assert.StartsWith("<svg", svg);
            System.Xml.Linq.XDocument.Parse(svg); // well-formed
        }
    }

    [Fact]
    public void AUrlShortcutGetsTheLogoAsItsPicture()
    {
        var sc = new Shortcut { Id = "yt-brand-test", Label = "Videos", Cmd = "https://www.youtube.com" };
        var dir = Path.Combine(Path.GetTempPath(), "revbox-brand-" + Guid.NewGuid().ToString("N"));
        try
        {
            var uploads = new ShortcutIconUploads(dir);
            var pic = ShortcutIcons.Picture(sc, uploads, uploadOnly: false);
            Assert.Equal("image/svg+xml", pic!.Value.ContentType);
            Assert.Null(ShortcutIcons.Picture(sc, uploads, uploadOnly: true)); // a Big button is only filled by an upload
            Assert.Equal(ShortcutIcons.Revision(sc), ShortcutIcons.Revision(new Shortcut { Cmd = "https://youtu.be/x" }));
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}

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

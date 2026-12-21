namespace RevBox.Agent;

/// <summary>
/// builtin:screenshot: a picture of the screen, saved in Pictures › RevBox and offered to the phone in the Files widget,
/// ready to download. Args: empty or "all" for every display, a display number for one, "front" for the window in front.
/// </summary>
public static class ScreenCapture
{
    /// <summary>Set by the agent: offers a saved file to the phone (the Files widget); returns an error or null.</summary>
    internal static Func<string, string?>? OfferToPhone;

    internal static string Folder() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures) is { Length: > 0 } pics ? pics
            : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "RevBox");

    internal static string FileName(DateTime now) => $"Screenshot {now:yyyy-MM-dd HH.mm.ss}.png";

    public static string? Take(string? args)
    {
        var dir = Folder();
        Directory.CreateDirectory(dir);
        var path = Path.Combine(dir, FileName(DateTime.Now));
        var what = (args ?? "").Trim().ToLowerInvariant();
#if WINDOWS
        System.Drawing.Rectangle box;
        if (what == "front" && OpenWindows.FrontBounds() is { } fb) box = fb;
        else if (int.TryParse(what, out var n) && n >= 1 && n <= System.Windows.Forms.Screen.AllScreens.Length) box = System.Windows.Forms.Screen.AllScreens[n - 1].Bounds;
        else box = System.Windows.Forms.SystemInformation.VirtualScreen;
        if (box.Width <= 0 || box.Height <= 0) return "nothing to capture";
        using (var bmp = new System.Drawing.Bitmap(box.Width, box.Height))
        {
            using (var g = System.Drawing.Graphics.FromImage(bmp)) g.CopyFromScreen(box.Location, System.Drawing.Point.Empty, box.Size);
            bmp.Save(path, System.Drawing.Imaging.ImageFormat.Png);
        }
#else
        var ok = OperatingSystem.IsMacOS() ? Sh.RunWithTimeout(10_000, "screencapture", "-x", path) is not null
            : Sh.RunWithTimeout(10_000, "grim", path) is not null || Sh.RunWithTimeout(10_000, "gnome-screenshot", "-f", path) is not null
              || Sh.RunWithTimeout(10_000, "import", "-window", "root", path) is not null;
        if (!ok || !File.Exists(path)) return "no screenshot tool found (install grim, gnome-screenshot or ImageMagick)";
#endif
        return OfferToPhone?.Invoke(path);
    }
}

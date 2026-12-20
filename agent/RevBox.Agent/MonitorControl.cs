namespace RevBox.Agent;

/// <summary>
/// builtin:monitor: a monitor's own settings over DDC/CI, as its buttons would change them: brightness, contrast, its
/// speakers' volume and the input it shows (HDMI, DisplayPort, USB-C). Args: "brightness 70", "contrast 50", "volume 30",
/// "input hdmi1" (or a VCP code number), and an optional display number at the end ("input dp1 2"). Windows only; a
/// monitor that has DDC/CI turned off in its own menu ignores it.
/// </summary>
public static class MonitorControl
{
    // MCCS input source values (VCP 0x60); most monitors follow them, a few number their inputs their own way
    internal static readonly Dictionary<string, uint> Inputs = new(StringComparer.OrdinalIgnoreCase)
    {
        ["vga"] = 0x01, ["vga1"] = 0x01, ["vga2"] = 0x02, ["dvi"] = 0x03, ["dvi1"] = 0x03, ["dvi2"] = 0x04,
        ["dp"] = 0x0F, ["dp1"] = 0x0F, ["dp2"] = 0x10, ["displayport"] = 0x0F, ["displayport1"] = 0x0F, ["displayport2"] = 0x10,
        ["hdmi"] = 0x11, ["hdmi1"] = 0x11, ["hdmi2"] = 0x12, ["hdmi3"] = 0x13, ["usbc"] = 0x1B, ["usb-c"] = 0x1B, ["thunderbolt"] = 0x1B,
    };

    /// <summary>The VCP code, value and display (1-based, 0 = every monitor) the args ask for, or an error.</summary>
    internal static (byte Code, uint Value, int Display, string? Error) Parse(string? args)
    {
        var parts = (args ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length is < 2 or > 3) return (0, 0, 0, "monitor: use brightness|contrast|volume <0-100>, or input <hdmi1|hdmi2|dp1|dp2|usbc|number>, and a display number if you like");
        var display = 0;
        if (parts.Length == 3 && (!int.TryParse(parts[2], out display) || display is < 1 or > 16)) return (0, 0, 0, "monitor: the display number is 1 to 16");
        var what = parts[0].ToLowerInvariant();
        if (what == "input")
        {
            if (Inputs.TryGetValue(parts[1], out var input)) return (0x60, input, display, null);
            var hex = parts[1].StartsWith("0x", StringComparison.OrdinalIgnoreCase);
            return uint.TryParse(hex ? parts[1][2..] : parts[1], hex ? System.Globalization.NumberStyles.HexNumber : System.Globalization.NumberStyles.Integer,
                System.Globalization.CultureInfo.InvariantCulture, out var code) && code is > 0 and < 256
                ? (0x60, code, display, null) : (0, 0, 0, $"monitor: unknown input \"{parts[1]}\"");
        }
        byte vcp = what switch { "brightness" or "brillo" => 0x10, "contrast" or "contraste" => 0x12, "volume" or "volumen" => 0x62, _ => 0 };
        if (vcp == 0) return (0, 0, 0, $"monitor: unknown setting \"{parts[0]}\"");
        return int.TryParse(parts[1], out var level) && level is >= 0 and <= 100 ? (vcp, (uint)level, display, null) : (0, 0, 0, "monitor: the level is 0 to 100");
    }

    /// <summary>Sends it; null on success.</summary>
    public static string? Run(string? args)
    {
        var (code, value, display, error) = Parse(args);
        if (error is not null) return error;
#if WINDOWS
        return WindowsDeckNative.SetVcp(display, code, value) ? null : "no monitor answered over DDC/CI (turn DDC/CI on in the monitor's own menu)";
#else
        string[] args2 = display > 0 ? ["--display", display.ToString(), "setvcp", code.ToString("X2"), value.ToString()] : ["setvcp", code.ToString("X2"), value.ToString()];
        if (Sh.RunWithTimeout(8000, "ddcutil", args2) is null) return "ddcutil is not installed or no monitor answered";
        return null;
#endif
    }
}

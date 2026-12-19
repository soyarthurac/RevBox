namespace RevBox.Agent;

/// <summary>
/// Turns what was pressed and clicked on the computer while recording (Settings › Shortcuts › a macro › Record) into
/// macro steps: letters, digits and spaces typed without Ctrl, Alt or Win become one <c>text:</c> step, any other key
/// a <c>keys:</c> step (ctrl+c, enter, alt+tab), clicks a <c>click:x,y</c> or <c>rightclick:x,y</c> step and pauses of
/// a third of a second or more a <c>wait:</c> step. Windows records (MacroRecorder.cs); the steps play back anywhere.
/// </summary>
public static class MacroRecording
{
    public enum Kind { KeyDown, KeyUp, Click, RightClick }

    /// <summary>One thing that happened: a key by its Windows virtual-key code, or a click at a desktop pixel.</summary>
    public readonly record struct Event(long Ms, Kind Kind, int Vk = 0, int X = 0, int Y = 0);

    public const int MaxSteps = 200, MaxWaitMs = 10_000, MinWaitMs = 300;

    private static readonly Dictionary<int, string> Names = BuildNames();

    private static Dictionary<int, string> BuildNames()
    {
        var names = new Dictionary<int, string>
        {
            [0x0D] = "enter", [0x09] = "tab", [0x1B] = "esc", [0x20] = "space", [0x08] = "backspace", [0x2E] = "delete",
            [0x2D] = "insert", [0x24] = "home", [0x23] = "end", [0x21] = "pageup", [0x22] = "pagedown", [0x26] = "up",
            [0x28] = "down", [0x25] = "left", [0x27] = "right", [0x2C] = "printscreen", [0xBD] = "minus", [0xBB] = "equals",
            [0xBC] = "comma", [0xBE] = "period", [0xBF] = "slash", [0xBA] = "semicolon", [0xDB] = "bracketleft",
            [0xDD] = "bracketright", [0xB3] = "playpause", [0xB0] = "nexttrack", [0xB1] = "prevtrack", [0xAD] = "mute",
            [0xAF] = "volumeup", [0xAE] = "volumedown", [0x90] = "numlock",
            [0x6A] = "numpadmultiply", [0x6B] = "numpadadd", [0x6D] = "numpadsubtract", [0x6E] = "numpaddecimal", [0x6F] = "numpaddivide",
        };
        for (var c = 'A'; c <= 'Z'; c++) names[c] = char.ToLowerInvariant(c).ToString();
        for (var c = '0'; c <= '9'; c++) names[c] = c.ToString();
        for (var i = 0; i < 10; i++) names[0x60 + i] = "numpad" + i;
        for (var i = 1; i <= 24; i++) names[0x6F + i] = "f" + i;
        return names;
    }

    /// <summary>The modifier a virtual key is (either side), or null.</summary>
    private static string? Modifier(int vk) => vk switch
    {
        0x10 or 0xA0 or 0xA1 => "shift",
        0x11 or 0xA2 or 0xA3 => "ctrl",
        0x12 or 0xA4 or 0xA5 => "alt",
        0x5B or 0x5C => "win",
        _ => null,
    };

    /// <summary>The steps for these events, in order; keys RevBox cannot press are left out.</summary>
    public static List<string> Steps(IEnumerable<Event> events)
    {
        var steps = new List<string>();
        var held = new HashSet<string>();
        var text = new System.Text.StringBuilder();
        long? last = null;
        void FlushText() { if (text.Length > 0) { steps.Add("text:" + text); text.Clear(); } }
        void Add(string step) { FlushText(); steps.Add(step); }
        void Pause(long ms)
        {
            if (last is { } before && ms - before >= MinWaitMs)
            {
                FlushText();
                // to the nearest 50 ms: the step a person reads, not the jitter of the hook
                steps.Add("wait:" + Math.Min(MaxWaitMs, (int)Math.Round((ms - before) / 50.0) * 50));
            }
            last = ms;
        }

        foreach (var e in events)
        {
            if (steps.Count >= MaxSteps) break;
            switch (e.Kind)
            {
                case Kind.KeyUp:
                    if (Modifier(e.Vk) is { } up) held.Remove(up);
                    break;
                case Kind.KeyDown:
                    if (Modifier(e.Vk) is { } down) { held.Add(down); break; }
                    if (!Names.TryGetValue(e.Vk, out var name)) break;
                    Pause(e.Ms);
                    var plain = !held.Contains("ctrl") && !held.Contains("alt") && !held.Contains("win");
                    if (plain && name.Length == 1 && char.IsAsciiLetter(name[0])) { text.Append(held.Contains("shift") ? char.ToUpperInvariant(name[0]) : name[0]); break; }
                    if (plain && !held.Contains("shift") && (name == "space" || (name.Length == 1 && char.IsAsciiDigit(name[0]))))
                    {
                        text.Append(name == "space" ? ' ' : name[0]);
                        break;
                    }
                    Add("keys:" + string.Join("+", new[] { "ctrl", "shift", "alt", "win" }.Where(held.Contains).Append(name)));
                    break;
                case Kind.Click:
                case Kind.RightClick:
                    Pause(e.Ms);
                    Add($"{(e.Kind == Kind.Click ? "click" : "rightclick")}:{e.X},{e.Y}");
                    break;
            }
        }
        FlushText();
        // the settings page trims each step, so spaces at either end of a text step are pressed as the Space key instead
        var result = new List<string>();
        foreach (var step in steps)
        {
            if (!step.StartsWith("text:", StringComparison.Ordinal)) { result.Add(step); continue; }
            var t = step[5..];
            var inner = t.Trim(' ');
            var lead = t.Length - t.TrimStart(' ').Length;
            var trail = inner.Length == 0 ? 0 : t.Length - t.TrimEnd(' ').Length;
            result.AddRange(Enumerable.Repeat("keys:space", lead));
            if (inner.Length > 0) result.Add("text:" + inner);
            result.AddRange(Enumerable.Repeat("keys:space", trail));
        }
        return result.Count > MaxSteps ? result[..MaxSteps] : result;
    }

    /// <summary>"x,y" of a click: step, or null when it is not two whole numbers.</summary>
    public static (int X, int Y)? Point(string value)
    {
        var parts = value.Split(',', StringSplitOptions.TrimEntries);
        return parts.Length == 2 && int.TryParse(parts[0], out var x) && int.TryParse(parts[1], out var y)
            && Math.Abs(x) <= 100_000 && Math.Abs(y) <= 100_000 ? (x, y) : null;
    }
}

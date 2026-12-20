using Anthropic;
using Anthropic.Models.Beta.Messages;

namespace RevBox.Agent;

/// <summary>
/// The AI button and the other AI helpers (the page builder, the meeting summary): Claude, through the official Anthropic
/// SDK, with the user's own API key (Settings › General › AI). Nothing is sent unless a key is set and a key or a button
/// on the settings page asks for it; the text sent is the clipboard (the AI key) or what the user typed.
/// </summary>
public static class AiAssist
{
    public const string Model = "claude-opus-5-5";
    public const int MaxInputChars = 60_000;

    /// <summary>Tests answer here instead of the API: (system, user) → reply.</summary>
    internal static Func<string, string, string>? Fake;

    /// <summary>What an AI key's argument asks for, as an instruction: summarize, fix, translate:xx, reply, or custom:text.</summary>
    internal static string? Instruction(string? args)
    {
        var a = (args ?? "").Trim();
        var colon = a.IndexOf(':');
        var (verb, rest) = colon > 0 ? (a[..colon].Trim().ToLowerInvariant(), a[(colon + 1)..].Trim()) : (a.ToLowerInvariant(), "");
        return verb switch
        {
            "" or "summarize" or "summary" or "resumir" => "Summarize the text in a few short sentences, in the language it is written in.",
            "fix" or "correct" or "corregir" => "Correct the spelling, grammar and punctuation of the text. Keep its language, meaning, tone and formatting. Return only the corrected text.",
            "translate" or "traducir" => $"Translate the text into {(rest.Length > 0 ? rest : "English")}. Keep its formatting. Return only the translation.",
            "reply" or "responder" => "Write a short, polite reply to this message, in its language. Return only the reply.",
            "formal" => "Rewrite the text in a clear, professional tone, in its language. Return only the rewritten text.",
            "custom" or "prompt" when rest.Length > 0 => rest,
            _ => null,
        };
    }

    /// <summary>One question to Claude with the user's key. Throws InvalidOperationException with a message for the user.</summary>
    public static string Ask(string? apiKey, string system, string user, int maxTokens = 8000)
    {
        if (Fake is { } fake) return fake(system, user);
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Set your Anthropic API key in Settings › General › AI first.");
        if (user.Length > MaxInputChars) throw new InvalidOperationException($"The text is too long (more than {MaxInputChars} characters).");
        return Task.Run(async () =>
        {
            AnthropicClient client = new() { ApiKey = apiKey.Trim() };
            var response = await client.Beta.Messages.Create(new MessageCreateParams
            {
                Model = Model,
                MaxTokens = maxTokens,
                System = system,
                // quick text jobs: low effort keeps the answer fast; a refused request is re-served by the recommended model
                OutputConfig = new BetaOutputConfig { Effort = Effort.Low },
                Betas = ["server-side-fallback-2026-07-01"],
                Fallbacks = new Default(),
                Messages = [new BetaUserMessageParam { Content = user }],
            });
            if (response.StopReason == "refusal") throw new InvalidOperationException("Claude declined this request.");
            var text = string.Concat(response.Content.Select(b => b.Value).OfType<BetaTextBlock>().Select(t => t.Text)).Trim();
            if (text.Length == 0) throw new InvalidOperationException("Claude sent back no text.");
            return text;
        }).GetAwaiter().GetResult();
    }

    /// <summary>The meeting copilot: a transcript → its summary, the agreements and the tasks, in the transcript's language.</summary>
    public static MeetingNotes Meeting(string? apiKey, string? transcript)
    {
        var said = (transcript ?? "").Trim();
        if (said.Length < 20) throw new InvalidOperationException("There is not enough text to sum up yet.");
        var reply = Ask(apiKey, "You take notes for a meeting from its transcript (speech recognition, so expect mistakes and no speaker names). "
            + "Answer with one JSON object only, no prose, no code fence: {\"summary\": \"3-6 sentences\", \"decisions\": [\"...\"], \"tasks\": [\"short action, with who if said\"]}. "
            + "Write in the language of the transcript. Use empty arrays when there are none.", said, 4000);
        var a = reply.IndexOf('{'); var b = reply.LastIndexOf('}');
        if (a < 0 || b <= a) throw new InvalidOperationException("Claude's answer could not be read. Try again.");
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(reply[a..(b + 1)]);
            var root = doc.RootElement;
            static string[] List(System.Text.Json.JsonElement r, string name) =>
                r.TryGetProperty(name, out var v) && v.ValueKind == System.Text.Json.JsonValueKind.Array
                    ? v.EnumerateArray().Where(x => x.ValueKind == System.Text.Json.JsonValueKind.String).Select(x => x.GetString()!.Trim()).Where(x => x.Length > 0).Take(30).ToArray()
                    : [];
            var summary = root.TryGetProperty("summary", out var sm) && sm.ValueKind == System.Text.Json.JsonValueKind.String ? sm.GetString()!.Trim() : "";
            return new MeetingNotes(summary, List(root, "decisions"), List(root, "tasks"));
        }
        catch (System.Text.Json.JsonException) { throw new InvalidOperationException("Claude's answer could not be read. Try again."); }
    }

    /// <summary>builtin:ai: the clipboard's text through the instruction in <paramref name="args"/>, pasted into the app in front.</summary>
    internal static string Transform(string? apiKey, string? args, string clipboard)
    {
        var instruction = Instruction(args) ?? throw new InvalidOperationException("ai: use summarize, fix, translate:<language>, reply, formal or custom:<instruction>");
        if (string.IsNullOrWhiteSpace(clipboard)) throw new InvalidOperationException("Copy some text first: the AI key works on the clipboard.");
        return Ask(apiKey, "You transform text the user copied on their computer. " + instruction
            + " Answer with the resulting text only: no preamble, no quotes around it, no notes.", clipboard);
    }
}

public sealed record MeetingNotes(string Summary, string[] Decisions, string[] Tasks);

/// <summary>Create with AI (Settings › General › AI): a page or a key drafted by Claude from a description, as JSON the
/// settings page then checks like an imported page file.</summary>
public static class AiBuilder
{
    internal static string CatalogSummary()
    {
        var sb = new System.Text.StringBuilder();
        using var doc = System.Text.Json.JsonDocument.Parse(Catalog.WidgetsJson);
        foreach (var w in doc.RootElement.EnumerateArray())
        {
            var desc = w.TryGetProperty("desc", out var d) ? d.GetString() ?? "" : "";
            if (desc.Length > 110) desc = desc[..110] + "…";
            sb.Append("- ").Append(w.GetProperty("type").GetString()).Append(" (").Append(w.TryGetProperty("name", out var n) ? n.GetString() : "").Append(", default ")
              .Append(w.TryGetProperty("w", out var ww) ? ww.GetInt32() : 4).Append('x').Append(w.TryGetProperty("h", out var hh) ? hh.GetInt32() : 3).Append("): ").Append(desc);
            if (w.TryGetProperty("options", out var opts) && opts.ValueKind == System.Text.Json.JsonValueKind.Array)
                sb.Append(" Options: ").Append(string.Join(", ", opts.EnumerateArray().Select(o => o.GetProperty("key").GetString() + ":" + (o.TryGetProperty("type", out var t) ? t.GetString() : "")).Take(8)));
            sb.Append('\n');
        }
        return sb.ToString();
    }

    internal const string ShortcutFormat = """
        A key (shortcut) is a JSON object: {"label": "...", "icon": "one emoji", "color": "#rrggbb", "cmd": "...", "args": "...", "steps": [...]}.
        cmd is a program path or name to start (e.g. "excel", "C:\\Users\\me\\Documents\\Sales.xlsx", "https://..."), or a built-in:
        builtin:keys (args: keys like "ctrl+shift+m"), builtin:text (args: text to type), builtin:macro (steps: "keys:ctrl+c", "text:hello",
        "wait:500", "page:<page id>", "shortcut:<key id>", "click", "if:meeting" ... "else" ... "endif"), builtin:teams-status (args: Available,
        Busy, DoNotDisturb, BeRightBack, Away or reset), builtin:mute, builtin:lock, builtin:screenshot, builtin:monitor (args: "brightness 70",
        "input hdmi1"), builtin:ai (args: summarize, fix, translate:<language>), builtin:openrgb (args: profile name).
        A macro that opens a program uses a step "shortcut:<id>" only for keys that exist; to open a program inside a macro, prefer
        one key per program. Use only these commands.
        """;

    /// <summary>Asks Claude for a page or a key; the JSON text of {"page": {...}} or {"shortcut": {...}}.</summary>
    public static string Build(string? apiKey, string? text, string? kind, IEnumerable<string> existingKeys)
    {
        var ask = (text ?? "").Trim();
        if (ask.Length is 0 or > 2000) throw new InvalidOperationException("Describe the page or the key in a few words (up to 2000 characters).");
        var page = kind != "shortcut";
        var system = page
            ? "You design pages for RevBox, a phone panel for a computer. A page is a 12-column by 6-row grid. Answer with one JSON object only, no prose, no code fence: "
              + "{\"page\": {\"title\": \"...\", \"icon\": \"one emoji\", \"widgets\": [{\"type\": \"...\", \"x\": 0, \"y\": 0, \"w\": 4, \"h\": 3, \"options\": {}}]}}. "
              + "Widgets must not overlap and must fit inside 12x6. Use only these widget types and option keys:\n" + CatalogSummary()
              + "\nExisting keys (for a shortcuts widget's ids option): " + string.Join(", ", existingKeys.Take(200))
            : "You create keys for RevBox, a phone panel that runs actions on a computer. Answer with one JSON object only, no prose, no code fence: {\"shortcut\": {...}}.\n" + ShortcutFormat;
        var reply = AiAssist.Ask(apiKey, system, ask, 8000).Trim();
        // a fence or a sentence around it despite the instruction: keep the outermost object
        var a = reply.IndexOf('{'); var b = reply.LastIndexOf('}');
        if (a < 0 || b <= a) throw new InvalidOperationException("Claude did not answer with a page or a key. Try describing it differently.");
        var json = reply[a..(b + 1)];
        try
        {
            var node = System.Text.Json.Nodes.JsonNode.Parse(json) as System.Text.Json.Nodes.JsonObject;
            if (node?[page ? "page" : "shortcut"] is not System.Text.Json.Nodes.JsonObject) throw new InvalidOperationException("Claude did not answer with a page or a key. Try describing it differently.");
            return node.ToJsonString();
        }
        catch (System.Text.Json.JsonException) { throw new InvalidOperationException("Claude's answer was not valid JSON. Try again."); }
    }
}

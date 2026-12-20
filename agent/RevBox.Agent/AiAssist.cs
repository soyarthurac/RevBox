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

    /// <summary>builtin:ai: the clipboard's text through the instruction in <paramref name="args"/>, pasted into the app in front.</summary>
    internal static string Transform(string? apiKey, string? args, string clipboard)
    {
        var instruction = Instruction(args) ?? throw new InvalidOperationException("ai: use summarize, fix, translate:<language>, reply, formal or custom:<instruction>");
        if (string.IsNullOrWhiteSpace(clipboard)) throw new InvalidOperationException("Copy some text first: the AI key works on the clipboard.");
        return Ask(apiKey, "You transform text the user copied on their computer. " + instruction
            + " Answer with the resulting text only: no preamble, no quotes around it, no notes.", clipboard);
    }
}

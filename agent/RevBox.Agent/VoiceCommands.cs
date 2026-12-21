using System.Globalization;
using System.Text;

namespace RevBox.Agent;

/// <summary>
/// Voice commands: what the phone heard ("RevBox, meeting mode") matched to the key with that name. The wake word and
/// filler words drop out, accents and case don't count; the whole name wins over a part of it, and a key matches only
/// when most of its name's words were said.
/// </summary>
public static class VoiceCommands
{
    private static readonly HashSet<string> Filler = new(StringComparer.Ordinal)
    {
        "revbox", "rev", "box", "please", "por", "favor", "porfa", "run", "ejecuta", "ejecutar", "activa", "activar", "pon", "poner",
        "abre", "abrir", "open", "start", "inicia", "iniciar", "the", "el", "la", "los", "las", "un", "una", "de", "del", "a", "al", "hey", "oye", "ok",
    };

    internal static string Normalize(string? text)
    {
        var d = (text ?? "").Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(d.Length);
        foreach (var ch in d)
        {
            var cat = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (cat == UnicodeCategory.NonSpacingMark) continue;
            sb.Append(char.IsLetterOrDigit(ch) ? char.ToLowerInvariant(ch) : ' ');
        }
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    private static string[] Words(string text) => Normalize(text).Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => !Filler.Contains(w)).ToArray();

    public static Shortcut? Match(string? heard, IEnumerable<Shortcut> keys)
    {
        var said = Words(heard ?? "");
        if (said.Length == 0) return null;
        var saidText = string.Join(' ', said);
        Shortcut? best = null;
        var bestScore = 0.0;
        foreach (var k in keys)
        {
            var name = Words(k.Label);
            if (name.Length == 0) continue;
            var nameText = string.Join(' ', name);
            double score;
            if (nameText == saidText) score = 3;
            else if (saidText.Contains(nameText, StringComparison.Ordinal)) score = 2 + nameText.Length / 1000.0;
            else
            {
                var hit = name.Count(w => said.Contains(w));
                var share = hit / (double)name.Length;
                score = share >= 0.6 ? share : 0;
            }
            if (score > bestScore) { bestScore = score; best = k; }
        }
        return best;
    }
}

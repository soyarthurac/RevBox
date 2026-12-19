using System.IO.Compression;
using System.Text;
using QRCoder;

namespace RevBox.Agent;

/// <summary>
/// Share a page by QR (1.0.1): the page file (Settings › Pages › Export) packed into a short text code, "RBX1." and the
/// file deflated in base64url, and shown as a QR. Scan it with any phone camera, or copy the code into a chat; Import
/// code on the other computer opens it like a page file (with the same check of command and custom HTML widgets).
/// Nothing is uploaded anywhere: the code is the page itself. A page too big for one QR is shared as a file instead.
/// </summary>
public static class LayoutShare
{
    public const string Prefix = "RBX1.";
    /// <summary>What one QR holds at the lowest error correction, with room to spare.</summary>
    public const int MaxCodeChars = 2800;
    private const int MaxFileBytes = 1 << 20;

    /// <summary>The code for a page file, or null with the reason.</summary>
    public static (string? Code, string? Error) Pack(string pageFileJson)
    {
        var bytes = Encoding.UTF8.GetBytes(pageFileJson);
        if (bytes.Length > MaxFileBytes) return (null, "too big");
        using var ms = new MemoryStream();
        using (var z = new DeflateStream(ms, CompressionLevel.SmallestSize, leaveOpen: true)) z.Write(bytes);
        var code = Prefix + Convert.ToBase64String(ms.ToArray()).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        return code.Length > MaxCodeChars
            ? (null, "This page is too big for one QR code: share it as a file with Export page")
            : (code, null);
    }

    /// <summary>The page file in a code, or null when it is not a RevBox code.</summary>
    public static string? Unpack(string? code)
    {
        code = string.Concat((code ?? "").Where(c => !char.IsWhiteSpace(c)));
        if (!code.StartsWith(Prefix, StringComparison.Ordinal) || code.Length > MaxCodeChars + 100) return null;
        var b64 = code[Prefix.Length..].Replace('-', '+').Replace('_', '/');
        b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
        try
        {
            using var input = new MemoryStream(Convert.FromBase64String(b64));
            using var z = new DeflateStream(input, CompressionMode.Decompress);
            using var output = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            while ((read = z.Read(buffer)) > 0)
            {
                output.Write(buffer, 0, read);
                if (output.Length > MaxFileBytes) return null; // a code that inflates without end
            }
            return Encoding.UTF8.GetString(output.ToArray());
        }
        catch (Exception ex) when (ex is FormatException or InvalidDataException) { return null; }
    }

    /// <summary>The code as a QR (SVG, shown through an &lt;img&gt;).</summary>
    public static string Svg(string code)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(code, QRCodeGenerator.ECCLevel.L);
        return new SvgQRCode(data).GetGraphic(6, "#000000", "#ffffff", drawQuietZones: true);
    }
}

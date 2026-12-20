using System.Text;

namespace RevBox.Agent;

/// <summary>
/// The Scanner widget's pages: JPEG pictures the phone took and straightened, written here as one PDF in the Files
/// widget's folder (Settings › General › Files). The PDF is made by hand: one page per picture, the JPEG as it came
/// (DCTDecode), so nothing is decoded or re-encoded on this computer.
/// </summary>
public static class ScanToPdf
{
    public const int MaxPages = 30, MaxBytes = 12 * 1024 * 1024;

    /// <summary>A JPEG's width and height from its frame header, or null when it is no baseline/progressive JPEG.</summary>
    internal static (int W, int H)? JpegSize(byte[] j)
    {
        if (j.Length < 4 || j[0] != 0xFF || j[1] != 0xD8) return null;
        var i = 2;
        while (i + 9 < j.Length)
        {
            if (j[i] != 0xFF) { i++; continue; }
            var marker = j[i + 1];
            if (marker is 0xD8 or 0x01 || marker is >= 0xD0 and <= 0xD7) { i += 2; continue; }
            var len = (j[i + 2] << 8) | j[i + 3];
            if (marker is 0xC0 or 0xC1 or 0xC2) return ((j[i + 7] << 8) | j[i + 8], (j[i + 5] << 8) | j[i + 6]);
            i += 2 + len;
        }
        return null;
    }

    /// <summary>The PDF of these pages (A4-wide pages sized to each picture), or null when one is no JPEG.</summary>
    public static byte[]? Build(IReadOnlyList<byte[]> pages)
    {
        if (pages.Count is 0 or > MaxPages) return null;
        var sizes = pages.Select(JpegSize).ToList();
        if (sizes.Any(s => s is null)) return null;
        using var ms = new MemoryStream();
        var offsets = new List<long>();
        void W(string s) { var b = Encoding.ASCII.GetBytes(s); ms.Write(b); }
        void Obj(int n) { offsets.Add(ms.Position); W($"{n} 0 obj\n"); }
        W("%PDF-1.4\n%RBOX\n");
        var n = pages.Count;
        // 1 catalog, 2 pages, then for each page: page, image, content
        Obj(1); W("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Obj(2); W("<< /Type /Pages /Count " + n + " /Kids [" + string.Join(' ', Enumerable.Range(0, n).Select(k => $"{3 + k * 3} 0 R")) + "] >>\nendobj\n");
        for (var k = 0; k < n; k++)
        {
            var (w, h) = sizes[k]!.Value;
            // 595 points wide (A4), the height kept to the picture's shape
            var pw = 595.0; var ph = Math.Round(pw * h / Math.Max(1, w), 1);
            var ci = System.Globalization.CultureInfo.InvariantCulture;
            int page = 3 + k * 3, img = page + 1, content = page + 2;
            Obj(page); W($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {pw.ToString(ci)} {ph.ToString(ci)}] /Resources << /XObject << /Im{k} {img} 0 R >> >> /Contents {content} 0 R >>\nendobj\n");
            Obj(img); W($"<< /Type /XObject /Subtype /Image /Width {w} /Height {h} /ColorSpace /DeviceRGB /BitsPerComponent 8 /Filter /DCTDecode /Length {pages[k].Length} >>\nstream\n");
            ms.Write(pages[k]); W("\nendstream\nendobj\n");
            var draw = $"q {pw.ToString(ci)} 0 0 {ph.ToString(ci)} 0 0 cm /Im{k} Do Q";
            Obj(content); W($"<< /Length {draw.Length} >>\nstream\n{draw}\nendstream\nendobj\n");
        }
        var xref = ms.Position;
        W($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var o in offsets) W($"{o:D10} 00000 n \n");
        W($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return ms.ToArray();
    }

    /// <summary>Writes the PDF in <paramref name="folder"/>; the file's path, or an error.</summary>
    public static (string? Path, string? Error) Save(string folder, IReadOnlyList<byte[]> pages, DateTime now)
    {
        if (pages.Sum(p => (long)p.Length) > MaxBytes) return (null, "The pages are too large");
        if (Build(pages) is not { } pdf) return (null, "Send 1 to 30 JPEG pictures");
        Directory.CreateDirectory(folder);
        var path = System.IO.Path.Combine(folder, $"Scan {now:yyyy-MM-dd HH.mm.ss}.pdf");
        File.WriteAllBytes(path, pdf);
        return (path, null);
    }
}

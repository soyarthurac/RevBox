using RevBox.Agent;
using Xunit;

/// <summary>Sharing a page by QR: the code round-trips, too big a page is refused, and junk is not a code.</summary>
public sealed class LayoutShareTests
{
    private const string Page = """{"revbox":"pages","version":1,"pages":[{"id":"home","title":"Casa","widgets":[{"id":"a","type":"clock","x":0,"y":0,"w":4,"h":2,"options":{"seconds":true}}]}]}""";

    [Fact]
    public void ACodeGivesBackThePageFile()
    {
        var (code, error) = LayoutShare.Pack(Page);
        Assert.Null(error);
        Assert.StartsWith(LayoutShare.Prefix, code);
        Assert.DoesNotContain('+', code!);
        Assert.Equal(Page, LayoutShare.Unpack(code));
        Assert.Equal(Page, LayoutShare.Unpack(" " + code[..20] + "\n" + code[20..] + " ")); // copied with line breaks
        Assert.Contains("<svg", LayoutShare.Svg(code));
    }

    [Fact]
    public void APageTooBigForOneQrIsRefused()
    {
        var random = new Random(7);
        var big = "{\"x\":\"" + string.Concat(Enumerable.Range(0, 6000).Select(_ => (char)random.Next('a', 'z'))) + "\"}";
        var (code, error) = LayoutShare.Pack(big);
        Assert.Null(code);
        Assert.Contains("file", error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("hello")]
    [InlineData("RBX1.!!!")]
    [InlineData("RBX1.aGVsbG8")]
    public void OtherTextIsNotACode(string? text) => Assert.Null(LayoutShare.Unpack(text));
}

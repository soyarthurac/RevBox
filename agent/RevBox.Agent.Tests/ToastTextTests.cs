using RevBox.Agent;
using Xunit;

public class ToastTextTests
{
    [Fact]
    public void TheFirstTextIsTheTitleAndTheRestTheBody()
    {
        var xml = "<toast><visual><binding template=\"ToastGeneric\"><text>Ana López</text><text>¿Vemos lo del pedido?</text><text>Ahora</text></binding></visual></toast>";
        Assert.Equal(("Ana López", "¿Vemos lo del pedido?\nAhora"), ToastText.Parse(xml));
    }

    [Fact]
    public void ABrokenPayloadGivesNothing() => Assert.Equal(("", ""), ToastText.Parse("<toast><visual"));

    [Theory]
    [InlineData("Microsoft.Office.OUTLOOK.EXE.15", "Outlook")]
    [InlineData("Contoso.Tool.EXE.1", "Tool")]
    [InlineData("C:\\Program Files\\App\\notes.exe", "notes")]
    [InlineData("", "")]
    public void AppIdsReadAsNames(string id, string name) => Assert.Equal(name, ToastText.FriendlyApp(id));
}

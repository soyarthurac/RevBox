using RevBox.Agent;
using Xunit;

/// <summary>The computer's Wi-Fi network as each system's tool reports it.</summary>
public sealed class WifiNetworkTests
{
    [Fact]
    public void NetshGivesTheSsidNotTheBssid()
    {
        var output = "\r\nThere is 1 interface on the system:\r\n\r\n    Name                   : Wi-Fi\r\n    State                  : connected\r\n    SSID                   : Arthur Studio\r\n    BSSID                  : 9c:53:22:aa:bb:cc\r\n    Network type           : Infrastructure\r\n";
        Assert.Equal("Arthur Studio", WifiNetwork.FromNetsh(output));
        Assert.Null(WifiNetwork.FromNetsh("    Name : Wi-Fi\r\n    State : disconnected\r\n"));
        Assert.Null(WifiNetwork.FromNetsh(null));
    }

    [Fact]
    public void NmcliGivesTheNetworkInUse()
    {
        Assert.Equal("Oficina:5G", WifiNetwork.FromNmcli("no:Vecino\nyes:Oficina\\:5G\nno:Otro\n"));
        Assert.Null(WifiNetwork.FromNmcli("no:Vecino\n"));
    }

    [Fact]
    public void TheMacSummaryGivesTheSsid() =>
        Assert.Equal("Casa", WifiNetwork.FromSummary("<dictionary> {\n  InterfaceType : WiFi\n  SSID : Casa\n}"));
}

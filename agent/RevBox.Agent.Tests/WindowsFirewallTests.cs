using RevBox.Agent;
using Xunit;

public class WindowsFirewallTests
{
    [Fact]
    public void ScriptReplacesTheAgentsRulesWithAllowRulesForEveryNetwork()
    {
        var script = WindowsFirewall.Script(27766, @"C:\Users\me\AppData\Local\RevBox\app\RevBoxAgent.exe");
        Assert.Contains(@"delete rule name=all dir=in program=""C:\Users\me\AppData\Local\RevBox\app\RevBoxAgent.exe""", script);
        Assert.Contains(@"add rule name=""RevBox agent"" dir=in action=allow program=""C:\Users\me\AppData\Local\RevBox\app\RevBoxAgent.exe"" enable=yes profile=any", script);
        Assert.Contains(@"add rule name=""RevBox Wi-Fi 27766"" dir=in action=allow protocol=TCP localport=27766 enable=yes profile=any", script);
        Assert.DoesNotContain("action=block", script);
    }

    [Fact]
    public void OffWindowsThereIsNothingToAsk()
    {
        if (OperatingSystem.IsWindows()) return;
        Assert.Null(WindowsFirewall.Allowed(27766));
    }
}

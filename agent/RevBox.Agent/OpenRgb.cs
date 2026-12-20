using System.Net.Sockets;
using System.Text;

namespace RevBox.Agent;

/// <summary>
/// RGB lights through OpenRGB (openrgb.org): its SDK server on this computer (OpenRGB › SDK Server › Start Server, port
/// 6742) loads the profiles you saved in OpenRGB, so a shortcut (builtin:openrgb, the profile's name) or a rule can put
/// the keyboard, mouse and LED strips into a scene. Only 127.0.0.1 is asked; nothing leaves the computer.
/// </summary>
public static class OpenRgb
{
    public const int DefaultPort = 6742;
    private const uint ProtocolVersion = 3;
    private const uint RequestProtocolVersion = 40, SetClientName = 50, RequestProfileList = 150, RequestLoadProfile = 152;
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    /// <summary>Tests point it at their own server.</summary>
    internal static int Port = DefaultPort;

    /// <summary>Loads the OpenRGB profile with that name. Null when done, else why not.</summary>
    public static string? LoadProfile(string name)
    {
        if (name.Length is 0 or > 200 || name.Any(char.IsControl)) return "Give the name of an OpenRGB profile";
        try
        {
            using var client = Connect();
            var profiles = Profiles(client);
            var match = profiles.FirstOrDefault(p => p.Equals(name, StringComparison.OrdinalIgnoreCase));
            if (match is null) return profiles.Count == 0
                ? "OpenRGB has no saved profiles: save one in OpenRGB first"
                : $"OpenRGB has no profile named \"{name}\" (it has: {string.Join(", ", profiles.Take(10))})";
            Send(client.GetStream(), RequestLoadProfile, CString(match));
            return null;
        }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException or InvalidDataException)
        {
            return "OpenRGB does not answer: open OpenRGB and start its SDK server (SDK Server › Start Server)";
        }
    }

    /// <summary>The names of the profiles saved in OpenRGB (the settings page lists them), or null when it does not answer.</summary>
    public static IReadOnlyList<string>? ListProfiles()
    {
        try { using var s = Connect(); return Profiles(s); }
        catch (Exception ex) when (ex is SocketException or IOException or TimeoutException or InvalidDataException) { return null; }
    }

    private static TcpClient Connect()
    {
        var client = new TcpClient { ReceiveTimeout = (int)Timeout.TotalMilliseconds, SendTimeout = (int)Timeout.TotalMilliseconds };
        try
        {
            if (!client.ConnectAsync("127.0.0.1", Port).Wait(Timeout)) throw new TimeoutException();
        }
        catch (AggregateException ex) when (ex.InnerException is SocketException refused) { client.Dispose(); throw refused; }
        catch (TimeoutException) { client.Dispose(); throw; }
        var s = client.GetStream();
        Send(s, SetClientName, CString("RevBox"));
        Send(s, RequestProtocolVersion, BitConverter.GetBytes(ProtocolVersion));
        Read(s, RequestProtocolVersion); // the server's version; profiles work from version 2 on, older servers just answer
        return client;
    }

    private static List<string> Profiles(TcpClient client)
    {
        var s = client.GetStream();
        Send(s, RequestProfileList, []);
        var data = Read(s, RequestProfileList);
        // data_size (u32), count (u16), then for each: length (u16) and the name with its closing 0
        var names = new List<string>();
        if (data.Length < 6) return names;
        var count = BitConverter.ToUInt16(data, 4);
        var at = 6;
        for (var i = 0; i < count && at + 2 <= data.Length; i++)
        {
            var len = BitConverter.ToUInt16(data, at);
            at += 2;
            if (len == 0 || at + len > data.Length) throw new InvalidDataException();
            names.Add(Encoding.UTF8.GetString(data, at, len).TrimEnd('\0'));
            at += len;
        }
        return names;
    }

    private static byte[] CString(string text) => [.. Encoding.UTF8.GetBytes(text), 0];

    private static void Send(NetworkStream s, uint id, byte[] body)
    {
        var head = new byte[16];
        "ORGB"u8.CopyTo(head);
        BitConverter.GetBytes(0u).CopyTo(head, 4);
        BitConverter.GetBytes(id).CopyTo(head, 8);
        BitConverter.GetBytes((uint)body.Length).CopyTo(head, 12);
        s.Write(head);
        if (body.Length > 0) s.Write(body);
    }

    /// <summary>The body of the next packet with that id (other packets, such as device-list updates, are skipped).</summary>
    private static byte[] Read(NetworkStream s, uint id)
    {
        for (var tries = 0; tries < 8; tries++)
        {
            var head = Exactly(s, 16);
            if (head[0] != 'O' || head[1] != 'R' || head[2] != 'G' || head[3] != 'B') throw new InvalidDataException();
            var got = BitConverter.ToUInt32(head, 8);
            var size = BitConverter.ToUInt32(head, 12);
            if (size > 1 << 20) throw new InvalidDataException();
            var body = Exactly(s, (int)size);
            if (got == id) return body;
        }
        throw new InvalidDataException();
    }

    private static byte[] Exactly(NetworkStream s, int n)
    {
        var buf = new byte[n];
        var at = 0;
        while (at < n)
        {
            var read = s.Read(buf, at, n - at);
            if (read == 0) throw new IOException("closed");
            at += read;
        }
        return buf;
    }
}

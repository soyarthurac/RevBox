using System.Text.RegularExpressions;

namespace RevBox.Agent;

/// <summary>
/// Microsoft To Do for the To Do widget (off by default). The client ID is the "Application (client) ID" of an app the
/// user registers in Microsoft Entra (docs/MSTODO.md): it is not a secret, it only names that app to Microsoft. The
/// sign-in itself (a refresh token) is kept in a file of its own next to the settings, never in them, and never reaches
/// the phone, the settings page or the log.
/// </summary>
public sealed partial class MsTodoConfig
{
    public bool Enabled { get; set; }
    /// <summary>The Application (client) ID of the user's own app registration: a GUID.</summary>
    public string? ClientId { get; set; }
    /// <summary>Outlook through the same sign-in: the inbox's unread count and the calendar (Mail.Read, Calendars.Read). Off by default.</summary>
    public bool Outlook { get; set; }
    /// <summary>Teams presence for the Teams widget (Presence.Read). Off by default.</summary>
    public bool Presence { get; set; }
    /// <summary>Let the My day widget change the Teams status (Presence.ReadWrite). Off by default; needs <see cref="Presence"/>.</summary>
    public bool PresenceWrite { get; set; }
    /// <summary>Let the My day widget send "I'm running late" to a meeting's organizer (Mail.Send). Off by default; needs <see cref="Outlook"/>.</summary>
    public bool MailSend { get; set; }

    [GeneratedRegex("^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$", RegexOptions.CultureInvariant)]
    private static partial Regex ClientIdShape();

    internal static bool ValidClientId(string? id) => id is not null && ClientIdShape().IsMatch(id);

    /// <summary>Trimmed and lower case, with an empty client ID as none.</summary>
    internal static MsTodoConfig Normalized(MsTodoConfig? c)
    {
        c ??= new();
        c.ClientId = string.IsNullOrWhiteSpace(c.ClientId) ? null : c.ClientId.Trim().ToLowerInvariant();
        return c;
    }
}

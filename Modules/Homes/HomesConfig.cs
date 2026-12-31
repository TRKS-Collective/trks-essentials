using TrksCore.Api;

namespace TrksEssentials.Modules.Homes;

public class HomesConfig
{
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Privilege needed for the home commands. "chat" is granted to every player by default.</summary>
    [SettingPrivilege]
    public string RequiredPrivilege { get; set; } = "chat";

    /// <summary>How many homes a player can save. 0 means no limit.</summary>
    [SettingRange(0)]
    public int MaxHomes { get; set; } = 0;

    /// <summary>Seconds a player has to wait between two uses of /home. 0 disables the cooldown.</summary>
    [SettingRange(0)]
    public int CooldownSeconds { get; set; } = 0;
}

using TrksCore.Api;

namespace TrksEssentials.Modules.NameColors;

public class NameColorsConfig
{
    [NeedsRestart]
    public bool Enabled { get; set; } = true;

    /// <summary>Privilege needed for /namecolor. "chat" is granted to every player by default. Everybody has a color without it.</summary>
    [SettingPrivilege]
    public string RequiredPrivilege { get; set; } = "chat";
}

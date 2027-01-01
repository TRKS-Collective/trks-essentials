using TrksCore.Api;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Stacks;

/// <summary>
/// The texts of this module start with "stacks-" in the language files. The messages between server and client leave that out, because
/// players who still have TRKS Stacks 0.3.0 know the same texts without it.
/// </summary>
public static class StacksText
{
    private const string Prefix = "stacks-";

    /// <summary>For the server, in the language of a player or of the console.</summary>
    public static string In(string language, string key, params object[] args) => PlayerText.In(language, Prefix + key, args);

    /// <summary>In the language of this game or server.</summary>
    public static string Local(string key, params object[] args) => Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{Prefix}{key}", args);
}

using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Shared;

/// <summary>Texts from assets/trksessentials/lang in the language of each player.</summary>
public static class PlayerText
{
    public static string Translate(this IServerPlayer player, string key, params object[] args)
        => Lang.GetL(player.LanguageCode, $"{TrksEssentialsModSystem.LangDomain}:{key}", args);

    public static void Tell(this IServerPlayer player, string key, params object[] args)
        => player.SendMessage(GlobalConstants.GeneralChatGroup, player.Translate(key, args), EnumChatType.Notification);
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;
using TrksEssentials.Modules;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Shared;

/// <summary>
/// "/help essentials" lists all commands of this mod in the colours of the TRKS chat message, in the language of the player.
/// /essentials shows the same list, in case another mod or a new game version changes /help.
/// </summary>
public class CommandHelp
{
    /// <summary>Name of the own command, and the word behind /help.</summary>
    public const string Command = Topic;

    private const string Topic = "essentials";

    // Colours of the TRKS logo.
    private const string Orange = "ff9d1c", Violet = "8b3ff0", Cyan = "22c8ff";

    private readonly ICoreServerAPI api;
    private readonly IReadOnlyList<IEssentialsModule> modules;
    private readonly string version;

    public CommandHelp(ICoreServerAPI api, IReadOnlyList<IEssentialsModule> modules, string version)
    {
        this.api = api;
        this.modules = modules;
        this.version = version;
    }

    /// <summary>Call it after the modules have registered their commands.</summary>
    public void Start(ILogger logger)
    {
        if (api.ChatCommands.Get(Topic) == null)
        {
            api.ChatCommands.Create(Topic)
                .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:help-description"))
                .RequiresPrivilege(Privilege.chat)
                .HandleWith(args => TextCommandResult.Success(Describe(args)));
        }

        // The game has no way to add a topic to /help, so its handler gets a small one in front that only takes this topic.
        var help = api.ChatCommands.Get("help");
        if (help == null || AccessTools.Field(help.GetType(), "handler")?.GetValue(help) is not OnCommandDelegate original)
        {
            logger.Warning("\"/help {0}\" is not available in this game version, use /{0} instead.", Topic);
            return;
        }
        help.HandleWith(args => (args[0] as string)?.ToLowerInvariant() == Topic ? TextCommandResult.Success(Describe(args)) : original(args));
    }

    private string Describe(TextCommandCallingArgs args)
    {
        string language = (args.Caller.Player as IServerPlayer)?.LanguageCode ?? Lang.CurrentLocale;
        string Text(string key) => Lang.GetL(language, $"{TrksEssentialsModSystem.LangDomain}:{key}");

        var text = new StringBuilder($"{Colored(Orange, "<strong>TRKS Essentials</strong>")}{Colored(Cyan, " v" + version)}");
        foreach (var module in modules)
        {
            foreach (string command in module.Commands.Where(command => api.ChatCommands.Get(command)?.IsAvailableTo(args.Caller) == true))
            {
                // The game drops a space that stands alone between two tags, so spaces are inside of one.
                // The syntax is saved without braces, because they have a meaning in language files.
                string syntax = string.Concat(Text($"syntax-{command}").Split(' ', System.StringSplitOptions.RemoveEmptyEntries).Select(word => $" {{{word}}}"));
                text.Append($"\r\n{Colored(Violet, "<strong>»</strong>")}{Colored(Orange, $"<strong> /{command}</strong>")}")
                    .Append(syntax == "" ? "" : Colored(Cyan, syntax + " "))
                    .Append($" {Text($"help-{command}")}");
            }
        }
        return text.Append("\r\n").Append(Colored(Orange, Text("help-keys"))).ToString();
    }

    private static string Colored(string color, string text) => $"<font color=\"#{color}\">{text}</font>";
}

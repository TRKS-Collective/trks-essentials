using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TrksCore.Api;
using HarmonyLib;
using Vintagestory.API.Common;
using Vintagestory.API.Server;
using Vintagestory.Common;

namespace TrksEssentials.ChatCompletion;

/// <summary>Knows the possible words for all commands of the game and of other mods. Reads them from how the commands were registered.</summary>
public static class CommandTree
{
    private static readonly string[] Colors = ["red", "orange", "yellow", "green", "blue", "purple", "pink", "brown", "white", "gray", "black"];

    // The mod API shows the arguments of a command only as text.
    private static readonly FieldInfo? ParsersField = AccessTools.Field(typeof(ChatCommandImpl), "_parsers");

    /// <summary>All commands the caller may use, with their prefix.</summary>
    public static IEnumerable<Suggestion> SuggestCommands(ICoreAPI api, Caller caller, string prefix)
        => api.ChatCommands
            .Where(entry => MayUse(entry.Value, caller))
            .OrderBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new Suggestion(prefix + entry.Key));

    /// <param name="words">The command without prefix and its finished arguments.</param>
    /// <param name="typed">The beginning of the next word.</param>
    public static IEnumerable<Suggestion> SuggestArguments(ICoreAPI api, Caller caller, string[] words, string typed)
    {
        var command = api.ChatCommands.Get(words[0]);
        int next = 1;
        while (command != null)
        {
            // The game reads the arguments of a command before its subcommand, for example /player Name role.
            var arguments = Arguments(command);
            for (int i = 0; i < arguments.Length; i++)
            {
                // The game reads some arguments later. They count as "all the rest", but each of them is one word.
                bool takesRest = arguments[i].ArgCount < 0 && arguments[i] is not UnparsedArg;
                int count = Math.Max(arguments[i].ArgCount, 1);
                if (!takesRest && next + count <= words.Length)
                {
                    next += count;
                    continue;
                }

                if (!MayUse(command, caller)) return [];
                var values = Values(api, caller, arguments[i], typed);
                if (arguments[i].IsMandatoryArg && arguments[i] is not UnparsedArg) return values;

                // This one can be left out, so the word could already be the next one, as in /gamemode creative.
                if (i + 1 < arguments.Length) values = values.Concat(Values(api, caller, arguments[i + 1], typed));
                return values.Concat(Subcommands(command, caller)).DistinctBy(suggestion => suggestion.Value);
            }

            if (next == words.Length) return Subcommands(command, caller);
            command = command.AllSubcommands.GetValueOrDefault(words[next++]);
        }
        return [];
    }

    private static bool MayUse(IChatCommand command, Caller caller)
    {
        // Commands of the player's own game often need no privilege at all.
        if (command is ChatCommandImpl { AnyPrivilegeSet: false }) return true;
        return command.IsAvailableTo(caller);
    }

    private static IEnumerable<Suggestion> Subcommands(IChatCommand command, Caller caller)
        => command.AllSubcommands
            .Where(entry => MayUse(entry.Value, caller))
            .OrderBy(entry => entry.Key, StringComparer.OrdinalIgnoreCase)
            .Select(entry => new Suggestion(entry.Key));

    private static ICommandArgumentParser[] Arguments(IChatCommand command)
        => command is ChatCommandImpl && ParsersField?.GetValue(command) is ICommandArgumentParser[] arguments ? arguments : [];

    private static IEnumerable<Suggestion> Values(ICoreAPI api, Caller caller, ICommandArgumentParser argument, string typed)
    {
        string name = argument.ArgumentName ?? "";
        switch (argument)
        {
            // Their range is only the smallest and the largest number.
            case IntArgParser or LongArgParser or FloatArgParser or DoubleArgParser or PositionArgumentParserBase:
                return [];
            case BoolArgParser:
                return Words(["true", "false"]);
            case ColorArgParser:
                return Words(Colors);
            case PlayersArgParser or EntitiesArgParser:
                return OnlinePlayers(api);
            // There are thousands of them, so only search with a few letters.
            case CollectibleArgParser:
                return typed.Length < 3 ? [] : Codes(argument.GetValidRange(new CmdArgs(typed + "*")), typed);
            case EntityTypeArgParser:
                return Codes(argument.GetValidRange(new CmdArgs()), typed);
        }

        if (name.StartsWith("command", StringComparison.OrdinalIgnoreCase)) return SuggestCommands(api, caller, "");
        if (name.Contains("player", StringComparison.OrdinalIgnoreCase)) return OnlinePlayers(api);
        if (name.StartsWith("group", StringComparison.OrdinalIgnoreCase) && api is ICoreServerAPI server && caller.Player is IServerPlayer player)
        {
            return Words(PlayerGroups.Of(server, player).Select(group => group.Name));
        }

        // Some ranges end with an explanation such as "or any other name".
        return Words((argument.GetValidRange(new CmdArgs(typed)) ?? []).Where(value => !string.IsNullOrEmpty(value) && !value.Contains(' ')));
    }

    // The game leaves out its own domain, but players may type it.
    private static IEnumerable<Suggestion> Codes(string[]? codes, string typed)
        => Words((codes ?? []).Select(code => typed.StartsWith("game:") && !code.Contains(':') ? "game:" + code : code));

    private static IEnumerable<Suggestion> OnlinePlayers(ICoreAPI api)
        => Words(api.World.AllOnlinePlayers.Where(player => player.PlayerName != null).Select(player => player.PlayerName));

    private static IEnumerable<Suggestion> Words(IEnumerable<string> values)
        => values.Distinct().Order(StringComparer.OrdinalIgnoreCase).Select(value => new Suggestion(value));
}

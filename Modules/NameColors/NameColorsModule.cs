using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using TrksCore.Api;
using TrksEssentials.ChatCompletion;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.NameColors;

/// <summary>Every player has a color for the name in the chat. It comes from the player UID, so it is always the same, and /namecolor changes it.</summary>
public sealed partial class NameColorsModule : IEssentialsModule
{
    private const string Command = "namecolor", Reset = "reset", StorageKey = "trks:name-color";

    // Below this the name is hard to read on the dark chat.
    private const double MinBrightness = 0.35;

    // The order decides who gets which color, so new ones would change the colors of everybody.
    private static readonly (string Name, string Hex)[] Palette =
    [
        ("red", "#ff6b6b"), ("orange", "#ff9d4a"), ("gold", "#ffc83d"), ("yellow", "#f5e663"), ("lime", "#b8e04a"), ("green", "#6fd67a"),
        ("mint", "#5fe0b7"), ("cyan", "#4fd8ee"), ("blue", "#74a9ff"), ("violet", "#b594ff"), ("magenta", "#e58cf5"), ("pink", "#ff94bf")
    ];

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly NameColorsConfig config;

    public NameColorsModule(ICoreServerAPI api, ModCommands commands, NameColorsConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Name colours";
    public bool Enabled => config.Enabled;
    public string[] Commands => [Command];

    public void Start()
    {
        commands.Add(Command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{Command}-description"))
            .RequiresPrivilege(config.RequiredPrivilege)
            .RequiresPlayer()
            .WithArgs(api.ChatCommands.Parsers.OptionalWord("color"))
            .HandleWith(OnCommand);
        ChatNames.AddNameColor(api, (player, _) => ColorOf(player));
        DebugCommand.Add(api, PlayerText.Texts, "names", "debug-names", ShowSamples);
    }

    public void OnSettingsChanged() => commands.Get(Command)?.RequiresPrivilege(config.RequiredPrivilege);

    public void Dispose()
    {
    }

    public IEnumerable<Suggestion> Suggest(IServerPlayer player, string command, string[] arguments)
        => arguments.Length == 0 ? Palette.Select(color => new Suggestion(color.Name, color.Hex)).Append(new(Reset)) : [];

    private static string ColorOf(IServerPlayer player) => player.GetModData<string?>(StorageKey, null) ?? DefaultOf(player);

    private static string DefaultOf(IServerPlayer player)
    {
        // string.GetHashCode is different after every restart.
        uint hash = 2166136261;
        foreach (char letter in player.PlayerUID) hash = (hash ^ letter) * 16777619;
        return Palette[hash % Palette.Length].Hex;
    }

    private static TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        if (args[0] is not string word) return Success("namecolor-now", string.Join(", ", Palette.Select(color => Colored(color.Hex, color.Name))));

        if (word.Equals(Reset, StringComparison.OrdinalIgnoreCase))
        {
            player.RemoveModdata(StorageKey);
            return Success("namecolor-reset");
        }

        string? hex = Palette.FirstOrDefault(color => color.Name.Equals(word, StringComparison.OrdinalIgnoreCase)).Hex;
        if (hex == null)
        {
            if (!IsHex().IsMatch(word)) return TextCommandResult.Error(player.Translate("namecolor-unknown", string.Join(", ", Palette.Select(color => color.Name))), "namecolor-unknown");
            hex = "#" + word.TrimStart('#').ToLowerInvariant();
            if (Brightness(hex) < MinBrightness) return TextCommandResult.Error(player.Translate("namecolor-dark"), "namecolor-dark");
        }
        player.SetModData(StorageKey, hex);
        return Success("namecolor-set");

        TextCommandResult Success(string key, params object[] more)
        {
            string text = player.Translate(key, [Colored(ColorOf(player), $"<strong>{player.PlayerName}</strong>"), .. more]);
            return TextCommandResult.Success(HasGameColor(player) ? $"{text}\n{player.Translate("namecolor-game")}" : text);
        }
    }

    /// <summary>The game has its own colors for its team and supporters. Those stay.</summary>
    private static bool HasGameColor(IServerPlayer player)
        => player.HasPrivilege("staffentitlement") || player.Entitlements.Count > 0 && GlobalConstants.playerColorByEntitlement.ContainsKey(player.Entitlements[0].Code);

    private static double Brightness(string hex)
    {
        double Part(int at) => int.Parse(hex.AsSpan(at, 2), NumberStyles.HexNumber) / 255.0;
        return 0.299 * Part(1) + 0.587 * Part(3) + 0.114 * Part(5);
    }

    private (bool Success, string Text) ShowSamples(IServerPlayer? player, string language)
    {
        var receivers = DebugCommand.Receivers(api, player);
        if (receivers.Count == 0) return (false, PlayerText.In(language, "debug-needs-player"));
        foreach (var receiver in receivers)
        {
            var lines = Palette.Select(color => ChatNames.Sample("Alva", color.Name, color.Hex));
            receiver.SendMessage(GlobalConstants.GeneralChatGroup, DebugCommand.Mark + "\r\n" + string.Join("\r\n", lines), EnumChatType.Notification);
        }
        return (true, PlayerText.In(language, "debug-names-done"));
    }

    private static string Colored(string hex, string text) => $"<font color=\"{hex}\">{text}</font>";

    [GeneratedRegex("^#?[0-9a-fA-F]{6}$")]
    private static partial Regex IsHex();
}

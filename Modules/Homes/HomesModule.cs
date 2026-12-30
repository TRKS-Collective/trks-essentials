using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TrksEssentials.Shared;
using TrksEssentials.Shared.ChatCompletion;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.MathTools;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Homes;

/// <summary>/sethome, /home, /delhome and /listhome: places that every player saves for themselves.</summary>
public sealed partial class HomesModule : IEssentialsModule
{
    private const string StorageKey = "trks:homes";
    private const string GeneratedName = "home";

    // Only used if the saved place is no longer safe, for example because something was built there.
    private const int SafeSearchRadius = 8;

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly HomesConfig config;
    private readonly SafeTeleport teleport;
    private readonly Dictionary<string, long> lastUseMs = new();

    public HomesModule(ICoreServerAPI api, ModCommands commands, HomesConfig config, SafeTeleport teleport)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
        this.teleport = teleport;
    }

    public string Name => "Homes";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["sethome", "home", "delhome", "listhome"];

    public void Start()
    {
        var parsers = api.ChatCommands.Parsers;
        Register("sethome", OnSet).WithArgs(parsers.OptionalWord("name"));
        Register("home", OnGo).WithArgs(parsers.OptionalWord("name"));
        Register("delhome", OnDelete).WithArgs(parsers.Word("name"));
        Register("listhome", OnList);
    }

    public void OnSettingsChanged()
    {
        foreach (string command in Commands) commands.Get(command)?.RequiresPrivilege(config.RequiredPrivilege);
    }

    public void Dispose()
    {
    }

    public IEnumerable<Suggestion> Suggest(IServerPlayer player, string command, string[] arguments)
        => command is "home" or "delhome" && arguments.Length == 0
            ? Load(player).OrderBy(home => home.Name, StringComparer.OrdinalIgnoreCase).Select(home => new Suggestion(home.Name))
            : [];

    private IChatCommand Register(string command, OnCommandDelegate handler)
        => commands.Add(command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{command}-description"))
            .RequiresPrivilege(config.RequiredPrivilege)
            .RequiresPlayer()
            .HandleWith(handler);

    private TextCommandResult OnSet(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        var homes = Load(player);

        if (!player.Entity.Alive) return Fail(player, "home-dead");
        if (player.Entity.Pos.Dimension != 0) return Fail(player, "home-dimension");
        if (config.MaxHomes > 0 && homes.Count >= config.MaxHomes) return Fail(player, "home-limit", config.MaxHomes);

        string name = args[0] as string ?? NextFreeName(homes);
        if (!ValidName().IsMatch(name)) return Fail(player, "home-badname");
        if (Find(homes, name) is { } existing) return Fail(player, "home-exists", existing.Name);

        var pos = player.Entity.Pos;
        homes.Add(new Home { Name = name, X = pos.X, Y = pos.Y, Z = pos.Z });
        Save(player, homes);
        return Success(player, "home-set", name);
    }

    private TextCommandResult OnGo(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!;
        var homes = Load(player);

        if (!player.Entity.Alive) return Fail(player, "home-dead");
        if (player.Entity.Pos.Dimension != 0) return Fail(player, "home-dimension");
        if (homes.Count == 0) return Fail(player, "home-none");

        Home? home;
        if (args[0] is string name)
        {
            home = Find(homes, name);
            if (home == null) return Fail(player, "home-unknown", NameList(homes));
        }
        else
        {
            if (homes.Count > 1) return Fail(player, "home-which", NameList(homes));
            home = homes[0];
        }

        int wait = RemainingCooldownSeconds(player);
        if (wait > 0) return Fail(player, "home-cooldown", wait);

        teleport.Start(player, new Vec3d(home.X, home.Y, home.Z), SafeSearchRadius, result =>
        {
            if (result == TeleportResult.NoSafePlace)
            {
                player.Tell("home-unsafe", home.Name);
                return;
            }
            lastUseMs[player.PlayerUID] = api.World.ElapsedMilliseconds;
            player.Tell(result == TeleportResult.Exact ? "home-go" : "home-go-near", home.Name);
        });
        return TextCommandResult.Success();
    }

    private TextCommandResult OnDelete(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!;
        var homes = Load(player);

        if (homes.Count == 0) return Fail(player, "home-none");
        var home = Find(homes, (string)args[0]);
        if (home == null) return Fail(player, "home-unknown", NameList(homes));

        homes.Remove(home);
        Save(player, homes);
        return Success(player, "home-deleted", home.Name);
    }

    private TextCommandResult OnList(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!;
        var homes = Load(player);
        return homes.Count == 0 ? Fail(player, "home-none") : Success(player, "home-list", homes.Count, NameList(homes));
    }

    private static string NextFreeName(List<Home> homes)
        => Enumerable.Range(1, homes.Count + 1).Select(number => GeneratedName + number).First(name => Find(homes, name) == null);

    private static Home? Find(List<Home> homes, string name)
        => homes.Find(home => home.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

    private static string NameList(List<Home> homes)
        => string.Join(", ", homes.Select(home => home.Name).Order(StringComparer.OrdinalIgnoreCase));

    private static List<Home> Load(IServerPlayer player) => player.GetModData<List<Home>?>(StorageKey, null) ?? new();

    private static void Save(IServerPlayer player, List<Home> homes) => player.SetModData(StorageKey, homes);

    private int RemainingCooldownSeconds(IServerPlayer player)
    {
        if (config.CooldownSeconds <= 0 || !lastUseMs.TryGetValue(player.PlayerUID, out long last)) return 0;
        long remainingMs = last + config.CooldownSeconds * 1000L - api.World.ElapsedMilliseconds;
        return remainingMs <= 0 ? 0 : (int)Math.Ceiling(remainingMs / 1000.0);
    }

    private static TextCommandResult Success(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Success(player.Translate(key, args));

    private static TextCommandResult Fail(IServerPlayer player, string key, params object[] args)
        => TextCommandResult.Error(player.Translate(key, args), key);

    [GeneratedRegex(@"^[\p{L}\p{N}_-]{1,32}$")]
    private static partial Regex ValidName();
}

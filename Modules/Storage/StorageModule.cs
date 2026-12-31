using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using TrksEssentials.ChatCompletion;
using TrksEssentials.Modules.Sort;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Storage;

/// <summary>Moves all items between an open container and the bags, by command or by the buttons of players who installed the mod. The hotbar stays as it is.</summary>
public sealed class StorageModule : IEssentialsModule
{
    private const string TakeCommand = "takeall", StoreCommand = "storeall", Same = "same";

    // This only stops clients that send requests without end.
    private const int MinIntervalMs = 200;

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly StorageConfig config;
    private readonly Dictionary<string, long> lastUseMs = new();

    public StorageModule(ICoreServerAPI api, ModCommands commands, StorageConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Take and store";
    public bool Enabled => config.Enabled;
    public string[] Commands => [TakeCommand, StoreCommand];

    public void Start()
    {
        api.Network.RegisterChannel(StorageNetwork.ChannelName)
            .RegisterMessageType<StorageRequest>()
            .SetMessageHandler<StorageRequest>(OnRequest);

        Register(TakeCommand).HandleWith(args => OnCommand(args, StorageAction.TakeAll));
        Register(StoreCommand)
            .WithArgs(api.ChatCommands.Parsers.OptionalWordRange(Same, Same))
            .HandleWith(args => OnCommand(args, args.Parsers[0].IsMissing ? StorageAction.StoreAll : StorageAction.StoreSame));
    }

    public void Dispose()
    {
    }

    public IEnumerable<Suggestion> Suggest(IServerPlayer player, string command, string[] arguments)
        => command == StoreCommand && arguments.Length == 0 ? [new(Same)] : [];

    private IChatCommand Register(string command)
        => commands.Add(command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{command}-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer();

    private void OnRequest(IServerPlayer player, StorageRequest request)
    {
        long now = api.World.ElapsedMilliseconds;
        if (lastUseMs.TryGetValue(player.PlayerUID, out long last) && now - last < MinIntervalMs) return;
        lastUseMs[player.PlayerUID] = now;

        if (!player.InventoryManager.GetInventory(request.InventoryId ?? "", out var container) || !CanUse(player, container, request.Action)) return;
        var (_, isFull) = Move(player, container, request.Action);
        if (!isFull) return;

        string key = FullText(request.Action);
        player.SendIngameError(key, player.Translate(key));
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args, StorageAction action)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        var containers = player.InventoryManager.OpenedInventories.OfType<InventoryBase>().Where(inventory => CanUse(player, inventory, action)).ToList();
        if (containers.Count == 0) return TextCommandResult.Error(player.Translate("storage-none"), "storage-none");

        int moved = 0;
        bool isFull = false;
        foreach (var container in containers)
        {
            var result = Move(player, container, action);
            moved += result.Moved;
            isFull = result.IsFull;
        }
        string text = player.Translate(action == StorageAction.TakeAll ? "storage-taken" : "storage-stored", moved);
        return TextCommandResult.Success(isFull ? $"{text} {player.Translate(FullText(action))}" : text);
    }

    private static string FullText(StorageAction action) => action == StorageAction.TakeAll ? "storage-bagsfull" : "storage-full";

    private static bool CanUse(IServerPlayer player, InventoryBase inventory, StorageAction action)
        => player.Entity.Alive && inventory is not InventoryBasePlayer && !(action == StorageAction.TakeAll ? inventory.TakeLocked : inventory.PutLocked)
            && inventory.CanPlayerModify(player, player.Entity.Pos) && InventorySorter.IsStorage(inventory);

    private (int Moved, bool IsFull) Move(IServerPlayer player, InventoryBase container, StorageAction action)
    {
        if (player.InventoryManager.GetOwnInventory(GlobalConstants.backpackInvClassName) is not InventoryBase bags) return (0, false);
        var result = action == StorageAction.TakeAll
            ? StorageMover.MoveAll(api.World, container, bags)
            : StorageMover.MoveAll(api.World, bags, container, onlySame: action == StorageAction.StoreSame);
        if (result.Moved > 0) api.Logger.Audit("{0} used {1} on {2}, {3} items moved.", player.PlayerName, action, container.InventoryID, result.Moved);
        return result;
    }
}

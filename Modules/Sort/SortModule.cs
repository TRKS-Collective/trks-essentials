using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Sort;

/// <summary>Sorts bags and containers, by /sort or by the hotkey of players who installed the mod.</summary>
public sealed class SortModule : IEssentialsModule
{
    // Sorting is quick, this only stops clients that send requests without end.
    private const int MinIntervalMs = 200;

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly SortConfig config;
    private readonly Dictionary<string, long> lastUseMs = new();

    public SortModule(ICoreServerAPI api, ModCommands commands, SortConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Sort";
    public bool Enabled => config.Enabled;
    public string[] Commands => ["sort"];

    public void Start()
    {
        api.Network.RegisterChannel(SortNetwork.ChannelName)
            .RegisterMessageType<SortRequest>()
            .SetMessageHandler<SortRequest>(OnRequest);

        commands.Add("sort")
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:sort-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(OnCommand);
    }

    public void Dispose()
    {
    }

    private void OnRequest(IServerPlayer player, SortRequest request)
    {
        if (player.InventoryManager.GetInventory(request.InventoryId ?? "", out var inventory)) TrySort(player, inventory);
    }

    /// <summary>Sorts the open containers. If none is open, sorts the bags of the player.</summary>
    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        var bags = player.InventoryManager.GetOwnInventory(GlobalConstants.backpackInvClassName) as InventoryBase;
        var containers = player.InventoryManager.OpenedInventories.OfType<InventoryBase>()
            .Where(inventory => inventory != bags && InventorySorter.CanSort(inventory))
            .ToList();

        if (containers.Count > 0)
        {
            foreach (var container in containers) TrySort(player, container, limitRate: false);
            return TextCommandResult.Success(player.Translate("sort-container"));
        }

        if (bags == null || !TrySort(player, bags, limitRate: false)) return TextCommandResult.Error(player.Translate("sort-failed"), "sort-failed");
        return TextCommandResult.Success(player.Translate("sort-bags"));
    }

    private bool TrySort(IServerPlayer player, InventoryBase inventory, bool limitRate = true)
    {
        long now = api.World.ElapsedMilliseconds;
        if (limitRate && lastUseMs.TryGetValue(player.PlayerUID, out long last) && now - last < MinIntervalMs) return false;
        lastUseMs[player.PlayerUID] = now;

        bool own = inventory == player.InventoryManager.GetOwnInventory(GlobalConstants.backpackInvClassName);
        if (!player.Entity.Alive || !(own || inventory.CanPlayerModify(player, player.Entity.Pos)) || !InventorySorter.CanSort(inventory)) return false;

        InventorySorter.Sort(api.World, inventory);
        return true;
    }
}

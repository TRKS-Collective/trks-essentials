using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.Server;

namespace TrksEssentials.Modules.Trash;

/// <summary>
/// A window for items to throw away. They are gone when the player closes it. If it ends in any other way, such as a lost connection,
/// death or a stop of the server, the player gets them back.
/// </summary>
public sealed class TrashModule : IEssentialsModule
{
    private const string Command = "trash", StorageKey = "trks:trash";

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly TrashConfig config;
    private readonly Dictionary<string, InventoryGeneric> open = new();
    private IServerNetworkChannel? channel;

    public TrashModule(ICoreServerAPI api, ModCommands commands, TrashConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Trash can";
    public bool Enabled => config.Enabled;
    public string[] Commands => [Command];

    public void Start()
    {
        channel = api.Network.RegisterChannel(TrashNetwork.ChannelName);
        foreach (var type in TrashNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<TrashOpen>((player, _) => Open(player));
        channel.SetMessageHandler<TrashEmpty>(OnEmpty);

        commands.Add(Command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{Command}-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(OnCommand);

        api.Event.PlayerNowPlaying += Restore;
        api.Event.PlayerDisconnect += GiveBack;
        api.Event.PlayerDeath += OnDeath;
    }

    public void Dispose()
    {
        api.Event.PlayerNowPlaying -= Restore;
        api.Event.PlayerDisconnect -= GiveBack;
        api.Event.PlayerDeath -= OnDeath;
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        if (!ClientMods.Has(api, player, TrksEssentialsModSystem.LangDomain)) return TextCommandResult.Error(player.Translate("trash-noclient"), "trash-noclient");
        Open(player);
        return TextCommandResult.Success();
    }

    private void Open(IServerPlayer player)
    {
        if (!player.Entity.Alive || player.WorldData.CurrentGameMode == EnumGameMode.Spectator) return;
        GiveBack(player);

        var can = TrashCan.Create(api, player);
        open[player.PlayerUID] = can;
        player.InventoryManager.OpenInventory(can);

        // Saved with the player at every change, so the items are not lost if the server crashes.
        can.SlotModified += _ => player.SetModdata(StorageKey, ToBytes(can));
        can.OnInventoryClosed += _ => GiveBack(player);
        channel!.SendPacket(new TrashState { IsOpen = true }, player);
    }

    private void OnEmpty(IServerPlayer player, TrashEmpty message)
    {
        if (!open.TryGetValue(player.PlayerUID, out var can)) return;
        foreach (var slot in can.Where(slot => !slot.Empty && (message.FullBagsToo || !TrashCan.IsFullBag(slot))))
        {
            api.Logger.Audit("{0} threw away {1}x{2}.", player.PlayerName, slot.StackSize, slot.Itemstack!.Collectible.Code);
            slot.Itemstack = null;
        }
        GiveBack(player);
    }

    private void OnDeath(IServerPlayer player, DamageSource? source)
    {
        if (!open.ContainsKey(player.PlayerUID)) return;
        GiveBack(player);
        channel!.SendPacket(new TrashState { IsOpen = false }, player);
    }

    /// <summary>Closes the trash can and gives the player everything that is still in it.</summary>
    private void GiveBack(IServerPlayer player)
    {
        // Closing the inventory ends up here again.
        if (!open.Remove(player.PlayerUID, out var can)) return;
        GiveContents(player, can);
        player.RemoveModdata(StorageKey);
        player.InventoryManager.CloseInventory(can);
    }

    /// <summary>After a crash of the server, with the trash can still open.</summary>
    private void Restore(IServerPlayer player)
    {
        if (player.GetModdata(StorageKey) is not { } data) return;
        var can = TrashCan.Create(api, player);
        can.FromTreeAttributes(TreeAttribute.CreateFromBytes(data.AsSpan()));
        can.ResolveBlocksOrItems();
        bool hadItems = !can.Empty;
        GiveContents(player, can);
        player.RemoveModdata(StorageKey);
        if (hadItems) player.Tell("trash-restored");
    }

    private void GiveContents(IServerPlayer player, InventoryBase can)
    {
        foreach (var slot in can.Where(slot => !slot.Empty))
        {
            var stack = slot.Itemstack!;
            slot.Itemstack = null;
            player.InventoryManager.TryGiveItemstack(stack);
            if (stack.StackSize > 0) api.World.SpawnItemEntity(stack, player.Entity.Pos.XYZ);
        }
    }

    private static byte[] ToBytes(InventoryBase can)
    {
        var tree = new TreeAttribute();
        can.ToTreeAttributes(tree);
        return tree.ToBytes();
    }
}

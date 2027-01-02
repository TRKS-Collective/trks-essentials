using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TrksCore.Api;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Server;
using Vintagestory.Common;
using Vintagestory.Server;

namespace TrksEssentials.Modules.Autofill;

/// <summary>
/// When a player uses up what they hold, such as the last block of a stack, the same item comes from their bags. The game itself only does
/// that for broken tools, spears, snowballs and beenades. Whoever moves or drops the item by hand keeps an empty slot.
/// </summary>
public sealed class AutofillModule : IEssentialsModule
{
    private const string Command = "autofill", StorageKey = "trks:autofill", HarmonyId = "trksessentials.autofill";
    private const int HotbarSlots = 10;

    // Harmony patches are static. In single player the client runs in the same process, but on another thread.
    [ThreadStatic] private static int movesByHand;

    private readonly ICoreServerAPI api;
    private readonly ModCommands commands;
    private readonly AutofillConfig config;
    private readonly Harmony harmony = new(HarmonyId);
    private readonly Dictionary<string, Watch> watches = new();
    private IServerNetworkChannel? channel;

    public AutofillModule(ICoreServerAPI api, ModCommands commands, AutofillConfig config)
    {
        this.api = api;
        this.commands = commands;
        this.config = config;
    }

    public string Name => "Autofill";
    public bool Enabled => config.Enabled;
    public string[] Commands => [Command];

    public void Start()
    {
        // Without these two an item that a player moves away would come back at once, so the module must not run if they are missing.
        PatchMove(AccessTools.Method(typeof(InventoryNetworkUtil), nameof(InventoryNetworkUtil.HandleClientPacket), [typeof(IPlayer), typeof(int), typeof(Packet_Client)]));
        PatchMove(AccessTools.Method(typeof(ServerPlayerInventoryManager), nameof(ServerPlayerInventoryManager.DropItem)));

        channel = api.Network.RegisterChannel(AutofillNetwork.ChannelName);
        foreach (var type in AutofillNetwork.MessageTypes) channel.RegisterMessageType(type);
        channel.SetMessageHandler<AutofillRequest>((player, request) =>
        {
            if (request.Switch) Switch(player);
            channel.SendPacket(new AutofillState { IsOn = IsOn(player) }, player);
        });

        commands.Add(Command)
            .WithDescription(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{Command}-description"))
            .RequiresPrivilege(Privilege.chat)
            .RequiresPlayer()
            .HandleWith(OnCommand);

        api.Event.PlayerNowPlaying += StartWatching;
        api.Event.PlayerDisconnect += StopWatching;
    }

    public void Dispose()
    {
        api.Event.PlayerNowPlaying -= StartWatching;
        api.Event.PlayerDisconnect -= StopWatching;
        foreach (var watch in watches.Values) watch.Stop();
        watches.Clear();
        harmony.UnpatchAll(HarmonyId);
    }

    private void PatchMove(System.Reflection.MethodInfo? method)
        => harmony.Patch(method ?? throw new MissingMethodException("This game version has no place to notice moved items."),
            prefix: new HarmonyMethod(typeof(AutofillModule), nameof(BeforeMove)), finalizer: new HarmonyMethod(typeof(AutofillModule), nameof(AfterMove)));

    private static void BeforeMove() => movesByHand++;

    private static void AfterMove() => movesByHand--;

    private static bool IsOn(IServerPlayer player) => player.GetModData(StorageKey, true);

    private static void Switch(IServerPlayer player)
    {
        if (IsOn(player)) player.SetModData(StorageKey, false);
        else player.RemoveModdata(StorageKey);
    }

    private TextCommandResult OnCommand(TextCommandCallingArgs args)
    {
        var player = (IServerPlayer)args.Caller.Player!; // guaranteed by RequiresPlayer()
        Switch(player);
        if (ClientMods.Has(api, player, TrksEssentialsModSystem.LangDomain)) channel!.SendPacket(new AutofillState { IsOn = IsOn(player) }, player);
        return TextCommandResult.Success(player.Translate(IsOn(player) ? "autofill-on" : "autofill-off"));
    }

    private void StartWatching(IServerPlayer player)
    {
        StopWatching(player);
        if (player.InventoryManager.GetHotbarInventory() is InventoryBase hotbar) watches[player.PlayerUID] = new Watch(hotbar, (slotId, used) => OnEmptied(player, hotbar, slotId, used));
    }

    private void StopWatching(IServerPlayer player)
    {
        if (watches.Remove(player.PlayerUID, out var watch)) watch.Stop();
    }

    private void OnEmptied(IServerPlayer player, InventoryBase hotbar, int slotId, ItemStack used)
    {
        if (movesByHand > 0 || slotId != player.InventoryManager.ActiveHotbarSlotNumber || !IsOn(player)) return;
        if (player.WorldData.CurrentGameMode is EnumGameMode.Creative or EnumGameMode.Spectator) return;

        // Later, because the game may still put something else there, such as the empty bowl after a meal.
        api.Event.EnqueueMainThreadTask(() => Fill(player, hotbar[slotId], used), "trksessentials-autofill");
    }

    private void Fill(IServerPlayer player, ItemSlot hand, ItemStack used)
    {
        if (!hand.Empty || player.ConnectionState != EnumClientState.Playing || player.Entity is not { Alive: true }) return;

        var source = player.InventoryManager.GetOwnInventory(GlobalConstants.backpackInvClassName)?.FirstOrDefault(slot => slot is ItemSlotBagContent { Empty: false }
            && slot.Itemstack!.Collectible == used.Collectible && slot.Itemstack.Equals(api.World, used, GlobalConstants.IgnoredStackAttributes));
        if (source == null || source.TryPutInto(api.World, hand, source.StackSize) == 0) return;
        source.MarkDirty();
        hand.MarkDirty();
    }

    /// <summary>Remembers what is in the hotbar, because the slot is already empty when the game reports a change.</summary>
    private sealed class Watch
    {
        private readonly InventoryBase hotbar;
        private readonly Action<int, ItemStack> emptied;
        private readonly ItemStack?[] last = new ItemStack?[HotbarSlots];

        public Watch(InventoryBase hotbar, Action<int, ItemStack> emptied)
        {
            this.hotbar = hotbar;
            this.emptied = emptied;
            for (int slotId = 0; slotId < HotbarSlots; slotId++) last[slotId] = hotbar[slotId].Itemstack?.Clone();
            hotbar.SlotModified += OnModified;
        }

        public void Stop() => hotbar.SlotModified -= OnModified;

        private void OnModified(int slotId)
        {
            if (slotId < 0 || slotId >= HotbarSlots) return;
            var before = last[slotId];
            var slot = hotbar[slotId];
            last[slotId] = slot.StackSize > 0 ? slot.Itemstack!.Clone() : null;
            if (last[slotId] == null && before != null) emptied(slotId, before);
        }
    }
}

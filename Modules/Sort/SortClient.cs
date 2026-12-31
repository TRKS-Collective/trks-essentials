using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Sort;

/// <summary>
/// Client part: the hotkey that sorts the inventory under the mouse pointer. It is the middle mouse button
/// unless the player picks something else in the controls settings of the game.
/// </summary>
public class SortClient
{
    private const string HotkeyCode = "trksessentials-sort";
    private const int MiddleMouse = KeyCombination.MouseStart + (int)EnumMouseButton.Middle;

    private readonly ICoreClientAPI api;
    private IClientNetworkChannel? channel;

    public SortClient(ICoreClientAPI api)
    {
        this.api = api;
    }

    /// <summary>False if the module is switched off on the server.</summary>
    public bool IsAvailable => channel is { Connected: true };

    public void Start()
    {
        channel = api.Network.RegisterChannel(SortNetwork.ChannelName).RegisterMessageType<SortRequest>();

        // First in the list, because the game itself also uses the middle mouse button. It still gets every click that is not on a sortable slot.
        if (api.Input.GetHotKeyByCode(HotkeyCode) == null)
        {
            api.Input.RegisterHotKeyFirst(HotkeyCode, Lang.Get($"{TrksEssentialsModSystem.LangDomain}:sort-hotkey"), (GlKeys)MiddleMouse, HotkeyType.InventoryHotkeys);
        }
        api.Input.SetHotKeyHandler(HotkeyCode, OnHotkey);
    }

    private bool OnHotkey(KeyCombination keys)
    {
        if (!IsAvailable || api.Input.MouseGrabbed) return false;

        // In creative mode the middle mouse button copies the stack.
        if (keys.KeyCode == MiddleMouse && api.World.Player.WorldData.CurrentGameMode == EnumGameMode.Creative) return false;

        var inventory = api.World.Player.InventoryManager.CurrentHoveredSlot?.Inventory;
        return inventory != null && Sort(inventory);
    }

    /// <summary>False if the server does not sort or the inventory cannot be sorted.</summary>
    public bool Sort(InventoryBase inventory)
    {
        if (!IsAvailable || !InventorySorter.CanSort(inventory)) return false;
        channel!.SendPacket(new SortRequest { InventoryId = inventory.InventoryID });
        return true;
    }
}

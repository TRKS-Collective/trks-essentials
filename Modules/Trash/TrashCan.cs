using System.Linq;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Trash;

/// <summary>The inventory of a trash can, the same on the server and on the client.</summary>
public static class TrashCan
{
    public const int Slots = 16, Columns = 4;

    // Above every slot of the player, so Shift+click finds it before the hotbar.
    private const float ShiftClickWeight = 20;

    public static InventoryGeneric Create(ICoreAPI api, IPlayer player)
        // Normal slots of the game refuse bags with something in them.
        => new(Slots, $"trksessentialstrash-{player.PlayerUID}", api, (_, inventory) => new ItemSlotUniversal(inventory))
        {
            OnGetSuitability = (source, _, _) => IsForTrash(player, source) ? ShiftClickWeight : 0
        };

    public static bool IsFullBag(ItemSlot slot) => slot.Itemstack?.Collectible.GetCollectibleInterface<IHeldBag>() is { } bag && !bag.IsEmpty(slot.Itemstack);

    /// <summary>
    /// Shift+click only throws away what comes from the hotbar or the bags, and never while a chest is open. There it means the chest.
    /// </summary>
    private static bool IsForTrash(IPlayer player, ItemSlot source)
        => source.Inventory is InventoryBasePlayer { ClassName: GlobalConstants.hotBarInvClassName or GlobalConstants.backpackInvClassName }
            && source is not ItemSlotBackpack
            && player.InventoryManager.OpenedInventories.All(inventory => inventory is InventoryBasePlayer || inventory.ClassName == "trksessentialstrash");
}

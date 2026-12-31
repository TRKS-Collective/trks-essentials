using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.GameContent;

namespace TrksEssentials.Modules.Sort;

/// <summary>
/// Merges and orders the stacks of an inventory. Only uses the normal slot operations of the game, so the limits of every
/// slot and the maximum stack sizes, also those of TRKS Stacks, always apply and nothing can get lost.
/// </summary>
public static class InventorySorter
{
    /// <summary>
    /// True for the bags a player wears and for plain storage like chests, vessels and bags on animals or on the ground.
    /// Everything else, such as ovens, barrels or traders, gives each slot a meaning and must stay as it is.
    /// </summary>
    public static bool CanSort(InventoryBase inventory) => !inventory.PutLocked && !inventory.TakeLocked && IsStorage(inventory);

    /// <summary>The same, but also true for storage that only allows to take something out.</summary>
    public static bool IsStorage(InventoryBase inventory)
    {
        if (inventory.ClassName == GlobalConstants.backpackInvClassName) return true;
        if (inventory is not InventoryGeneric || !SortableSlots(inventory).Any()) return false;

        if (inventory.Pos != null && inventory.Api.World.BlockAccessor.GetBlockEntity(inventory.Pos) is { } block)
        {
            return block is BlockEntityGenericTypedContainer or BlockEntityGenericContainer || inventory.All(slot => slot is ItemSlotBagContent);
        }
        return inventory.All(slot => slot is ItemSlotBagContent) || inventory.ClassName == "contents"; // storage in an entity
    }

    public static void Sort(IWorldAccessor world, InventoryBase inventory)
    {
        // Slots for special items first, so ores stay in the mining bag instead of filling up the normal slots.
        var slots = SortableSlots(inventory).OrderBy(slot => BitOperations.PopCount((uint)slot.StorageType)).ToList();
        Merge(world, slots);
        Order(slots);
    }

    /// <summary>The slots that hold any item. The four slots for the bags themselves are not part of this.</summary>
    public static IEnumerable<ItemSlot> SortableSlots(InventoryBase inventory)
        => inventory.Where(slot => slot is ItemSlotBagContent || slot.GetType() == typeof(ItemSlotSurvival) || slot.GetType() == typeof(ItemSlot));

    private static void Merge(IWorldAccessor world, List<ItemSlot> slots)
    {
        for (int target = 0; target < slots.Count; target++)
        {
            for (int source = target + 1; source < slots.Count; source++)
            {
                if (slots[target].Empty) break;
                if (slots[source].Empty || slots[source].Itemstack!.Collectible != slots[target].Itemstack!.Collectible) continue;
                if (slots[source].TryPutInto(world, slots[target], slots[source].StackSize) == 0) continue;
                slots[source].MarkDirty();
                slots[target].MarkDirty();
            }
        }
    }

    private static void Order(List<ItemSlot> slots)
    {
        for (int target = 0; target < slots.Count; target++)
        {
            // Usually the first one fits. The others are only needed if a slot does not accept every item.
            var candidates = slots.Skip(target).Where(slot => !slot.Empty).Order(StackOrder.Instance);
            foreach (var candidate in candidates)
            {
                if (candidate == slots[target]) break;
                if (!slots[target].TryFlipWith(candidate)) continue;
                slots[target].MarkDirty();
                candidate.MarkDirty();
                break;
            }
        }
    }

    /// <summary>By code, so related items are next to each other in every language, then the biggest stack first.</summary>
    private sealed class StackOrder : IComparer<ItemSlot>
    {
        public static readonly StackOrder Instance = new();

        public int Compare(ItemSlot? a, ItemSlot? b)
        {
            var first = a!.Itemstack!;
            var second = b!.Itemstack!;
            int result = string.CompareOrdinal(first.Collectible.Code.Path, second.Collectible.Code.Path);
            if (result == 0) result = string.CompareOrdinal(first.Collectible.Code.Domain, second.Collectible.Code.Domain);
            if (result == 0) result = second.StackSize.CompareTo(first.StackSize);
            if (result == 0) result = second.Collectible.GetRemainingDurability(second).CompareTo(first.Collectible.GetRemainingDurability(first));
            return result;
        }
    }
}

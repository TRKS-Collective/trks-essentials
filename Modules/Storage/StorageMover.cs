using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using TrksEssentials.Modules.Sort;
using Vintagestory.API.Common;

namespace TrksEssentials.Modules.Storage;

/// <summary>Moves everything from one storage to another. Only uses the normal slot operations of the game, so every limit applies and nothing can get lost.</summary>
public static class StorageMover
{
    /// <param name="onlySame">Leaves items behind that the target does not have yet.</param>
    /// <returns>How many items were moved, and whether some had no place.</returns>
    public static (int Moved, bool IsFull) MoveAll(IWorldAccessor world, InventoryBase from, InventoryBase to, bool onlySame = false)
    {
        // Slots for special items first, so ores go into the mining bag instead of the normal slots.
        var targets = InventorySorter.SortableSlots(to).OrderBy(slot => BitOperations.PopCount((uint)slot.StorageType)).ToList();
        var known = targets.Where(slot => !slot.Empty).Select(slot => slot.Itemstack!.Collectible).ToHashSet();

        int moved = 0;
        bool isFull = false;
        foreach (var source in InventorySorter.SortableSlots(from).ToList())
        {
            if (source.Empty || onlySame && !known.Contains(source.Itemstack!.Collectible)) continue;
            moved += Move(world, source, targets);
            isFull |= !source.Empty;
        }
        return (moved, isFull);
    }

    private static int Move(IWorldAccessor world, ItemSlot source, List<ItemSlot> targets)
    {
        int moved = 0;
        var item = source.Itemstack!.Collectible;

        // Started stacks first, then empty slots.
        var candidates = targets.Where(slot => !slot.Empty && slot.Itemstack!.Collectible == item).ToList();
        candidates.AddRange(targets.Where(slot => slot.Empty));
        foreach (var target in candidates)
        {
            if (source.Empty) break;
            int count = source.TryPutInto(world, target, source.StackSize);
            if (count == 0) continue;
            moved += count;
            target.MarkDirty();
        }
        if (moved > 0) source.MarkDirty();
        return moved;
    }
}

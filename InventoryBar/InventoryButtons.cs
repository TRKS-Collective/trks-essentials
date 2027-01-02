using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using TrksEssentials.Modules.Autofill;
using TrksEssentials.Modules.Notes;
using TrksEssentials.Modules.Sort;
using TrksEssentials.Modules.Storage;
using TrksEssentials.Modules.Trash;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.Client.NoObf;
using Vintagestory.GameContent;

namespace TrksEssentials.InventoryBar;

/// <summary>Adds a small bar with buttons to the windows of the inventory and of chests. The windows themselves stay as the game made them.</summary>
public sealed class InventoryButtons : IDisposable
{
    // The game has no event for opened windows.
    private const int CheckIntervalMs = 50;

    private const string BarKey = "trksessentials-bar", PlayerWindow = "maininventory", ContainerWindow = "single";
    private const double ButtonSize = 24, Gap = 3;

    // Bags on animals and carts. The game keeps their inventory to itself.
    private static readonly AccessTools.FieldRef<GuiDialogCreatureContents, InventoryGeneric> CreatureInventory
        = AccessTools.FieldRefAccess<GuiDialogCreatureContents, InventoryGeneric>("inv");

    private readonly ICoreClientAPI api;
    private readonly SortClient sort;
    private readonly StorageClient storage;
    private readonly TrashClient trash;
    private readonly AutofillClient autofill;
    private readonly NotesClient notes;
    private readonly Dictionary<GuiDialog, List<string>> shown = new();
    private long listener;

    public InventoryButtons(ICoreClientAPI api, SortClient sort, StorageClient storage, TrashClient trash, AutofillClient autofill, NotesClient notes)
    {
        this.api = api;
        this.sort = sort;
        this.storage = storage;
        this.trash = trash;
        this.autofill = autofill;
        this.notes = notes;
    }

    private bool IsShiftPressed => api.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftLeft] || api.Input.KeyboardKeyStateRaw[(int)GlKeys.ShiftRight];

    public void Start() => listener = api.Event.RegisterGameTickListener(_ => Update(), CheckIntervalMs);

    public void Dispose() => api.Event.UnregisterGameTickListener(listener);

    private void Update()
    {
        foreach (var closed in shown.Keys.Where(dialog => !dialog.IsOpened()).ToList()) Remove(closed);
        foreach (var dialog in api.Gui.OpenedGuis.ToList())
        {
            if (dialog is GuiDialogInventory) Show(dialog, PlayerWindow, PlayerActions().ToList());
            else if (ContainerOf(dialog) is { } container) Show(dialog, ContainerWindow, ContainerActions(container).ToList());
        }
    }

    private static InventoryBase? ContainerOf(GuiDialog dialog)
    {
        InventoryBase? inventory = dialog switch
        {
            GuiDialogBlockEntity block => block.Inventory,
            GuiDialogCreatureContents creature => CreatureInventory(creature),
            _ => null
        };
        return inventory != null && InventorySorter.IsStorage(inventory) ? inventory : null;
    }

    private IEnumerable<BarAction> PlayerActions()
    {
        // The creative inventory has its own window, and there items disappear without a trash can.
        if (api.World.Player.WorldData.CurrentGameMode == EnumGameMode.Creative) yield break;

        if (sort.IsAvailable && api.World.Player.InventoryManager.GetOwnInventory(GlobalConstants.backpackInvClassName) is InventoryBase bags)
        {
            yield return new(BarIcon.Sort, "button-sort", () => sort.Sort(bags));
        }
        if (autofill.IsAvailable) yield return new(autofill.IsOn ? BarIcon.AutofillOn : BarIcon.AutofillOff, autofill.IsOn ? "button-autofill-on" : "button-autofill-off", autofill.Switch);
        if (trash.IsAvailable) yield return new(BarIcon.Trash, "button-trash", trash.Toggle);
        yield return new(BarIcon.Notes, "button-notes", notes.Toggle);
    }

    private IEnumerable<BarAction> ContainerActions(InventoryBase container)
    {
        if (storage.IsAvailable && !container.TakeLocked) yield return new(BarIcon.TakeAll, "button-takeall", () => storage.Send(container, StorageAction.TakeAll));
        if (storage.IsAvailable && !container.PutLocked)
        {
            yield return new(BarIcon.StoreAll, "button-storeall", () => storage.Send(container, IsShiftPressed ? StorageAction.StoreSame : StorageAction.StoreAll));
        }
        if (sort.IsAvailable && InventorySorter.CanSort(container)) yield return new(BarIcon.Sort, "button-sort", () => sort.Sort(container));
    }

    /// <summary>Does nothing if the window already has a bar with the same buttons.</summary>
    private void Show(GuiDialog dialog, string window, List<BarAction> actions)
    {
        // Changing the size of the user interface throws away what was drawn, so that needs a new bar too.
        var texts = actions.ConvertAll(action => $"{action.TextKey} {RuntimeEnv.GUIScale}");
        if (shown.TryGetValue(dialog, out var before) && before.SequenceEqual(texts)) return;

        Remove(dialog);
        if (actions.Count == 0 || dialog.Composers[window] is not { } main) return;

        shown[dialog] = texts;
        var bounds = new AttachedBounds(dialog, window, Gap + actions.Count * (ButtonSize + Gap), ButtonSize + 2 * Gap);
        dialog.Composers[BarKey] = Compose(bounds, $"{BarKey}-{main.DialogName}", actions);
    }

    private void Remove(GuiDialog dialog)
    {
        if (!shown.Remove(dialog) || dialog.Composers[BarKey] is not { } bar) return;
        dialog.Composers.Remove(BarKey);
        bar.Dispose();
    }

    private GuiComposer Compose(ElementBounds bounds, string name, List<BarAction> actions)
    {
        var bar = api.Gui.CreateCompo(name, bounds).AddShadedDialogBG(ElementBounds.Fill, withTitleBar: false);
        for (int i = 0; i < actions.Count; i++)
        {
            var place = ElementBounds.Fixed(Gap + i * (ButtonSize + Gap), Gap, ButtonSize, ButtonSize);
            bar.AddInteractiveElement(new BarButton(api, place, actions[i]))
                .AddAutoSizeHoverText(Lang.Get($"{TrksEssentialsModSystem.LangDomain}:{actions[i].TextKey}"), CairoFont.WhiteSmallText(), 320, place.FlatCopy());
        }
        return bar.Compose(focusFirstElement: false);
    }
}

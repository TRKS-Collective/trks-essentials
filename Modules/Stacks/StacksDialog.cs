using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TrksCore.Internal.Ui;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.Config;

namespace TrksEssentials.Modules.Stacks;

/// <summary>Window to search and change stack sizes. Players without the permission can only look.</summary>
public class StacksDialog : UiWindow
{
    private const double Width = 520, ListHeight = StacksList.RowHeight * 8;

    private readonly StackSizeRules feature;
    private readonly Action<ChangeRequest> sendChange;
    private StacksConfig config = new();
    private string readOnlyReason = "";
    private List<(CollectibleObject Item, ItemStack Stack, string Name)>? items;
    private List<StacksRow> allRows = new();
    private string search = "";
    private string code = "";
    private string size = "";
    private (string Text, bool IsError) status = ("", false);

    public override string ToggleKeyCombinationCode { get; }

    public StacksDialog(ICoreClientAPI capi, StackSizeRules feature, Action<ChangeRequest> sendChange, string hotkeyCode) : base(capi)
    {
        this.feature = feature;
        this.sendChange = sendChange;
        ToggleKeyCombinationCode = hotkeyCode;
    }

    protected override string WindowId => "trksessentials-stacks";

    protected override string Title => Text("title");

    protected override (double Width, double Height) ContentSize => (Width, CanEdit ? ListHeight + 278 : ListHeight + 104);

    /// <summary>Takes over new settings from the server, also while the window is open.</summary>
    public void ShowSettings(StacksConfig newConfig, string newReadOnlyReason)
    {
        config = newConfig;
        bool layoutChanged = readOnlyReason != newReadOnlyReason;
        readOnlyReason = newReadOnlyReason;
        if (!IsOpened()) return;

        BuildRows();
        if (layoutChanged)
        {
            Rebuild();
            return;
        }
        Page!.Get<UiTextInput>("multiplier")?.SetValue(FormatMultiplier());
        FilterRows();
        ShowCodeInfo();
    }

    public void ShowReply(ChangeReply reply)
    {
        if (IsOpened()) ShowStatus(Text(reply.TextKey, reply.AffectedCount), !reply.Success);
    }

    public override void OnGuiOpened()
    {
        status = ("", false);
        BuildRows();
        base.OnGuiOpened();
    }

    private static string Text(string key, params object[] args) => StacksText.Local(key, args);

    protected override void Build(UiPage page)
    {
        double y = 0;
        if (CanEdit)
        {
            page.Text(0, 6, 250, Text("multiplier"));
            page.Input(Width - 255, 0, 105, FormatMultiplier(), key: "multiplier");
            page.Button(Width - 140, -1, 140, Text("apply"), OnApplyMultiplier);
            y = 42;
        }

        page.Input(0, y, Width, search, onTyped: OnSearch, key: "search", placeholder: Text("search"));
        y += 40;
        double listWidth = Width - UiScrollbar.Width - 6;
        page.Inset(0, y, listWidth, ListHeight);
        page.Add(new StacksList(capi, page.At(0, y, listWidth, ListHeight), OnRowSelected) { SelectedCode = code }, "list", isInteractive: true);
        page.Scrollbar(Width - UiScrollbar.Width, y, ListHeight, offset => List.ScrollOffset = offset, "listbar");
        y += ListHeight + 12;

        if (!CanEdit)
        {
            page.Text(0, y, Width, Text(readOnlyReason));
            return;
        }
        page.Muted(0, y, 390, Text("code"));
        page.Muted(Width - 115, y, 115, Text("size"));
        page.Input(0, y + 21, 390, code, onTyped: OnCodeChanged, key: "code");
        page.Input(Width - 115, y + 21, 115, size, onTyped: text => size = text.Trim(), key: "size");
        page.ChangingText(0, y + 58, Width, 38, "", UiLook.Current.Muted, "info");
        page.Button(0, y + 100, 250, Text("remove"), OnRemove);
        page.Button(Width - 250, y + 100, 250, Text("save"), OnSave, UiButtonKind.Primary);
        page.ChangingText(0, y + 140, Width, 42, "", key: "status");
    }

    protected override void OnBuilt(UiPage page)
    {
        Focus("search");
        FilterRows();
        ShowCodeInfo();
        ShowStatus(status.Text, status.IsError);
    }

    private bool CanEdit => readOnlyReason == "";

    private StacksList List => Page!.Get<StacksList>("list")!;

    /// <summary>Own values first, because groups appear nowhere else, then all items by name.</summary>
    private void BuildRows()
    {
        items ??= LoadItems();
        allRows = new List<StacksRow>();
        var shown = new HashSet<string>();

        foreach (var (ownCode, ownSize) in config.StackSizes)
        {
            string fullCode = string.IsNullOrWhiteSpace(ownCode) ? ownCode : new AssetLocation(ownCode.Trim()).ToString();
            shown.Add(fullCode);
            var matches = feature.FindChangeable(fullCode);
            var icon = items.Find(item => matches.Contains(item.Item));
            string name = StackSizeRules.IsGroup(fullCode) ? Text("group", fullCode, matches.Count) : icon.Name ?? fullCode;
            allRows.Add(new StacksRow(fullCode, name, icon.Stack, ownSize, true));
        }

        foreach (var (item, stack, name) in items)
        {
            string itemCode = item.Code.ToString();
            if (!shown.Contains(itemCode)) allRows.Add(new StacksRow(itemCode, name, stack, item.MaxStackSize, feature.HasOwnValue(item)));
        }
    }

    /// <summary>Everything players can find in the creative inventory, so technical block variants stay out.</summary>
    private List<(CollectibleObject, ItemStack, string)> LoadItems()
    {
        var result = new List<(CollectibleObject Item, ItemStack Stack, string Name)>();
        foreach (var item in capi.World.Collectibles)
        {
            if (item?.Code == null || feature.IsProtected(item)) continue;
            var variant = item.CreativeInventoryStacks?.FirstOrDefault()?.Stacks?.FirstOrDefault()?.ResolvedItemstack;
            if (variant == null && item.CreativeInventoryTabs is not { Length: > 0 }) continue;

            var stack = variant?.Clone() ?? new ItemStack(item);
            stack.StackSize = 1;
            string name;
            try
            {
                name = stack.GetName();
            }
            catch (Exception)
            {
                name = item.Code.ToString(); // Some items cannot name themselves without extra data.
            }
            result.Add((item, stack, name));
        }
        // Variants often share one name, so the code shows which one it is.
        var sharedNames = result.GroupBy(entry => entry.Name).Where(group => group.Count() > 1).Select(group => group.Key).ToHashSet();
        return result
            .Select(entry => sharedNames.Contains(entry.Name) ? (entry.Item, entry.Stack, $"{entry.Name} ({entry.Item.Code.Path})") : entry)
            .OrderBy(entry => entry.Item3, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    private void FilterRows()
    {
        var words = search.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List.SetRows(allRows.Where(row => words.All(row.SearchText.Contains)).ToList());
        Page!.Get<UiScrollbar>("listbar")!.SetHeights((float)List.Bounds.InnerHeight, Math.Max(1, List.TotalHeight));
    }

    private void OnSearch(string text)
    {
        if (text == search) return;
        search = text;
        Page!.Get<UiScrollbar>("listbar")!.CurrentYPosition = 0;
        FilterRows();
    }

    private void OnRowSelected(StacksRow row)
    {
        if (!CanEdit) return;
        Page!.Get<UiTextInput>("size")!.SetValue(row.Size.ToString(GlobalConstants.DefaultCultureInfo));
        Page.Get<UiTextInput>("code")!.SetValue(row.Code);
        ShowStatus("", false);
    }

    private void OnCodeChanged(string text)
    {
        code = text.Trim();
        List.SelectedCode = code;
        ShowCodeInfo();
    }

    /// <summary>Tells before saving what the entered code would change.</summary>
    private void ShowCodeInfo()
    {
        if (Page?.Get<GuiElementDynamicText>("info") is not { } info) return;
        if (code.Length == 0)
        {
            info.SetNewText(Text("info-empty"));
            return;
        }

        var matches = feature.FindChangeable(code);
        info.SetNewText(matches.Count switch
        {
            0 => Text("error-nomatch"),
            1 => Text("info-one", feature.OriginalSize(matches[0]), matches[0].MaxStackSize),
            _ => Text("info-many", matches.Count)
        });
    }

    private void ShowStatus(string text, bool isError)
    {
        status = (text, isError);
        ShowMessage(text, isError, "status");
    }

    private void OnApplyMultiplier()
    {
        string text = Page!.Get<UiTextInput>("multiplier")!.GetText().Trim().Replace(',', '.');
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double multiplier) && StackSizeRules.IsValidMultiplier(multiplier))
        {
            sendChange(new ChangeRequest { Change = StackSizeChange.SetMultiplier, Multiplier = multiplier });
        }
        else ShowStatus(Text("error-multiplier"), true);
    }

    private void OnSave()
    {
        if (code.Length == 0) ShowStatus(Text("error-code"), true);
        else if (!int.TryParse(size, out int newSize) || !StackSizeRules.IsValidSize(newSize)) ShowStatus(Text("error-size"), true);
        else sendChange(new ChangeRequest { Change = StackSizeChange.SetSize, Code = code, Size = newSize });
    }

    private void OnRemove()
    {
        if (code.Length == 0) ShowStatus(Text("error-code"), true);
        else sendChange(new ChangeRequest { Change = StackSizeChange.RemoveSize, Code = code });
    }

    private string FormatMultiplier() => config.Multiplier.ToString(CultureInfo.InvariantCulture);
}

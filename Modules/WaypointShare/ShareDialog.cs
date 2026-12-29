using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Client;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>Window to pick a waypoint and a receiver. Opens from the map and with /wp-share.</summary>
public class ShareDialog : GuiDialog
{
    private const double Width = 400;
    private const double ListHeight = RowList.RowHeight * 10;

    private sealed record Receiver(ShareTarget Target, string Name);

    private readonly Action<ShareRequest> send;
    private ShareWindow content = new();
    private List<ListRow> allRows = new();
    private string waypointId = "";
    private string search = "";

    public ShareDialog(ICoreClientAPI capi, Action<ShareRequest> send) : base(capi)
    {
        this.send = send;
    }

    public override string ToggleKeyCombinationCode => null!; // No hotkey, the map or the command opens it.

    // In front of the map.
    public override double DrawOrder => 0.2;

    public override bool PrefersUngrabbedMouse => true;

    public void Show(ShareWindow newContent)
    {
        content = newContent;
        waypointId = content.WaypointIds.Contains(content.SelectedId) ? content.SelectedId : "";
        search = "";
        allRows = BuildRows();
        Compose();
        TryOpen();
    }

    public void ShowReply(ShareReply reply)
    {
        if (IsOpened()) ShowStatus(reply.Text.Replace("&lt;", "<").Replace("&gt;", ">"), !reply.Success);
    }

    private static string Text(string key, params object[] args) => ShareClient.Text(key, args);

    private RowList List => (RowList)SingleComposer.GetElement("list");

    private List<ListRow> BuildRows()
    {
        var rows = new List<ListRow>();
        if (content.OnlineCount > 0) rows.Add(new(new Receiver(ShareTarget.Everyone, ""), Text("share-row-everyone"), content.OnlineCount.ToString()));
        rows.AddRange(content.Groups.Select(name => new ListRow(new Receiver(ShareTarget.Group, name), name, Text("share-row-group"))));
        rows.AddRange(content.Players.Select((name, i) => new ListRow(new Receiver(ShareTarget.Player, name), name, Text(i < content.OnlineCount ? "share-row-online" : "share-row-offline"))));
        return rows;
    }

    private void Compose()
    {
        double y = GuiStyle.TitleBarHeight + 8;
        ElementBounds Row(double x, double width, double height) => ElementBounds.Fixed(x, y, width, height);

        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        var window = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);
        var normal = CairoFont.WhiteSmallText();

        string[] ids = ["", .. content.WaypointIds];
        string[] titles = [Text("share-allwaypoints", content.WaypointIds.Count), .. content.WaypointTitles];

        SingleComposer?.Dispose();
        var composer = capi.Gui.CreateCompo("trksessentials-sharewindow", window)
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(Text("share-title"), () => TryClose())
            .BeginChildElements(background);

        composer.AddStaticText(Text("share-what"), normal, Row(0, Width, 22));
        y += 24;
        composer.AddDropDown(ids, titles, Array.IndexOf(ids, waypointId), (id, _) => OnWaypoint(id), Row(0, Width, 30), "waypoint");
        y += 42;
        composer.AddStaticText(Text("share-withwhom"), normal, Row(0, Width, 22));
        y += 24;
        composer.AddTextInput(Row(0, Width, 30), OnSearch, CairoFont.WhiteSmallishText(), "search");
        y += 38;
        var listBounds = Row(0, Width - 26, ListHeight);
        composer
            .AddInset(listBounds.FlatCopy(), 3)
            .AddInteractiveElement(new RowList(capi, listBounds, OnReceiver) { MultiSelect = true }, "list")
            .AddVerticalScrollbar(offset => List.ScrollOffset = offset, Row(Width - 20, 20, ListHeight), "scrollbar");
        y += ListHeight + 10;
        composer.AddDynamicText("", normal, Row(0, Width, 42), "status");
        y += 46;
        composer
            .AddSmallButton(Text("share-close"), TryClose, Row(0, 130, 30))
            .AddSmallButton(Text("share-send"), OnSend, Row(Width - 130, 130, 30), key: "send");

        SingleComposer = composer.EndChildElements().Compose(focusFirstElement: false);
        SingleComposer.FocusElement(SingleComposer.GetTextInput("search").TabIndex);
        SingleComposer.GetTextInput("search").SetPlaceHolderText(Text("share-search"));
        SingleComposer.GetButton("send").Enabled = false;
        FilterRows();
        if (allRows.Count == 0) ShowStatus(Text("share-nobody"), true);
    }

    private void FilterRows()
    {
        List.SetRows(allRows.Where(row => row.Label.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList());
        SingleComposer.GetScrollbar("scrollbar").SetHeights((float)List.Bounds.InnerHeight, Math.Max(1, List.TotalHeight));
    }

    private void OnSearch(string text)
    {
        if (text == search) return;
        search = text;
        SingleComposer.GetScrollbar("scrollbar").CurrentYPosition = 0;
        List.ScrollOffset = 0;
        FilterRows();
    }

    private void OnWaypoint(string id)
    {
        waypointId = id;
        ShowStatus("", false);
    }

    private void OnReceiver()
    {
        int count = List.AllSelected.Count;
        SingleComposer.GetButton("send").Enabled = count > 0;
        ShowStatus(count == 0 ? "" : count <= 3 ? Text("share-selected", string.Join(", ", List.AllSelected.Select(row => row.Label))) : Text("share-selected-count", count), false);
    }

    private bool OnSend()
    {
        send(new ShareRequest
        {
            WaypointId = waypointId,
            Receivers = List.AllSelected.Select(row => (Receiver)row.Value).Select(receiver => new ShareReceiver { Target = receiver.Target, Name = receiver.Name }).ToList()
        });
        return true;
    }

    private void ShowStatus(string text, bool isError)
    {
        var status = SingleComposer.GetDynamicText("status");
        status.Font.Color = isError ? GuiStyle.ErrorTextColor : GuiStyle.SuccessTextColor;
        status.SetNewText(text, forceRedraw: true);
    }
}

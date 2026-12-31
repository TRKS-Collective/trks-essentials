using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using TrksEssentials.MapTools;
using Vintagestory.API.Client;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>Asks only who should get something, for example a new waypoint or a note.</summary>
/// <param name="IsInFront">True if the window lies in front of a waypoint window.</param>
/// <param name="WithEveryone">Also offers everyone who is online.</param>
/// <param name="Done">Gets who was chosen and a short text for them. Both are empty if the player chose nobody.</param>
public sealed record ReceiverQuestion(string Title, string Confirm, string Cancel, bool IsInFront, bool WithEveryone, Action<List<ShareReceiver>, string> Done);

/// <summary>Window to pick a waypoint and a receiver. Opens from the map and with /wp-share. With a question it only picks the receivers.</summary>
public class ShareDialog : FrontDialog
{
    private const double Width = 400;
    private const double ListHeight = RowList.RowHeight * 10;

    private sealed record Receiver(ShareTarget Target, string Name);

    private Action<ShareRequest>? send;
    private ReceiverQuestion? question;
    private ShareWindow content = new();
    private List<ListRow> allRows = new();
    private string waypointId = "";
    private string search = "";

    public ShareDialog(ICoreClientAPI capi) : base(capi)
    {
    }

    protected override bool IsInFront => question?.IsInFront == true;

    /// <summary>To share waypoints that exist.</summary>
    public void Show(ShareWindow newContent, Action<ShareRequest> onSend)
    {
        question = null;
        send = onSend;
        Open(newContent);
    }

    /// <summary>Only asks for the receivers.</summary>
    public void Ask(ShareWindow receivers, ReceiverQuestion newQuestion)
    {
        question = newQuestion;
        Open(receivers);
    }

    private void Open(ShareWindow newContent)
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
        if (content.OnlineCount > 0 && question?.WithEveryone != false) rows.Add(new(new Receiver(ShareTarget.Everyone, ""), Text("share-row-everyone"), content.OnlineCount.ToString()));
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
            .AddDialogTitleBar(question?.Title ?? Text("share-title"), () => TryClose())
            .BeginChildElements(background);

        if (question == null)
        {
            composer.AddStaticText(Text("share-what"), normal, Row(0, Width, 22));
            y += 24;
            composer.AddDropDown(ids, titles, Array.IndexOf(ids, waypointId), (id, _) => OnWaypoint(id), Row(0, Width, 30), "waypoint");
            y += 42;
        }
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
            .AddSmallButton(question?.Cancel ?? Text("share-close"), OnClose, Row(0, 130, 30))
            .AddSmallButton(question?.Confirm ?? Text("share-send"), OnSend, Row(Width - 130, 130, 30), key: "send");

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

    private bool OnClose()
    {
        question?.Done([], "");
        return TryClose();
    }

    private bool OnSend()
    {
        var receivers = List.AllSelected.Select(row => (Receiver)row.Value).Select(receiver => new ShareReceiver { Target = receiver.Target, Name = receiver.Name }).ToList();
        if (question != null)
        {
            question.Done(receivers, receivers.Count == 1 ? List.AllSelected[0].Label : Text("share-new-count", receivers.Count));
            return TryClose();
        }
        send!(new ShareRequest { WaypointId = waypointId, Receivers = receivers });
        return true;
    }

    private void ShowStatus(string text, bool isError)
    {
        var status = SingleComposer.GetDynamicText("status");
        status.Font.Color = isError ? GuiStyle.ErrorTextColor : GuiStyle.SuccessTextColor;
        status.SetNewText(text, forceRedraw: true);
    }
}

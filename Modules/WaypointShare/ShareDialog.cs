using System;
using System.Collections.Generic;
using System.Linq;
using TrksCore.Api;
using TrksCore.Internal.Ui;
using TrksEssentials.MapTools;
using Vintagestory.API.Client;

namespace TrksEssentials.Modules.WaypointShare;

/// <summary>Asks only who should get something, for example a new waypoint or a note.</summary>
/// <param name="IsInFront">True if the window lies in front of a waypoint window.</param>
/// <param name="WithEveryone">Also offers everyone who is online.</param>
/// <param name="Done">Gets who was chosen and a short text for them. Both are empty if the player chose nobody.</param>
public sealed record ReceiverQuestion(string Title, string Confirm, string Cancel, bool IsInFront, bool WithEveryone, Action<List<ShareReceiver>, string> Done);

/// <summary>Window to pick a waypoint and a receiver. Opens from the map and with /wp-share. With a question it only picks the receivers.</summary>
public class ShareDialog(ICoreClientAPI capi) : FrontDialog(capi)
{
    private const double Width = 420, ListHeight = RowList.RowHeight * 10;

    private sealed record Receiver(ShareTarget Target, string Name);

    private Action<ShareRequest>? send;
    private ReceiverQuestion? question;
    private ShareWindow content = new();
    private List<ListRow> allRows = new();
    private string waypointId = "";
    private string search = "";

    protected override string WindowId => "trksessentials-sharewindow";

    protected override string Title => question?.Title ?? Text("share-title");

    protected override (double Width, double Height) ContentSize => (Width, ListHeight + (question == null ? 216 : 148));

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
        if (IsOpened()) Rebuild();
        else TryOpen();
    }

    public void ShowReply(ShareReply reply)
    {
        if (IsOpened()) ShowStatus(reply.Text.Replace("&lt;", "<").Replace("&gt;", ">"), !reply.Success);
    }

    private static string Text(string key, params object[] args) => ShareClient.Text(key, args);

    private RowList List => Page!.Get<RowList>("list")!;

    private List<ListRow> BuildRows()
    {
        var rows = new List<ListRow>();
        if (content.OnlineCount > 0 && question?.WithEveryone != false) rows.Add(new(new Receiver(ShareTarget.Everyone, ""), Text("share-row-everyone"), content.OnlineCount.ToString()));
        rows.AddRange(content.Groups.Select(name => new ListRow(new Receiver(ShareTarget.Group, name), name, Text("share-row-group"))));
        rows.AddRange(content.Players.Select((name, i) => new ListRow(new Receiver(ShareTarget.Player, name), name, Text(i < content.OnlineCount ? "share-row-online" : "share-row-offline"))));
        return rows;
    }

    protected override void Build(UiPage page)
    {
        double y = 0;
        if (question == null)
        {
            string[] ids = ["", .. content.WaypointIds];
            string[] titles = [Text("share-allwaypoints", content.WaypointIds.Count), .. content.WaypointTitles];
            page.Text(0, 0, Width, Text("share-what"));
            page.DropDown(0, 24, Width, ids, titles, waypointId, OnWaypoint, "waypoint");
            y = 68;
        }
        page.Text(0, y, Width, Text("share-withwhom"));
        page.Input(0, y + 24, Width, search, onTyped: OnSearch, key: "search", placeholder: Text("share-search"));
        y += 62;
        double listWidth = Width - UiScrollbar.Width - 6;
        page.Inset(0, y, listWidth, ListHeight);
        var list = page.Add(new RowList(capi, page.At(0, y, listWidth, ListHeight), OnReceiver) { MultiSelect = true }, "list", isInteractive: true);
        page.Scrollbar(Width - UiScrollbar.Width, y, ListHeight, offset => list.ScrollOffset = offset, "listbar");
        y += ListHeight + 8;
        page.ChangingText(0, y, Width, 42, "", key: "status");
        y += 46;
        page.Button(0, y, 140, question?.Cancel ?? Text("share-close"), OnClose);
        page.Button(Width - 140, y, 140, question?.Confirm ?? Text("share-send"), OnSend, UiButtonKind.Primary, "send").Enabled = false;
    }

    protected override void OnBuilt(UiPage page)
    {
        Focus("search");
        FilterRows();
        if (allRows.Count == 0) ShowStatus(Text("share-nobody"), true);
    }

    private void FilterRows()
    {
        List.SetRows(allRows.Where(row => row.Label.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList());
        Page!.Get<UiScrollbar>("listbar")!.SetHeights((float)List.Bounds.InnerHeight, Math.Max(1, List.TotalHeight));
    }

    private void OnSearch(string text)
    {
        if (text == search) return;
        search = text;
        Page!.Get<UiScrollbar>("listbar")!.CurrentYPosition = 0;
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
        Page!.Get<UiButton>("send")!.Enabled = count > 0;
        ShowStatus(count == 0 ? "" : count <= 3 ? Text("share-selected", string.Join(", ", List.AllSelected.Select(row => row.Label))) : Text("share-selected-count", count), false);
    }

    private void OnClose()
    {
        question?.Done([], "");
        TryClose();
    }

    private void OnSend()
    {
        var receivers = List.AllSelected.Select(row => (Receiver)row.Value).Select(receiver => new ShareReceiver { Target = receiver.Target, Name = receiver.Name }).ToList();
        if (question != null)
        {
            question.Done(receivers, receivers.Count == 1 ? List.AllSelected[0].Label : Text("share-new-count", receivers.Count));
            TryClose();
            return;
        }
        send!(new ShareRequest { WaypointId = waypointId, Receivers = receivers });
    }

    private void ShowStatus(string text, bool isError) => ShowMessage(text, isError, "status");
}

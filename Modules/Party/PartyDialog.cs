using System;
using System.Collections.Generic;
using System.Linq;
using TrksEssentials.Shared;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace TrksEssentials.Modules.Party;

/// <summary>The party window. It only shows what the server sends and sends back what the player clicks.</summary>
public class PartyDialog : GuiDialog
{
    private const double Width = 460;
    private const double ListHeight = RowList.RowHeight * 9;
    private const double BodyHeight = 38 + ListHeight + 52;
    private const double ButtonWidth = 146;

    private enum Tab
    {
        Members,
        Invite,
        Invitations,
        Manage
    }

    private readonly Action<PartyRequest> send;
    private PartyState state = new();
    private Tab tab;
    private string search = "";
    private string newName = "";
    private string createName = "";
    private bool askBeforeLeaving;

    public PartyDialog(ICoreClientAPI capi, Action<PartyRequest> send) : base(capi)
    {
        this.send = send;
    }

    public override string ToggleKeyCombinationCode => null!; // PartyClient handles the key, because the server has to answer first.

    public override bool PrefersUngrabbedMouse => true;

    private PartyGroup? Party => state.Groups.Find(group => group.Id == state.SelectedId);

    private bool IsOwner => Party?.OwnRank == EnumPlayerGroupMemberShip.Owner;

    private bool CanInvite => IsOwner || Party?.OwnRank == EnumPlayerGroupMemberShip.Op;

    private RowList? List => SingleComposer.GetElement("list") as RowList;

    /// <summary>Opens the window or updates it if it is already open.</summary>
    public void Show(PartyState newState)
    {
        var old = state;
        state = newState;

        if (!IsOpened())
        {
            tab = Party != null ? Tab.Members : state.Invites.Count > 0 ? Tab.Invitations : Tab.Manage;
            search = newName = createName = "";
            askBeforeLeaving = false;
            Compose();
            TryOpen();
            return;
        }

        if (HasSameLayout(old, newState))
        {
            UpdateRows();
            return;
        }

        // The question was about the old party or the old rank.
        askBeforeLeaving = false;

        // After joining or founding a party the members are the interesting part.
        if (old.SelectedId != newState.SelectedId)
        {
            newName = createName = "";
            tab = Party != null ? Tab.Members : tab;
        }
        if (!VisibleTabs().Contains(tab)) tab = VisibleTabs()[0];

        string status = SingleComposer.GetDynamicText("status").GetText();
        var color = SingleComposer.GetDynamicText("status").Font.Color;
        Compose();
        ShowStatus(status, color);
    }

    public void ShowReply(PartyReply reply)
    {
        if (IsOpened()) ShowStatus(reply.Text, reply.Success ? GuiStyle.SuccessTextColor : GuiStyle.ErrorTextColor);
    }

    public override void OnGuiClosed()
    {
        base.OnGuiClosed();
        send(new PartyRequest { Action = PartyAction.Close });
    }

    private static string Text(string key, params object[] args) => PartyClient.Text(key, args);

    private static bool HasSameLayout(PartyState a, PartyState b)
        => a.SelectedId == b.SelectedId
            && a.Invites.Count == b.Invites.Count
            && a.Groups.Select(group => (group.Id, group.Name, group.OwnRank)).SequenceEqual(b.Groups.Select(group => (group.Id, group.Name, group.OwnRank)));

    private List<Tab> VisibleTabs()
    {
        var tabs = new List<Tab>();
        if (Party != null) tabs.Add(Tab.Members);
        if (CanInvite) tabs.Add(Tab.Invite);
        tabs.Add(Tab.Invitations);
        tabs.Add(Tab.Manage);
        return tabs;
    }

    private void Compose()
    {
        var background = ElementBounds.Fill.WithFixedPadding(GuiStyle.ElementToDialogPadding);
        background.BothSizing = ElementSizing.FitToChildren;
        var window = ElementStdBounds.AutosizedMainDialog.WithAlignment(EnumDialogArea.CenterMiddle);

        SingleComposer?.Dispose();
        var composer = capi.Gui.CreateCompo("trksessentials-party", window)
            .AddShadedDialogBG(background)
            .AddDialogTitleBar(Text("party-title"), () => TryClose())
            .BeginChildElements(background);

        double y = GuiStyle.TitleBarHeight + 8;
        if (state.Groups.Count > 0)
        {
            string[] ids = state.Groups.Select(group => group.Id.ToString()).ToArray();
            string[] names = state.Groups.Select(group => group.Name).ToArray();
            composer.AddDropDown(ids, names, Array.IndexOf(ids, state.SelectedId.ToString()), (id, _) => OnParty(id), ElementBounds.Fixed(0, y, Width, 30), "party");
            y += 42;
        }

        var tabs = VisibleTabs();
        var tabItems = tabs.Select(item => new GuiTab { DataInt = (int)item, Name = TabName(item) }).ToArray();
        var tabFont = CairoFont.WhiteSmallText();
        composer.AddHorizontalTabs(tabItems, ElementBounds.Fixed(0, y, Width, 26), OnTab, tabFont, tabFont.Clone().WithColor(GuiStyle.ActiveButtonTextColor), "tabs");
        y += 36;

        if (tab == Tab.Manage) AddManageTab(composer, y);
        else AddListTab(composer, y);
        y += BodyHeight;

        composer.AddDynamicText("", CairoFont.WhiteSmallText(), ElementBounds.Fixed(0, y, Width, 42), "status");
        SingleComposer = composer.EndChildElements().Compose(focusFirstElement: false);

        SingleComposer.GetHorizontalTabs("tabs").SetValue(tabs.IndexOf(tab), callhandler: false);
        if (tab == Tab.Manage)
        {
            SingleComposer.GetTextInput("create").SetValue(createName);
            SingleComposer.GetTextInput("rename")?.SetValue(newName);
            return;
        }
        SingleComposer.GetTextInput("search").SetPlaceHolderText(Text(tab == Tab.Invite ? "party-search-online" : "party-search"));
        SingleComposer.GetTextInput("search").SetValue(search);
        UpdateRows();
    }

    private string TabName(Tab item) => item switch
    {
        Tab.Members => Text("party-tab-members"),
        Tab.Invite => Text("party-tab-invite"),
        Tab.Invitations => state.Invites.Count == 0 ? Text("party-tab-invitations") : $"{Text("party-tab-invitations")} ({state.Invites.Count})",
        _ => Text("party-tab-manage")
    };

    private void AddListTab(GuiComposer composer, double y)
    {
        composer.AddTextInput(ElementBounds.Fixed(0, y, Width, 30), OnSearch, CairoFont.WhiteSmallishText(), "search");
        y += 38;
        var listBounds = ElementBounds.Fixed(0, y, Width - 26, ListHeight);
        composer
            .AddInset(listBounds.FlatCopy(), 3)
            .AddInteractiveElement(new RowList(capi, listBounds, UpdateButtons), "list")
            .AddVerticalScrollbar(offset => List!.ScrollOffset = offset, ElementBounds.Fixed(Width - 20, y, 20, ListHeight), "scrollbar");
        y += ListHeight + 10;

        ElementBounds Button(int column) => ElementBounds.Fixed(column * (Width - ButtonWidth) / 2, y, ButtonWidth, 30);
        switch (tab)
        {
            case Tab.Members when IsOwner:
                composer
                    .AddSmallButton(Text("party-promote"), () => SendForSelected(PartyAction.Promote), Button(0), key: "promote")
                    .AddSmallButton(Text("party-demote"), () => SendForSelected(PartyAction.Demote), Button(1), key: "demote")
                    .AddSmallButton(Text("party-kick"), () => SendForSelected(PartyAction.Kick), Button(2), key: "kick");
                break;
            case Tab.Members when CanInvite:
                composer.AddSmallButton(Text("party-kick"), () => SendForSelected(PartyAction.Kick), Button(2), key: "kick");
                break;
            case Tab.Invite:
                composer.AddSmallButton(Text("party-invite"), () => SendForSelected(PartyAction.Invite), Button(2), key: "invite");
                break;
            case Tab.Invitations:
                composer
                    .AddSmallButton(Text("party-decline"), () => SendForInvitation(PartyAction.DeclineInvite), Button(0), key: "decline")
                    .AddSmallButton(Text("party-accept"), () => SendForInvitation(PartyAction.AcceptInvite), Button(2), key: "accept");
                break;
        }
    }

    private void AddManageTab(GuiComposer composer, double y)
    {
        var font = CairoFont.WhiteSmallText();
        void AddNameRow(string label, string button, string key, Action<string> onChanged, ActionConsumable onClick)
        {
            composer.AddStaticText(Text(label), font, ElementBounds.Fixed(0, y, Width, 22));
            y += 24;
            composer
                .AddTextInput(ElementBounds.Fixed(0, y, Width - ButtonWidth - 14, 30), onChanged, CairoFont.WhiteSmallishText(), key)
                .AddSmallButton(Text(button), onClick, ElementBounds.Fixed(Width - ButtonWidth, y, ButtonWidth, 30));
            y += 48;
        }

        AddNameRow("party-create-label", "party-create", "create", text => createName = text, () => Send(PartyAction.Create, createName));
        if (Party == null) return;

        if (IsOwner) AddNameRow("party-rename-label", "party-rename", "rename", text => newName = text, () => Send(PartyAction.Rename, newName));

        // Without its owner nobody could manage a group any more, so owners can only disband it here.
        string action = IsOwner ? "disband" : "leave";
        composer.AddStaticText(Text(askBeforeLeaving ? $"party-{action}-sure" : $"party-{action}-label", Party.Name), font, ElementBounds.Fixed(0, y, Width, 44));
        y += 48;
        if (askBeforeLeaving) composer.AddSmallButton(Text("party-cancel"), () => AskBeforeLeaving(false), ElementBounds.Fixed(0, y, ButtonWidth, 30));
        composer.AddSmallButton(Text($"party-{action}"),
            () => askBeforeLeaving ? Send(IsOwner ? PartyAction.Disband : PartyAction.Leave, "") : AskBeforeLeaving(true),
            ElementBounds.Fixed(Width - ButtonWidth, y, ButtonWidth, 30));
    }

    private bool AskBeforeLeaving(bool ask)
    {
        askBeforeLeaving = ask;
        Compose();
        return true;
    }

    private void UpdateRows()
    {
        if (List is not { } list) return;

        IEnumerable<ListRow> rows = tab switch
        {
            Tab.Members => state.Members.Select(member => new ListRow(member.Name, member.Name, Text(PartyTexts.MemberHint(member)))),
            Tab.Invite => state.Invitable.Select(name => new ListRow(name, name, "")),
            _ => state.Invites.Select(group => new ListRow(group.Id, group.Name, ""))
        };
        list.SetRows(rows.Where(row => row.Label.Contains(search.Trim(), StringComparison.CurrentCultureIgnoreCase)).ToList());
        SingleComposer.GetScrollbar("scrollbar").SetHeights((float)list.Bounds.InnerHeight, Math.Max(1, list.TotalHeight));
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        var selected = List?.Selected;
        var member = state.Members.Find(other => other.Name.Equals(selected?.Value));
        bool isOther = member != null && member.Name != capi.World.Player.PlayerName;

        void Enable(string key, bool enabled)
        {
            if (SingleComposer.GetButton(key) is { } button) button.Enabled = enabled;
        }

        Enable("promote", isOther && member!.Rank == EnumPlayerGroupMemberShip.Member);
        Enable("demote", isOther && member!.Rank == EnumPlayerGroupMemberShip.Op);
        Enable("kick", isOther && (IsOwner || member!.Rank == EnumPlayerGroupMemberShip.Member));
        Enable("invite", selected != null);
        Enable("accept", selected != null);
        Enable("decline", selected != null);
    }

    private void OnSearch(string text)
    {
        if (text == search) return;
        search = text;
        SingleComposer.GetScrollbar("scrollbar").CurrentYPosition = 0;
        List!.ScrollOffset = 0;
        UpdateRows();
    }

    private void OnTab(int newTab)
    {
        tab = (Tab)newTab;
        search = "";
        askBeforeLeaving = false;
        Compose();
    }

    private void OnParty(string id)
    {
        if (id != state.SelectedId.ToString()) send(new PartyRequest { Action = PartyAction.Select, GroupId = int.Parse(id) });
    }

    private bool SendForSelected(PartyAction action) => List?.Selected?.Value is not string name || Send(action, name);

    private bool SendForInvitation(PartyAction action)
    {
        if (List?.Selected?.Value is int groupId) send(new PartyRequest { Action = action, GroupId = groupId });
        return true;
    }

    private bool Send(PartyAction action, string name)
    {
        send(new PartyRequest { Action = action, GroupId = state.SelectedId, Name = name });
        return true;
    }

    private void ShowStatus(string text, double[] color)
    {
        var status = SingleComposer.GetDynamicText("status");
        status.Font.Color = color;
        status.SetNewText(text, forceRedraw: true);
    }
}

using Vintagestory.API.Common;

namespace TrksEssentials.Modules.Party;

public static class PartyTexts
{
    /// <summary>Key of the text for rank and presence, for example "Owner, online".</summary>
    public static string MemberHint(PartyMember member)
    {
        string rank = member.Rank switch
        {
            EnumPlayerGroupMemberShip.Owner => "owner",
            EnumPlayerGroupMemberShip.Op => "op",
            _ => "member"
        };
        return $"party-{rank}-{(member.Online ? "online" : "offline")}";
    }
}

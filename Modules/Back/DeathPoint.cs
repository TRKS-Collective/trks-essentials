using ProtoBuf;

namespace TrksEssentials.Modules.Back;

/// <summary>Where a player last died. Stored in the savegame, so the member numbers must not change.</summary>
[ProtoContract]
public class DeathPoint
{
    [ProtoMember(1)] public double X { get; set; }
    [ProtoMember(2)] public double Y { get; set; }
    [ProtoMember(3)] public double Z { get; set; }
    [ProtoMember(4)] public int Dimension { get; set; }
}

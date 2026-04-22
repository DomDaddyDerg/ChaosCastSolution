using ProtoBuf;

namespace ChaosCast.Network
{
    [ProtoContract]
    public class KarmaUpdatePacket
    {
        [ProtoMember(1)]
        public string PlayerName { get; set; } = string.Empty;

        [ProtoMember(2)]
        public int KarmaValue { get; set; }

        [ProtoMember(3)]
        public string TierName { get; set; } = string.Empty;

        [ProtoMember(4)]
        public string ActiveEffects { get; set; } = string.Empty;
    }
}

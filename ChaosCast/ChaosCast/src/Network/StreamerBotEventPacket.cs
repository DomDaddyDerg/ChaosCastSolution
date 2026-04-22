using ProtoBuf;

namespace ChaosCast
{
    [ProtoContract]
    public class StreamerBotEventPacket
    {
        [ProtoMember(1)]
        public string ActionId { get; set; } = string.Empty;

        [ProtoMember(2)]
        public string TargetPlayer { get; set; } = string.Empty;

        [ProtoMember(3)]
        public string TriggeringViewer { get; set; } = string.Empty;

        [ProtoMember(4)]
        public int Cost { get; set; } = 0;

        [ProtoMember(5)]
        public string ExtraData { get; set; } = string.Empty;
    }
}

using ProtoBuf;

namespace ChaosCast.Network
{
    [ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
    public class BountyUpdatePacket
    {
        /// <summary>
        /// Player name who has the bounty
        /// </summary>
        public string PlayerName { get; set; }

        /// <summary>
        /// Current bounty count
        /// </summary>
        public int BountyCount { get; set; }

        /// <summary>
        /// Threshold at which punishment triggers
        /// </summary>
        public int Threshold { get; set; }
    }
}

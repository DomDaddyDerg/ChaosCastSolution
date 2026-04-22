using ProtoBuf;

namespace ChaosCast.Network
{
    [ProtoContract(ImplicitFields = ImplicitFields.AllPublic)]
    public class EscalationUpdatePacket
    {
        /// <summary>
        /// Current meter value (0.0 - 100.0)
        /// </summary>
        public double MeterValue { get; set; }

        /// <summary>
        /// Current threshold level (0-4: Peaceful, Unease, Dread, Terror, Cataclysm)
        /// </summary>
        public int CurrentThreshold { get; set; }

        /// <summary>
        /// Threshold name for display
        /// </summary>
        public string ThresholdName { get; set; }
    }
}

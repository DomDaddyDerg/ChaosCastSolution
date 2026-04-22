using ProtoBuf;

namespace ChaosCast.Network
{
    /// <summary>
    /// Sent from client to server to trigger a hot-reload of ActionDefinitions.json.
    /// Dispatched by the node editor after saving an action.
    /// </summary>
    [ProtoContract]
    public class ReloadActionsPacket
    {
        [ProtoMember(1)]
        public string RequestedBy { get; set; } = string.Empty;
    }
}

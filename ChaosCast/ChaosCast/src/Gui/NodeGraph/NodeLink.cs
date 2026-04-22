namespace TwitchVsIntegrationProject.Gui.NodeGraph
{
    /// <summary>
    /// Represents a connection (edge) between two nodes in the graph.
    /// Links define the execution order of effects.
    /// </summary>
    public class NodeLink
    {
        /// <summary>
        /// Unique link ID within the graph (used by ImNodes for rendering).
        /// </summary>
        public int LinkId { get; set; }

        /// <summary>
        /// Source pin ID (output pin of the starting node).
        /// </summary>
        public int StartPinId { get; set; }

        /// <summary>
        /// Destination pin ID (input pin of the ending node).
        /// </summary>
        public int EndPinId { get; set; }

        public override string ToString()
        {
            return $"Link[{LinkId}] {StartPinId} → {EndPinId}";
        }
    }
}

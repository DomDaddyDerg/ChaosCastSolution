using System.Numerics;

namespace TwitchVsIntegrationProject.Gui.NodeGraph
{
    /// <summary>
    /// Optional terminal node for visual clarity (no output pin).
    /// Not required for v1 — effect chain can end at the last effect node.
    /// Useful for explicitly marking the end of an action sequence.
    /// </summary>
    public class ActionEndNode
    {
        /// <summary>
        /// Unique node ID within the graph (used by ImNodes for rendering).
        /// Typically assigned the last ID in the graph.
        /// </summary>
        public int NodeId { get; set; }

        /// <summary>
        /// ImNodes input pin ID (for incoming link from last effect).
        /// </summary>
        public int InputPinId { get; set; }

        /// <summary>
        /// Node position on the canvas (for layout persistence).
        /// End node is typically placed at the right edge of the canvas.
        /// </summary>
        public Vector2 Position { get; set; }

        /// <summary>
        /// Visual label displayed in the node title bar.
        /// </summary>
        public string DisplayName => "Action End";

        public override string ToString()
        {
            return $"EndNode[{NodeId}] InputPin:{InputPinId}";
        }
    }
}

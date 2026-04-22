using System.Numerics;

namespace TwitchVsIntegrationProject.Gui.NodeGraph
{
    /// <summary>
    /// Special entry node representing the action metadata and execution start point.
    /// Has no input pin (entry point), one output pin that connects to the first effect.
    /// </summary>
    public class ActionStartNode
    {
        /// <summary>
        /// Unique node ID within the graph (used by ImNodes for rendering).
        /// Typically assigned ID 1 (reserved for start node).
        /// </summary>
        public int NodeId { get; set; } = 1;

        /// <summary>
        /// ImNodes output pin ID (for outgoing link to first effect).
        /// Typically assigned ID 2 (reserved for start node output).
        /// </summary>
        public int OutputPinId { get; set; } = 2;

        /// <summary>
        /// Node position on the canvas (for layout persistence).
        /// Start node is typically placed at the left edge of the canvas.
        /// </summary>
        public Vector2 Position { get; set; } = new Vector2(50, 50);

        /// <summary>
        /// Visual label displayed in the node title bar.
        /// </summary>
        public string DisplayName => "Action Start";

        public override string ToString()
        {
            return $"StartNode[{NodeId}] OutputPin:{OutputPinId}";
        }
    }
}

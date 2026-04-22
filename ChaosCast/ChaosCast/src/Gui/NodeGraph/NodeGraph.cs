using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;
using ChaosCast.Config;

namespace ChaosCast.Gui.NodeGraph
{
    /// <summary>
    /// Represents the full graph state for one action — maps to a single <see cref="ActionDefinition"/>.
    /// </summary>
    public class NodeGraph
    {
        public ActionStartNode StartNode { get; set; } = new ActionStartNode();
        public ActionEndNode EndNode { get; set; } = new ActionEndNode();
        public List<EffectNode> EffectNodes { get; set; } = new();
        public List<NodeLink> Links { get; set; } = new();
        public bool GridSnap { get; set; } = false;

        [JsonIgnore]
        private int _nextId = 100;

        public int NextId() => _nextId++;

        /// <summary>
        /// Walk the link chain from StartNode and return effects in execution order.
        /// Returns null if the graph has validation errors.
        /// </summary>
        public List<EffectNode>? GetOrderedEffects()
        {
            var ordered = new List<EffectNode>();
            var visited = new HashSet<int>();

            int currentOut = StartNode.OutputPinId;

            while (true)
            {
                var link = Links.FirstOrDefault(l => l.StartPinId == currentOut);
                if (link == null) break;

                var node = EffectNodes.FirstOrDefault(n => n.InputPinId == link.EndPinId);
                if (node == null) break;

                if (!visited.Add(node.NodeId)) return null; // cycle detected

                ordered.Add(node);
                currentOut = node.OutputPinId;
            }

            return ordered;
        }

        /// <summary>
        /// Convert this graph to an <see cref="ActionDefinition"/> for JSON export.
        /// Returns null if the graph is invalid.
        /// </summary>
        public ActionDefinition? ToActionDefinition()
        {
            var orderedEffects = GetOrderedEffects();
            if (orderedEffects == null) return null;

            return new ActionDefinition
            {
                ActionId = StartNode.ActionId,
                DisplayName = StartNode.DisplayName,
                Category = StartNode.Category,
                Karma = StartNode.Karma,
                Cooldown = StartNode.Cooldown,
                Cost = StartNode.Cost,
                RequiredMod = string.IsNullOrWhiteSpace(StartNode.RequiredMod) ? null : StartNode.RequiredMod,
                Enabled = StartNode.Enabled,
                Effects = orderedEffects.Select(n => new EffectDefinition
                {
                    Type = n.EffectType,
                    Parameters = new Dictionary<string, object>(n.Parameters)
                }).ToList()
            };
        }

        /// <summary>
        /// Validate the graph before export. Returns a list of validation errors (empty = valid).
        /// </summary>
        public List<string> Validate()
        {
            var errors = new List<string>();

            if (string.IsNullOrWhiteSpace(StartNode.ActionId))
                errors.Add("ActionId is required.");
            else if (StartNode.ActionId.Contains(' ') || StartNode.ActionId != StartNode.ActionId.ToLowerInvariant())
                errors.Add("ActionId must be lowercase with no spaces.");

            if (string.IsNullOrWhiteSpace(StartNode.DisplayName))
                errors.Add("DisplayName is required.");

            var ordered = GetOrderedEffects();
            if (ordered == null)
                errors.Add("Graph contains a cycle — please remove circular links.");

            // Orphan nodes: nodes not reachable from start
            if (ordered != null)
            {
                var reachableIds = new HashSet<int>(ordered.Select(n => n.NodeId));
                foreach (var node in EffectNodes)
                {
                    if (!reachableIds.Contains(node.NodeId))
                        errors.Add($"Effect node '{node.EffectType}' (ID {node.NodeId}) is not connected to the graph.");
                }
            }

            return errors;
        }

        /// <summary>
        /// Populate this graph from an <see cref="ActionDefinition"/> — used when importing from JSON.
        /// </summary>
        public void LoadFromDefinition(ActionDefinition def)
        {
            _nextId = 100;
            EffectNodes.Clear();
            Links.Clear();

            StartNode = new ActionStartNode
            {
                NodeId = NextId(),
                OutputPinId = NextId(),
                ActionId = def.ActionId ?? "",
                DisplayName = def.DisplayName ?? "",
                Category = def.Category ?? "neutral",
                Karma = def.Karma,
                Cooldown = (float)def.Cooldown,
                Cost = def.Cost,
                RequiredMod = def.RequiredMod ?? "",
                Enabled = def.Enabled,
                Position = new Vector2(50, 200)
            };

            EndNode = new ActionEndNode
            {
                NodeId = NextId(),
                InputPinId = NextId(),
                Position = new Vector2(900, 200)
            };

            int prevOutputPin = StartNode.OutputPinId;
            float xOffset = 300f;

            foreach (var effect in def.Effects)
            {
                var node = new EffectNode
                {
                    NodeId = NextId(),
                    InputPinId = NextId(),
                    OutputPinId = NextId(),
                    EffectType = effect.Type ?? "ModifyHealth",
                    Parameters = new Dictionary<string, object>(effect.Parameters ?? new()),
                    Position = new Vector2(xOffset, 200)
                };
                EffectNodes.Add(node);

                Links.Add(new NodeLink
                {
                    LinkId = NextId(),
                    StartPinId = prevOutputPin,
                    EndPinId = node.InputPinId
                });

                prevOutputPin = node.OutputPinId;
                xOffset += 280f;
            }

            // Link last node → EndNode
            Links.Add(new NodeLink
            {
                LinkId = NextId(),
                StartPinId = prevOutputPin,
                EndPinId = EndNode.InputPinId
            });

            EndNode.Position = new Vector2(xOffset + 50f, 200f);
        }

        /// <summary>
        /// Reset to a blank graph with a fresh StartNode.
        /// </summary>
        public void Reset()
        {
            _nextId = 100;
            StartNode = new ActionStartNode { NodeId = NextId(), OutputPinId = NextId(), Position = new Vector2(50, 200) };
            EndNode = new ActionEndNode { NodeId = NextId(), InputPinId = NextId(), Position = new Vector2(700, 200) };
            EffectNodes.Clear();
            Links.Clear();
        }
    }

    // ─────────────────────────────────────────────────────────────────
    //  Node Types
    // ─────────────────────────────────────────────────────────────────

    public class ActionStartNode
    {
        public int NodeId { get; set; } = 1;
        public int OutputPinId { get; set; } = 2;
        public Vector2 Position { get; set; } = new Vector2(50, 200);

        // Action metadata
        public string ActionId { get; set; } = "";
        public string DisplayName { get; set; } = "";
        public string Category { get; set; } = "neutral";
        public int Karma { get; set; } = 0;
        public float Cooldown { get; set; } = 5f;
        public int Cost { get; set; } = 0;
        public string RequiredMod { get; set; } = "";
        public bool Enabled { get; set; } = true;
    }

    public class ActionEndNode
    {
        public int NodeId { get; set; } = 10;
        public int InputPinId { get; set; } = 11;
        public Vector2 Position { get; set; } = new Vector2(700, 200);
    }

    public class EffectNode
    {
        public int NodeId { get; set; }
        public int InputPinId { get; set; }
        public int OutputPinId { get; set; }
        public string EffectType { get; set; } = "ModifyHealth";
        public Dictionary<string, object> Parameters { get; set; } = new();
        public Vector2 Position { get; set; }
    }

    public class NodeLink
    {
        public int LinkId { get; set; }
        public int StartPinId { get; set; }
        public int EndPinId { get; set; }
    }
}

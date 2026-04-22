using System.Collections.Generic;
using Newtonsoft.Json;

namespace ChaosCast
{
    public class CustomActionDefinition
    {
        [JsonProperty("DisplayName")]
        public string DisplayName { get; set; } = string.Empty;

        [JsonProperty("Description")]
        public string Description { get; set; } = string.Empty;

        [JsonProperty("Steps")]
        public List<CustomActionStep> Steps { get; set; } = new();

        [JsonProperty("KarmaWeight")]
        public int? KarmaWeight { get; set; } = null;

        [JsonProperty("CooldownOverride")]
        public double? CooldownOverride { get; set; } = null;

        [JsonProperty("Enabled")]
        public bool Enabled { get; set; } = true;
    }
}

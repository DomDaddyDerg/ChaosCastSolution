using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace ChaosCast
{
    public enum ConditionFailBehavior
    {
        Skip,
        Abort
    }

    public class CustomActionStep
    {
        [JsonProperty("Action")]
        public string Action { get; set; } = string.Empty;

        [JsonProperty("Delay")]
        public int Delay { get; set; } = 0;

        [JsonProperty("Condition")]
        public string Condition { get; set; } = string.Empty;

        [JsonProperty("ConditionFailBehavior")]
        [JsonConverter(typeof(StringEnumConverter))]
        public ConditionFailBehavior ConditionFailBehavior { get; set; } = ConditionFailBehavior.Skip;

        [JsonProperty("OverrideTarget")]
        public string OverrideTarget { get; set; } = string.Empty;

        [JsonProperty("ExtraData")]
        public string ExtraData { get; set; } = string.Empty;

        [JsonProperty("RepeatCount")]
        public int RepeatCount { get; set; } = 1;
    }
}

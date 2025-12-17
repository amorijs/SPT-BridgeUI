using System.Text.Json.Serialization;
using SPT.BridgeUI.Core.Attributes;

namespace SimpleCounter.Models;

/// <summary>
/// Represents the current state of the counter.
/// </summary>
[ExportTs]
public class CounterState
{
    [JsonPropertyName("count")]
    public int Count { get; set; }
    
    [JsonPropertyName("lastUpdated")]
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
    
    [JsonPropertyName("history")]
    public List<CounterEvent> History { get; set; } = new();
}

/// <summary>
/// Represents a change to the counter.
/// </summary>
[ExportTs]
public class CounterEvent
{
    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }
    
    [JsonPropertyName("action")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CounterAction Action { get; set; }
    
    [JsonPropertyName("previousValue")]
    public int PreviousValue { get; set; }
    
    [JsonPropertyName("newValue")]
    public int NewValue { get; set; }
}

/// <summary>
/// The type of counter action.
/// </summary>
[ExportTs]
public enum CounterAction
{
    Increment,
    Decrement,
    Reset
}

/// <summary>
/// Request to set the counter to a specific value.
/// </summary>
[ExportTs]
public class SetCounterRequest
{
    [JsonPropertyName("value")]
    public int Value { get; set; }
}

/// <summary>
/// Request to adjust the counter by a specific amount.
/// </summary>
[ExportTs]
public class AdjustCounterRequest
{
    [JsonPropertyName("amount")]
    public int Amount { get; set; } = 1;
}


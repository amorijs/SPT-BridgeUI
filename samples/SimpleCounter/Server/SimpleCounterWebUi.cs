using System.Reflection;
using System.Text.Json;
using SimpleCounter.Models;
using SPT.BridgeUI.Core;
using SPT.BridgeUI.Core.Attributes;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers;
using SPTarkov.Server.Core.Models.Utils;

namespace SimpleCounter;

/// <summary>
/// The Web UI implementation using the SDK.
/// This is registered as an IHttpListener through the [Injectable] attribute.
/// </summary>
[Injectable(TypePriority = 0)]
public class SimpleCounterWebUi : WebUiModBase
{
    private readonly ISptLogger<SimpleCounterWebUi> _logger;
    private readonly string _stateFilePath;
    
    private static readonly JsonSerializerOptions StateJsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
    
    // State is loaded from/saved to state.json
    private CounterState _state = new();
    
    protected override string BasePath => "/counter";
    
    public SimpleCounterWebUi(ModHelper modHelper, ISptLogger<SimpleCounterWebUi> logger) 
        : base(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()))
    {
        _logger = logger;
        _stateFilePath = Path.Combine(ModPath, "state.json");
        
        // Load existing state from file
        LoadState();
    }
    
    /// <summary>
    /// Loads state from state.json if it exists
    /// </summary>
    private void LoadState()
    {
        try
        {
            if (File.Exists(_stateFilePath))
            {
                var json = File.ReadAllText(_stateFilePath);
                _state = JsonSerializer.Deserialize<CounterState>(json, StateJsonOptions) ?? new CounterState();
                _logger.Info($"Loaded counter state from file: count = {_state.Count}");
            }
            else
            {
                _logger.Info("No existing state file, starting fresh");
            }
        }
        catch (Exception ex)
        {
            _logger.Warning($"Failed to load state file: {ex.Message}. Starting fresh.");
            _state = new CounterState();
        }
    }
    
    /// <summary>
    /// Saves current state to state.json
    /// </summary>
    private void SaveState()
    {
        try
        {
            var json = JsonSerializer.Serialize(_state, StateJsonOptions);
            File.WriteAllText(_stateFilePath, json);
        }
        catch (Exception ex)
        {
            _logger.Error($"Failed to save state file: {ex.Message}");
        }
    }
    
    // ==========================================
    // API Endpoints - defined with attributes!
    // ==========================================
    
    /// <summary>
    /// GET /counter/api/state - Get the current counter state
    /// </summary>
    [ApiEndpoint("/counter/api/state", "GET", Name = "getCounterState", Description = "Get current counter state")]
    public CounterState GetState() => _state;
    
    /// <summary>
    /// POST /counter/api/increment - Increment the counter by amount (default: 1)
    /// </summary>
    [ApiEndpoint("/counter/api/increment", "POST", Name = "incrementCounter", Description = "Increment the counter by amount")]
    public CounterState Increment(AdjustCounterRequest request)
    {
        var amount = request.Amount;
        var previousValue = _state.Count;
        _state.Count += amount;
        _state.LastUpdated = DateTime.UtcNow;
        _state.History.Add(new CounterEvent
        {
            Timestamp = DateTime.UtcNow,
            Action = CounterAction.Increment,
            PreviousValue = previousValue,
            NewValue = _state.Count
        });
        
        _logger.Info($"Counter incremented by {amount}: {previousValue} -> {_state.Count}");
        SaveState();
        return _state;
    }
    
    /// <summary>
    /// POST /counter/api/decrement - Decrement the counter by amount (default: 1)
    /// </summary>
    [ApiEndpoint("/counter/api/decrement", "POST", Name = "decrementCounter", Description = "Decrement the counter by amount")]
    public CounterState Decrement(AdjustCounterRequest request)
    {
        var amount = request.Amount;
        var previousValue = _state.Count;
        _state.Count -= amount;
        _state.LastUpdated = DateTime.UtcNow;
        _state.History.Add(new CounterEvent
        {
            Timestamp = DateTime.UtcNow,
            Action = CounterAction.Decrement,
            PreviousValue = previousValue,
            NewValue = _state.Count
        });
        
        _logger.Info($"Counter decremented by {amount}: {previousValue} -> {_state.Count}");
        SaveState();
        return _state;
    }
    
    /// <summary>
    /// POST /counter/api/reset - Reset the counter to zero
    /// </summary>
    [ApiEndpoint("/counter/api/reset", "POST", Name = "resetCounter", Description = "Reset counter to zero")]
    public CounterState Reset()
    {
        var previousValue = _state.Count;
        _state.Count = 0;
        _state.LastUpdated = DateTime.UtcNow;
        _state.History.Add(new CounterEvent
        {
            Timestamp = DateTime.UtcNow,
            Action = CounterAction.Reset,
            PreviousValue = previousValue,
            NewValue = 0
        });
        
        _logger.Info($"Counter reset: {previousValue} -> 0");
        SaveState();
        return _state;
    }
    
    /// <summary>
    /// POST /counter/api/set - Set the counter to a specific value
    /// </summary>
    [ApiEndpoint("/counter/api/set", "POST", Name = "setCounter", Description = "Set counter to specific value")]
    public CounterState SetValue(SetCounterRequest request)
    {
        var previousValue = _state.Count;
        _state.Count = request.Value;
        _state.LastUpdated = DateTime.UtcNow;
        
        _logger.Info($"Counter set: {previousValue} -> {_state.Count}");
        SaveState();
        return _state;
    }
    
    /// <summary>
    /// GET /counter/api/history - Get the counter history
    /// </summary>
    [ApiEndpoint("/counter/api/history", "GET", Name = "getCounterHistory", Description = "Get counter history")]
    public List<CounterEvent> GetHistory() => _state.History;
}


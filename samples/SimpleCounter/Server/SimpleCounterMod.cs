using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Utils;

namespace SimpleCounter;

/// <summary>
/// Mod metadata - required for all SPT server mods
/// </summary>
public record ModMetadata : AbstractModMetadata
{
    public override string ModGuid { get; init; } = "com.example.simplecounter";
    public override string Name { get; init; } = "SimpleCounter";
    public override string Author { get; init; } = "SPT Community";
    public override List<string>? Contributors { get; init; }
    public override SemanticVersioning.Version Version { get; init; } = new("1.0.0");
    public override SemanticVersioning.Range SptVersion { get; init; } = new("~4.0.0");
    public override List<string>? Incompatibilities { get; init; }
    public override Dictionary<string, SemanticVersioning.Range>? ModDependencies { get; init; }
    public override string? Url { get; init; }
    public override bool? IsBundleMod { get; init; }
    public override string License { get; init; } = "MIT";
}

/// <summary>
/// Example mod demonstrating the SPT.WebUI.Core SDK.
/// This shows how easy it is to create a web UI for your mod!
/// 
/// Usage:
/// 1. Access the web UI at: http://localhost:6969/counter/
/// 2. Use the API at: http://localhost:6969/counter/api/*
/// 
/// For development with hot-reload:
/// 1. Set environment variable: SPT_WEBUI_DEV_URL=http://localhost:5173
/// 2. Run your frontend dev server: cd frontend && npm run dev
/// 
/// Note: The actual web UI handler (SimpleCounterWebUi) is automatically
/// discovered and registered by SPT's DI system through the [Injectable] attribute.
/// </summary>
[Injectable(InjectionType = InjectionType.Singleton, TypePriority = OnLoadOrder.PostSptModLoader)]
public class SimpleCounterMod : IOnLoad
{
    private readonly ISptLogger<SimpleCounterMod> _logger;
    
    public SimpleCounterMod(ISptLogger<SimpleCounterMod> logger)
    {
        _logger = logger;
    }
    
    public Task OnLoad()
    {
        _logger.Success("========================================");
        _logger.Success("  SimpleCounter mod loaded!");
        _logger.Success("  Web UI: http://localhost:6969/counter/");
        _logger.Success("  API: http://localhost:6969/counter/api/*");
        _logger.Success("========================================");
        
        return Task.CompletedTask;
    }
}


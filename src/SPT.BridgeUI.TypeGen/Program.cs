using System.CommandLine;
using SPT.BridgeUI.TypeGen;

// Create root command
var rootCommand = new RootCommand("Generate TypeScript types and API client from C# models marked with [ExportTs] and [ApiEndpoint]");

// Options
var assemblyOption = new Option<FileInfo>(
    aliases: ["--assembly", "-a"],
    description: "Path to the compiled assembly (.dll) containing models and endpoints to export")
{
    IsRequired = true
};

var outputOption = new Option<DirectoryInfo>(
    aliases: ["--output", "-o"],
    description: "Output directory for generated TypeScript files",
    getDefaultValue: () => new DirectoryInfo("./types"));

var typesFileOption = new Option<string>(
    aliases: ["--types-file"],
    description: "Output filename for types (without extension)",
    getDefaultValue: () => "api-types");

var clientFileOption = new Option<string>(
    aliases: ["--client-file"],
    description: "Output filename for API client (without extension)",
    getDefaultValue: () => "api-client");

var namespaceFilterOption = new Option<string?>(
    aliases: ["--namespace", "-n"],
    description: "Only export types/endpoints from this namespace (optional)");

var refsOption = new Option<DirectoryInfo[]>(
    aliases: ["--refs", "-r"],
    description: "Additional directories to search for referenced assemblies (usually auto-detected)")
{
    AllowMultipleArgumentsPerToken = true
};

var noAutoRefsOption = new Option<bool>(
    aliases: ["--no-auto-refs"],
    description: "Disable auto-discovery of NuGet packages and .NET framework references");

var verboseOption = new Option<bool>(
    aliases: ["--verbose", "-v"],
    description: "Show detailed output including discovered reference paths");

var watchOption = new Option<bool>(
    aliases: ["--watch", "-w"],
    description: "Watch for assembly changes and regenerate");

// Add options to command
rootCommand.AddOption(assemblyOption);
rootCommand.AddOption(outputOption);
rootCommand.AddOption(typesFileOption);
rootCommand.AddOption(clientFileOption);
rootCommand.AddOption(namespaceFilterOption);
rootCommand.AddOption(refsOption);
rootCommand.AddOption(noAutoRefsOption);
rootCommand.AddOption(verboseOption);
rootCommand.AddOption(watchOption);

// Handler - use Bind to work around parameter limits
rootCommand.SetHandler(async (context) =>
{
    var assembly = context.ParseResult.GetValueForOption(assemblyOption)!;
    var output = context.ParseResult.GetValueForOption(outputOption)!;
    var typesFile = context.ParseResult.GetValueForOption(typesFileOption)!;
    var clientFile = context.ParseResult.GetValueForOption(clientFileOption)!;
    var namespaceFilter = context.ParseResult.GetValueForOption(namespaceFilterOption);
    var refs = context.ParseResult.GetValueForOption(refsOption);
    var noAutoRefs = context.ParseResult.GetValueForOption(noAutoRefsOption);
    var verbose = context.ParseResult.GetValueForOption(verboseOption);
    var watch = context.ParseResult.GetValueForOption(watchOption);
    
    // Collect reference paths
    var refPaths = new List<string>();
    
    // Auto-discover references unless disabled
    if (!noAutoRefs)
    {
        if (verbose) Console.WriteLine("🔍 Auto-discovering references...\n");
        var autoRefs = ReferenceDiscovery.DiscoverReferencePaths(verbose);
        refPaths.AddRange(autoRefs);
        if (verbose) Console.WriteLine();
    }
    
    // Add manually specified refs
    if (refs != null && refs.Length > 0)
    {
        refPaths.AddRange(refs.Select(d => d.FullName));
    }
    
    // Also check same directory as assembly
    if (assembly.Directory != null)
    {
        refPaths.Add(assembly.Directory.FullName);
    }
    
    var generator = new TypeScriptGenerator(refPaths.ToArray());
    
    if (watch)
    {
        await WatchAndGenerate(generator, assembly, output, typesFile, clientFile, namespaceFilter);
    }
    else
    {
        Generate(generator, assembly, output, typesFile, clientFile, namespaceFilter);
    }
});

return await rootCommand.InvokeAsync(args);

// Helper methods
static void Generate(TypeScriptGenerator generator, FileInfo assembly, DirectoryInfo output, 
    string typesFile, string clientFile, string? namespaceFilter)
{
    if (!assembly.Exists)
    {
        Console.Error.WriteLine($"Error: Assembly not found: {assembly.FullName}");
        Environment.Exit(1);
    }
    
    Console.WriteLine($"Scanning: {assembly.Name}");
    
    try
    {
        var result = generator.Generate(assembly.FullName, namespaceFilter);
        
        // Ensure output directory exists
        output.Create();
        
        // Write types file
        if (result.Types.Count > 0)
        {
            var typesPath = Path.Combine(output.FullName, $"{typesFile}.ts");
            File.WriteAllText(typesPath, result.TypeScriptCode);
            
            Console.WriteLine($"\n📦 Types ({result.Types.Count}) → {typesFile}.ts");
            foreach (var type in result.Types)
            {
                Console.WriteLine($"   • {type}");
            }
        }
        else
        {
            Console.WriteLine("\n📦 Types: None found with [ExportTs] attribute");
        }
        
        // Write API client file
        if (result.Endpoints.Count > 0)
        {
            var clientPath = Path.Combine(output.FullName, $"{clientFile}.ts");
            File.WriteAllText(clientPath, result.ApiClientCode);
            
            Console.WriteLine($"\n🔌 API Client ({result.Endpoints.Count}) → {clientFile}.ts");
            foreach (var endpoint in result.Endpoints)
            {
                Console.WriteLine($"   • {endpoint}()");
            }
        }
        else
        {
            Console.WriteLine("\n🔌 API Client: No endpoints found with [ApiEndpoint] attribute");
        }
        
        if (result.Types.Count == 0 && result.Endpoints.Count == 0)
        {
            Console.WriteLine("\n⚠️  No types or endpoints found. Make sure to mark your models with [ExportTs] and endpoints with [ApiEndpoint].");
        }
        else
        {
            Console.WriteLine($"\n✅ Generated to: {output.FullName}");
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Error: {ex.Message}");
        Environment.Exit(1);
    }
}

static async Task WatchAndGenerate(TypeScriptGenerator generator, FileInfo assembly, DirectoryInfo output,
    string typesFile, string clientFile, string? namespaceFilter)
{
    Console.WriteLine($"👀 Watching for changes: {assembly.FullName}");
    Console.WriteLine("Press Ctrl+C to stop...\n");
    
    var lastWrite = DateTime.MinValue;
    
    while (true)
    {
        if (assembly.Exists)
        {
            assembly.Refresh();
            if (assembly.LastWriteTime > lastWrite)
            {
                lastWrite = assembly.LastWriteTime;
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Change detected, regenerating...");
                Generate(generator, assembly, output, typesFile, clientFile, namespaceFilter);
                Console.WriteLine();
            }
        }
        
        await Task.Delay(1000);
    }
}

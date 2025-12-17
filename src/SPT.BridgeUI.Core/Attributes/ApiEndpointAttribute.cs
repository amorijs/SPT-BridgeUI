namespace SPT.BridgeUI.Core.Attributes;

/// <summary>
/// Marks a method as an API endpoint that will be automatically registered.
/// Methods should return object (serialized as JSON) or Task&lt;object&gt;.
/// </summary>
/// <example>
/// <code>
/// [ApiEndpoint("/mymod/api/config", "GET")]
/// public ServerConfig GetConfig() => _configService.Config;
/// 
/// [ApiEndpoint("/mymod/api/config", "POST")]
/// public async Task&lt;object&gt; SaveConfig(ServerConfig config)
/// {
///     await _configService.SaveAsync(config);
///     return new { success = true };
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public class ApiEndpointAttribute : Attribute
{
    /// <summary>
    /// The URL route for this endpoint (e.g., "/mymod/api/config")
    /// </summary>
    public string Route { get; }
    
    /// <summary>
    /// The HTTP method (GET, POST, PUT, DELETE, PATCH)
    /// </summary>
    public string Method { get; }
    
    /// <summary>
    /// Optional description for documentation/debugging
    /// </summary>
    public string? Description { get; set; }
    
    /// <summary>
    /// Name for the generated TypeScript client function.
    /// If not set, the C# method name (camelCased) will be used.
    /// Example: Name = "incrementCounter" generates: export async function incrementCounter()
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// Creates a new API endpoint attribute.
    /// </summary>
    /// <param name="route">The URL route (e.g., "/mymod/api/config")</param>
    /// <param name="method">HTTP method (default: GET)</param>
    public ApiEndpointAttribute(string route, string method = "GET")
    {
        Route = route ?? throw new ArgumentNullException(nameof(route));
        Method = method?.ToUpperInvariant() ?? "GET";
    }
}


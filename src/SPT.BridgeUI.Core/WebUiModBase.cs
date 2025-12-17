using System.Reflection;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using SPT.BridgeUI.Core.Attributes;
using SPT.BridgeUI.Core.Handlers;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Servers.Http;

namespace SPT.BridgeUI.Core;

/// <summary>
/// Base class for SPT mods that serve a web UI.
/// Extend this class and configure BasePath, DistFolder, etc.
/// The framework handles static file serving, SPA routing, API endpoints, and dev server proxying.
/// </summary>
/// <example>
/// <code>
/// [Injectable(InjectionType = InjectionType.Singleton)]
/// public class MyModWebUi : WebUiModBase
/// {
///     protected override string BasePath => "/mymod";
///     
///     private readonly MyService _myService;
///     
///     public MyModWebUi(MyService myService, ModHelper modHelper) 
///         : base(modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly()))
///     {
///         _myService = myService;
///     }
///     
///     [ApiEndpoint("/mymod/api/data", "GET")]
///     public object GetData() => _myService.GetData();
///     
///     [ApiEndpoint("/mymod/api/data", "POST")]  
///     public async Task&lt;object&gt; SaveData(MyData data)
///     {
///         await _myService.SaveAsync(data);
///         return new { success = true };
///     }
/// }
/// </code>
/// </example>
public abstract class WebUiModBase : IHttpListener, IDisposable
{
    private readonly string _modPath;
    private readonly StaticFileHandler _staticFileHandler;
    private readonly DevServerProxy? _devServerProxy;
    private readonly Dictionary<(string Route, string Method), EndpointInfo> _endpoints = new();
    private readonly JsonSerializerOptions _jsonOptions;
    private bool _disposed;
    
    /// <summary>
    /// URL path prefix for this mod's web UI (e.g., "/mymod").
    /// All requests starting with this path will be handled by this mod.
    /// </summary>
    protected abstract string BasePath { get; }
    
    /// <summary>
    /// Path to the built frontend files, relative to the mod folder.
    /// Default: "wwwroot"
    /// </summary>
    protected virtual string DistFolder => "wwwroot";
    
    /// <summary>
    /// Index file to serve for SPA routing.
    /// Default: "index.html"
    /// </summary>
    protected virtual string IndexFile => "index.html";
    
    /// <summary>
    /// If set, proxies requests to this URL in development mode.
    /// This enables hot-reload with Vite/Webpack dev servers.
    /// Set via environment variable SPT_WEBUI_DEV_URL or override this property.
    /// </summary>
    protected virtual string? DevServerUrl => Environment.GetEnvironmentVariable("SPT_WEBUI_DEV_URL");
    
    /// <summary>
    /// Enable SPA (Single Page Application) fallback routing.
    /// When true, requests for paths without file extensions that don't match
    /// existing files will serve the index file instead of 404.
    /// Default: true
    /// </summary>
    protected virtual bool EnableSpaFallback => true;
    
    /// <summary>
    /// Cache duration for static assets (except hashed bundles which are immutable).
    /// Default: 1 hour
    /// </summary>
    protected virtual TimeSpan CacheDuration => TimeSpan.FromHours(1);
    
    /// <summary>
    /// JSON serialization options for API responses.
    /// Override to customize serialization behavior.
    /// </summary>
    protected virtual JsonSerializerOptions JsonOptions => _jsonOptions;
    
    /// <summary>
    /// Creates a new WebUiModBase instance.
    /// </summary>
    /// <param name="modPath">Absolute path to the mod folder (use ModHelper.GetAbsolutePathToModFolder)</param>
    protected WebUiModBase(string modPath)
    {
        _modPath = modPath ?? throw new ArgumentNullException(nameof(modPath));
        
        // Initialize JSON options
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };
        
        // Initialize static file handler
        var wwwrootPath = Path.Combine(_modPath, DistFolder);
        _staticFileHandler = new StaticFileHandler(wwwrootPath, IndexFile, CacheDuration);
        
        // Initialize dev server proxy if configured
        var devUrl = DevServerUrl;
        if (!string.IsNullOrEmpty(devUrl))
        {
            _devServerProxy = new DevServerProxy(devUrl);
        }
        
        // Discover and register API endpoints
        DiscoverEndpoints();
    }
    
    /// <summary>
    /// Discovers methods marked with [ApiEndpoint] and registers them.
    /// </summary>
    private void DiscoverEndpoints()
    {
        var type = GetType();
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        
        foreach (var method in methods)
        {
            var attr = method.GetCustomAttribute<ApiEndpointAttribute>();
            if (attr == null) continue;
            
            var route = attr.Route.TrimEnd('/');
            var httpMethod = attr.Method.ToUpperInvariant();
            
            // Determine parameter type for POST/PUT/PATCH
            Type? bodyType = null;
            var parameters = method.GetParameters();
            if (parameters.Length > 0 && httpMethod is "POST" or "PUT" or "PATCH")
            {
                bodyType = parameters[0].ParameterType;
            }
            
            _endpoints[(route, httpMethod)] = new EndpointInfo
            {
                Method = method,
                BodyType = bodyType,
                IsAsync = typeof(Task).IsAssignableFrom(method.ReturnType)
            };
        }
    }
    
    /// <summary>
    /// Determines if this listener can handle the given request.
    /// </summary>
    public bool CanHandle(MongoId sessionId, HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        return path.StartsWith(BasePath, StringComparison.OrdinalIgnoreCase);
    }
    
    /// <summary>
    /// Handles incoming HTTP requests.
    /// </summary>
    public async Task Handle(MongoId sessionId, HttpContext context)
    {
        var path = context.Request.Path.Value?.TrimEnd('/') ?? "";
        var method = context.Request.Method.ToUpperInvariant();
        
        // Handle OPTIONS for CORS preflight
        if (method == "OPTIONS")
        {
            await HandleCorsPreflightAsync(context);
            return;
        }
        
        // Try API endpoints first
        if (await TryHandleApiEndpointAsync(context, path, method))
            return;
            
        // Only serve static files for GET requests
        if (method != "GET")
        {
            await SendNotFoundAsync(context);
            return;
        }
        
        // Try dev server proxy if available
        if (_devServerProxy != null && await _devServerProxy.TryProxyAsync(context, path, BasePath))
            return;
        
        // Get the path relative to base path for static file serving
        var relativePath = path.Length > BasePath.Length 
            ? path.Substring(BasePath.Length) 
            : "/";
            
        // Try static files
        if (await _staticFileHandler.TryServeFileAsync(context, relativePath, EnableSpaFallback))
            return;
            
        // Nothing matched - 404
        await SendNotFoundAsync(context);
    }
    
    /// <summary>
    /// Attempts to handle the request as an API endpoint.
    /// </summary>
    private async Task<bool> TryHandleApiEndpointAsync(HttpContext context, string path, string method)
    {
        if (!_endpoints.TryGetValue((path, method), out var endpoint))
            return false;
            
        try
        {
            // Parse request body if needed
            object? bodyArg = null;
            if (endpoint.BodyType != null)
            {
                using var reader = new StreamReader(context.Request.Body);
                var json = await reader.ReadToEndAsync();
                if (!string.IsNullOrEmpty(json))
                {
                    bodyArg = JsonSerializer.Deserialize(json, endpoint.BodyType, JsonOptions);
                }
            }
            
            // Invoke the endpoint method
            object? result;
            if (endpoint.BodyType != null)
            {
                result = endpoint.Method.Invoke(this, new[] { bodyArg });
            }
            else
            {
                result = endpoint.Method.Invoke(this, null);
            }
            
            // Handle async methods
            if (endpoint.IsAsync && result is Task task)
            {
                await task;
                
                // Get the result from Task<T>
                var taskType = task.GetType();
                if (taskType.IsGenericType)
                {
                    var resultProperty = taskType.GetProperty("Result");
                    result = resultProperty?.GetValue(task);
                }
                else
                {
                    result = null;
                }
            }
            
            // Send response
            await SendJsonResponseAsync(context, 200, result ?? new { success = true });
            return true;
        }
        catch (TargetInvocationException ex)
        {
            // Unwrap the inner exception
            var inner = ex.InnerException ?? ex;
            await SendJsonResponseAsync(context, 500, new { 
                success = false, 
                error = inner.Message 
            });
            return true;
        }
        catch (JsonException ex)
        {
            await SendJsonResponseAsync(context, 400, new { 
                success = false, 
                error = $"Invalid JSON: {ex.Message}" 
            });
            return true;
        }
        catch (Exception ex)
        {
            await SendJsonResponseAsync(context, 500, new { 
                success = false, 
                error = ex.Message 
            });
            return true;
        }
    }
    
    /// <summary>
    /// Handles CORS preflight requests.
    /// </summary>
    private static async Task HandleCorsPreflightAsync(HttpContext context)
    {
        context.Response.StatusCode = 204;
        context.Response.Headers["Access-Control-Allow-Origin"] = "*";
        context.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, DELETE, PATCH, OPTIONS";
        context.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization";
        context.Response.Headers["Access-Control-Max-Age"] = "86400";
        await context.Response.StartAsync();
        await context.Response.CompleteAsync();
    }
    
    /// <summary>
    /// Sends a JSON response.
    /// </summary>
    protected async Task SendJsonResponseAsync(HttpContext context, int statusCode, object data)
    {
        var json = JsonSerializer.Serialize(data, JsonOptions);
        var bytes = Encoding.UTF8.GetBytes(json);
        
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.ContentLength = bytes.Length;
        
        await context.Response.Body.WriteAsync(bytes);
        await context.Response.StartAsync();
        await context.Response.CompleteAsync();
    }
    
    /// <summary>
    /// Sends a 404 Not Found response.
    /// </summary>
    protected async Task SendNotFoundAsync(HttpContext context)
    {
        await SendJsonResponseAsync(context, 404, new { error = "Not found" });
    }
    
    /// <summary>
    /// Sends a 400 Bad Request response.
    /// </summary>
    protected async Task SendBadRequestAsync(HttpContext context, string message)
    {
        await SendJsonResponseAsync(context, 400, new { success = false, error = message });
    }
    
    /// <summary>
    /// Gets the absolute path to the mod folder.
    /// </summary>
    protected string ModPath => _modPath;
    
    /// <summary>
    /// Disposes resources used by this mod.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _devServerProxy?.Dispose();
            _disposed = true;
        }
        GC.SuppressFinalize(this);
    }
    
    /// <summary>
    /// Information about a registered API endpoint.
    /// </summary>
    private class EndpointInfo
    {
        public required MethodInfo Method { get; init; }
        public Type? BodyType { get; init; }
        public bool IsAsync { get; init; }
    }
}


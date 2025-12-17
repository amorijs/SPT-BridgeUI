using System.Net;
using System.Net.Http;
using Microsoft.AspNetCore.Http;

namespace SPT.BridgeUI.Core.Handlers;

/// <summary>
/// Proxies requests to a development server (Vite/Webpack) for hot-reload support.
/// </summary>
public class DevServerProxy : IDisposable
{
    private readonly HttpClient _httpClient;
    private readonly string _devServerUrl;
    private bool _disposed;
    
    /// <summary>
    /// Creates a new dev server proxy.
    /// </summary>
    /// <param name="devServerUrl">The URL of the dev server (e.g., "http://localhost:5173")</param>
    /// <param name="timeoutSeconds">Request timeout in seconds (default: 30)</param>
    public DevServerProxy(string devServerUrl, int timeoutSeconds = 30)
    {
        _devServerUrl = devServerUrl?.TrimEnd('/') ?? throw new ArgumentNullException(nameof(devServerUrl));
        
        // Configure HttpClient to handle self-signed certs and follow redirects
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        
        _httpClient = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(timeoutSeconds)
        };
    }
    
    /// <summary>
    /// Checks if the dev server is running and accessible.
    /// </summary>
    /// <returns>True if the dev server responds, false otherwise</returns>
    public async Task<bool> IsAvailableAsync()
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            var response = await _httpClient.GetAsync(_devServerUrl, cts.Token);
            return response.IsSuccessStatusCode || response.StatusCode == HttpStatusCode.NotFound;
        }
        catch
        {
            return false;
        }
    }
    
    /// <summary>
    /// Proxies a request to the dev server.
    /// </summary>
    /// <param name="context">The HTTP context from SPT server</param>
    /// <param name="path">The path to proxy (e.g., "/mymod/assets/main.js")</param>
    /// <param name="basePath">The base path to strip (e.g., "/mymod")</param>
    /// <returns>True if the request was proxied successfully</returns>
    public async Task<bool> TryProxyAsync(HttpContext context, string path, string basePath)
    {
        try
        {
            // Strip the base path to get the relative path for the dev server
            var relativePath = path;
            if (!string.IsNullOrEmpty(basePath) && path.StartsWith(basePath, StringComparison.OrdinalIgnoreCase))
            {
                relativePath = path.Substring(basePath.Length);
            }
            
            // Build the target URL
            var targetUrl = $"{_devServerUrl}{relativePath}";
            if (!string.IsNullOrEmpty(context.Request.QueryString.Value))
            {
                targetUrl += context.Request.QueryString.Value;
            }
            
            // Create the proxy request
            var requestMessage = new HttpRequestMessage(
                new HttpMethod(context.Request.Method),
                targetUrl);
            
            // Copy relevant headers
            foreach (var header in context.Request.Headers)
            {
                // Skip headers that HttpClient manages
                if (header.Key.Equals("Host", StringComparison.OrdinalIgnoreCase) ||
                    header.Key.Equals("Content-Length", StringComparison.OrdinalIgnoreCase) ||
                    header.Key.Equals("Transfer-Encoding", StringComparison.OrdinalIgnoreCase))
                    continue;
                    
                requestMessage.Headers.TryAddWithoutValidation(header.Key, header.Value.ToArray());
            }
            
            // Copy request body for POST/PUT
            if (context.Request.ContentLength > 0)
            {
                using var memoryStream = new MemoryStream();
                await context.Request.Body.CopyToAsync(memoryStream);
                memoryStream.Position = 0;
                requestMessage.Content = new StreamContent(memoryStream);
                
                if (context.Request.ContentType != null)
                {
                    requestMessage.Content.Headers.ContentType = 
                        System.Net.Http.Headers.MediaTypeHeaderValue.Parse(context.Request.ContentType);
                }
            }
            
            // Send the request
            var response = await _httpClient.SendAsync(requestMessage);
            
            // Copy response status
            context.Response.StatusCode = (int)response.StatusCode;
            
            // Copy response headers
            foreach (var header in response.Headers)
            {
                context.Response.Headers[header.Key] = header.Value.ToArray();
            }
            foreach (var header in response.Content.Headers)
            {
                context.Response.Headers[header.Key] = header.Value.ToArray();
            }
            
            // Remove problematic headers
            context.Response.Headers.Remove("Transfer-Encoding");
            
            // Add CORS headers for dev mode
            context.Response.Headers["Access-Control-Allow-Origin"] = "*";
            context.Response.Headers["Access-Control-Allow-Methods"] = "GET, POST, PUT, DELETE, OPTIONS";
            context.Response.Headers["Access-Control-Allow-Headers"] = "Content-Type, Authorization";
            
            // Copy response body
            var contentBytes = await response.Content.ReadAsByteArrayAsync();
            context.Response.ContentLength = contentBytes.Length;
            await context.Response.Body.WriteAsync(contentBytes);
            await context.Response.StartAsync();
            await context.Response.CompleteAsync();
            
            return true;
        }
        catch (HttpRequestException)
        {
            // Dev server not available
            return false;
        }
        catch (TaskCanceledException)
        {
            // Timeout
            return false;
        }
    }
    
    /// <summary>
    /// Disposes the HTTP client resources.
    /// </summary>
    public void Dispose()
    {
        if (!_disposed)
        {
            _httpClient.Dispose();
            _disposed = true;
        }
    }
}


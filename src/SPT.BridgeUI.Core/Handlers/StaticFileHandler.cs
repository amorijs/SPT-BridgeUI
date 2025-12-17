using Microsoft.AspNetCore.Http;
using SPT.BridgeUI.Core.Utils;

namespace SPT.BridgeUI.Core.Handlers;

/// <summary>
/// Handles serving static files from a directory with proper MIME types,
/// caching headers, and SPA fallback support.
/// </summary>
public class StaticFileHandler
{
    private readonly string _wwwrootPath;
    private readonly string _indexFile;
    private readonly TimeSpan _cacheDuration;
    
    /// <summary>
    /// Creates a new static file handler.
    /// </summary>
    /// <param name="wwwrootPath">Absolute path to the wwwroot/dist folder</param>
    /// <param name="indexFile">Index file name for SPA fallback (default: index.html)</param>
    /// <param name="cacheDuration">Cache duration for static assets (default: 1 hour)</param>
    public StaticFileHandler(
        string wwwrootPath, 
        string indexFile = "index.html",
        TimeSpan? cacheDuration = null)
    {
        _wwwrootPath = wwwrootPath ?? throw new ArgumentNullException(nameof(wwwrootPath));
        _indexFile = indexFile;
        _cacheDuration = cacheDuration ?? TimeSpan.FromHours(1);
    }
    
    /// <summary>
    /// Attempts to serve a static file for the given request path.
    /// </summary>
    /// <param name="context">The HTTP context</param>
    /// <param name="requestPath">The request path relative to the base path (e.g., "/assets/main.js")</param>
    /// <param name="enableSpaFallback">If true, serves index.html for paths that don't match files (SPA routing)</param>
    /// <returns>True if a file was served, false otherwise</returns>
    public async Task<bool> TryServeFileAsync(
        HttpContext context, 
        string requestPath,
        bool enableSpaFallback = true)
    {
        // Normalize the path
        requestPath = requestPath.TrimStart('/');
        if (string.IsNullOrEmpty(requestPath))
            requestPath = _indexFile;
            
        // Build the full file path
        var filePath = Path.Combine(_wwwrootPath, requestPath.Replace('/', Path.DirectorySeparatorChar));
        
        // Security: Ensure the resolved path is within wwwroot
        var resolvedPath = Path.GetFullPath(filePath);
        var wwwrootFull = Path.GetFullPath(_wwwrootPath);
        if (!resolvedPath.StartsWith(wwwrootFull, StringComparison.OrdinalIgnoreCase))
        {
            // Path traversal attempt - return 403
            context.Response.StatusCode = 403;
            return true;
        }
        
        // Try to serve the exact file
        if (File.Exists(resolvedPath))
        {
            await ServeFileAsync(context, resolvedPath);
            return true;
        }
        
        // SPA fallback: if the path doesn't have an extension (likely a route), serve index.html
        if (enableSpaFallback && !Path.HasExtension(requestPath))
        {
            var indexPath = Path.Combine(_wwwrootPath, _indexFile);
            if (File.Exists(indexPath))
            {
                await ServeFileAsync(context, indexPath, noCache: true);
                return true;
            }
        }
        
        return false;
    }
    
    /// <summary>
    /// Serves a file with appropriate headers.
    /// </summary>
    private async Task ServeFileAsync(HttpContext context, string filePath, bool noCache = false)
    {
        var mimeType = MimeTypes.GetMimeType(filePath);
        var fileInfo = new FileInfo(filePath);
        
        // Set response headers
        context.Response.StatusCode = 200;
        context.Response.ContentType = mimeType;
        context.Response.ContentLength = fileInfo.Length;
        
        // Cache headers
        if (noCache)
        {
            // Don't cache index.html - it needs to be fresh to pick up new bundles
            context.Response.Headers["Cache-Control"] = "no-cache, no-store, must-revalidate";
            context.Response.Headers["Pragma"] = "no-cache";
        }
        else if (IsImmutableAsset(filePath))
        {
            // Vite/Webpack hashed assets can be cached forever
            context.Response.Headers["Cache-Control"] = "public, max-age=31536000, immutable";
        }
        else
        {
            // Regular assets - cache for configured duration
            var maxAge = (int)_cacheDuration.TotalSeconds;
            context.Response.Headers["Cache-Control"] = $"public, max-age={maxAge}";
        }
        
        // ETag for cache validation
        var etag = $"\"{fileInfo.LastWriteTimeUtc.Ticks:x}-{fileInfo.Length:x}\"";
        context.Response.Headers["ETag"] = etag;
        
        // Check If-None-Match for 304 response
        var requestEtag = context.Request.Headers["If-None-Match"].FirstOrDefault();
        if (requestEtag == etag)
        {
            context.Response.StatusCode = 304;
            context.Response.ContentLength = 0;
            await context.Response.StartAsync();
            await context.Response.CompleteAsync();
            return;
        }
        
        // Serve the file content
        await using var fileStream = File.OpenRead(filePath);
        await fileStream.CopyToAsync(context.Response.Body);
        await context.Response.StartAsync();
        await context.Response.CompleteAsync();
    }
    
    /// <summary>
    /// Checks if a file is an immutable asset (contains hash in filename).
    /// Vite/Webpack typically produce files like: main-abc123.js, style-def456.css
    /// </summary>
    private static bool IsImmutableAsset(string filePath)
    {
        var fileName = Path.GetFileNameWithoutExtension(filePath);
        var extension = Path.GetExtension(filePath).ToLowerInvariant();
        
        // Check if it's in an assets folder and has a hash pattern
        var isAssetFile = filePath.Contains("assets", StringComparison.OrdinalIgnoreCase);
        var hasHash = fileName.Contains('-') || fileName.Contains('.');
        var isHashedType = extension is ".js" or ".css" or ".woff" or ".woff2";
        
        return isAssetFile && hasHash && isHashedType;
    }
}


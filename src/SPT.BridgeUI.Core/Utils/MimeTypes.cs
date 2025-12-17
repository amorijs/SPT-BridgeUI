namespace SPT.BridgeUI.Core.Utils;

/// <summary>
/// MIME type detection utilities for serving static files.
/// </summary>
public static class MimeTypes
{
    private static readonly Dictionary<string, string> ExtensionToMimeType = new(StringComparer.OrdinalIgnoreCase)
    {
        // HTML/CSS/JS
        { ".html", "text/html; charset=utf-8" },
        { ".htm", "text/html; charset=utf-8" },
        { ".css", "text/css; charset=utf-8" },
        { ".js", "text/javascript; charset=utf-8" },
        { ".mjs", "text/javascript; charset=utf-8" },
        { ".json", "application/json; charset=utf-8" },
        { ".map", "application/json; charset=utf-8" },
        
        // Images
        { ".png", "image/png" },
        { ".jpg", "image/jpeg" },
        { ".jpeg", "image/jpeg" },
        { ".gif", "image/gif" },
        { ".svg", "image/svg+xml" },
        { ".ico", "image/x-icon" },
        { ".webp", "image/webp" },
        { ".avif", "image/avif" },
        
        // Fonts
        { ".woff", "font/woff" },
        { ".woff2", "font/woff2" },
        { ".ttf", "font/ttf" },
        { ".otf", "font/otf" },
        { ".eot", "application/vnd.ms-fontobject" },
        
        // Other
        { ".xml", "application/xml" },
        { ".txt", "text/plain; charset=utf-8" },
        { ".md", "text/markdown; charset=utf-8" },
        { ".pdf", "application/pdf" },
        { ".zip", "application/zip" },
        { ".wasm", "application/wasm" },
        
        // Video/Audio
        { ".mp4", "video/mp4" },
        { ".webm", "video/webm" },
        { ".mp3", "audio/mpeg" },
        { ".ogg", "audio/ogg" },
        { ".wav", "audio/wav" },
    };
    
    /// <summary>
    /// Gets the MIME type for a file based on its extension.
    /// </summary>
    /// <param name="filePath">The file path or filename</param>
    /// <returns>The MIME type, or "application/octet-stream" if unknown</returns>
    public static string GetMimeType(string filePath)
    {
        var extension = Path.GetExtension(filePath);
        if (string.IsNullOrEmpty(extension))
            return "application/octet-stream";
            
        return ExtensionToMimeType.TryGetValue(extension, out var mimeType) 
            ? mimeType 
            : "application/octet-stream";
    }
    
    /// <summary>
    /// Checks if a MIME type represents a text-based content type that can be compressed.
    /// </summary>
    public static bool IsCompressible(string mimeType)
    {
        return mimeType.StartsWith("text/", StringComparison.OrdinalIgnoreCase) ||
               mimeType.Contains("json", StringComparison.OrdinalIgnoreCase) ||
               mimeType.Contains("xml", StringComparison.OrdinalIgnoreCase) ||
               mimeType.Contains("javascript", StringComparison.OrdinalIgnoreCase) ||
               mimeType.Contains("svg", StringComparison.OrdinalIgnoreCase);
    }
}


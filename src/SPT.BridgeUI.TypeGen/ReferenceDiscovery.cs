using System.Runtime.InteropServices;

namespace SPT.BridgeUI.TypeGen;

/// <summary>
/// Auto-discovers assembly reference paths from NuGet cache and .NET installation.
/// </summary>
public static class ReferenceDiscovery
{
    /// <summary>
    /// Discovers all common reference paths needed to load SPT mod assemblies.
    /// </summary>
    public static List<string> DiscoverReferencePaths(bool verbose = false)
    {
        var paths = new List<string>();
        
        // 1. NuGet cache - SPTarkov packages
        var nugetPaths = DiscoverNuGetPackages(verbose);
        paths.AddRange(nugetPaths);
        
        // 2. ASP.NET Core shared framework
        var aspNetPath = DiscoverAspNetCore(verbose);
        if (aspNetPath != null)
        {
            paths.Add(aspNetPath);
        }
        
        // 3. .NET runtime
        var runtimePath = DiscoverDotNetRuntime(verbose);
        if (runtimePath != null)
        {
            paths.Add(runtimePath);
        }
        
        return paths;
    }
    
    /// <summary>
    /// Discovers SPTarkov NuGet packages in the user's cache.
    /// </summary>
    private static List<string> DiscoverNuGetPackages(bool verbose)
    {
        var paths = new List<string>();
        
        // Get NuGet cache path
        var nugetCache = GetNuGetCachePath();
        if (nugetCache == null || !Directory.Exists(nugetCache))
        {
            if (verbose) Console.WriteLine("⚠️  NuGet cache not found");
            return paths;
        }
        
        if (verbose) Console.WriteLine($"📂 NuGet cache: {nugetCache}");
        
        // SPTarkov packages to look for
        var sptPackages = new[]
        {
            "sptarkov.server.core",
            "sptarkov.server.web", 
            "sptarkov.di",
            "sptarkov.common",
            "sptarkov.reflection",
            "semanticversioning"
        };
        
        foreach (var package in sptPackages)
        {
            var packagePath = Path.Combine(nugetCache, package);
            if (Directory.Exists(packagePath))
            {
                // Find the highest version
                var versionDirs = Directory.GetDirectories(packagePath)
                    .OrderByDescending(d => Path.GetFileName(d))
                    .ToList();
                
                if (versionDirs.Count > 0)
                {
                    // Look for net9.0 or net8.0 lib folder
                    foreach (var tfm in new[] { "net9.0", "net9.0-windows", "net8.0", "net8.0-windows", "netstandard2.1", "netstandard2.0" })
                    {
                        var libPath = Path.Combine(versionDirs[0], "lib", tfm);
                        if (Directory.Exists(libPath))
                        {
                            paths.Add(libPath);
                            if (verbose) Console.WriteLine($"   ✓ {package} ({Path.GetFileName(versionDirs[0])})");
                            break;
                        }
                    }
                }
            }
        }
        
        return paths;
    }
    
    /// <summary>
    /// Discovers the ASP.NET Core shared framework.
    /// </summary>
    private static string? DiscoverAspNetCore(bool verbose)
    {
        var dotnetRoot = GetDotNetRoot();
        if (dotnetRoot == null)
        {
            if (verbose) Console.WriteLine("⚠️  .NET installation not found");
            return null;
        }
        
        var aspNetPath = Path.Combine(dotnetRoot, "shared", "Microsoft.AspNetCore.App");
        if (!Directory.Exists(aspNetPath))
        {
            if (verbose) Console.WriteLine("⚠️  ASP.NET Core not found");
            return null;
        }
        
        // Find highest 9.x or 8.x version
        var versionDirs = Directory.GetDirectories(aspNetPath)
            .Select(d => new { Path = d, Version = Path.GetFileName(d) })
            .Where(v => v.Version.StartsWith("9.") || v.Version.StartsWith("8."))
            .OrderByDescending(v => v.Version)
            .ToList();
        
        if (versionDirs.Count > 0)
        {
            if (verbose) Console.WriteLine($"   ✓ ASP.NET Core ({versionDirs[0].Version})");
            return versionDirs[0].Path;
        }
        
        return null;
    }
    
    /// <summary>
    /// Discovers the .NET runtime shared framework.
    /// </summary>
    private static string? DiscoverDotNetRuntime(bool verbose)
    {
        var dotnetRoot = GetDotNetRoot();
        if (dotnetRoot == null) return null;
        
        var runtimePath = Path.Combine(dotnetRoot, "shared", "Microsoft.NETCore.App");
        if (!Directory.Exists(runtimePath)) return null;
        
        var versionDirs = Directory.GetDirectories(runtimePath)
            .Select(d => new { Path = d, Version = Path.GetFileName(d) })
            .Where(v => v.Version.StartsWith("9.") || v.Version.StartsWith("8."))
            .OrderByDescending(v => v.Version)
            .ToList();
        
        if (versionDirs.Count > 0)
        {
            if (verbose) Console.WriteLine($"   ✓ .NET Runtime ({versionDirs[0].Version})");
            return versionDirs[0].Path;
        }
        
        return null;
    }
    
    /// <summary>
    /// Gets the NuGet global packages cache path.
    /// </summary>
    private static string? GetNuGetCachePath()
    {
        // Check NUGET_PACKAGES env var first
        var envPath = Environment.GetEnvironmentVariable("NUGET_PACKAGES");
        if (!string.IsNullOrEmpty(envPath) && Directory.Exists(envPath))
            return envPath;
        
        // Default location
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var defaultPath = Path.Combine(userProfile, ".nuget", "packages");
        
        if (Directory.Exists(defaultPath))
            return defaultPath;
        
        return null;
    }
    
    /// <summary>
    /// Gets the .NET installation root.
    /// </summary>
    private static string? GetDotNetRoot()
    {
        // Check DOTNET_ROOT env var first
        var envRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (!string.IsNullOrEmpty(envRoot) && Directory.Exists(envRoot))
            return envRoot;
        
        // Common locations
        var commonPaths = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? new[] { @"C:\Program Files\dotnet", @"C:\Program Files (x86)\dotnet" }
            : new[] { "/usr/share/dotnet", "/usr/local/share/dotnet", "/opt/dotnet" };
        
        foreach (var path in commonPaths)
        {
            if (Directory.Exists(path))
                return path;
        }
        
        return null;
    }
}


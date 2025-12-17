#r "nuget: System.Reflection.MetadataLoadContext, 9.0.0"
using System.Reflection;

var asm = Assembly.LoadFrom("dist/SPT/user/mods/SimpleCounter/SimpleCounter.Server.dll");
Console.WriteLine($"Assembly: {asm.GetName().Name}");
Console.WriteLine("\nManifest Resources:");
foreach (var name in asm.GetManifestResourceNames())
{
    Console.WriteLine($"  - {name}");
}

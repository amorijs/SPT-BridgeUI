namespace SPT.BridgeUI.Core.Attributes;

/// <summary>
/// Marks a class or record for TypeScript type generation.
/// Use with the spt-bridgeui-typegen CLI tool to generate .ts interfaces from C# models.
/// </summary>
/// <example>
/// <code>
/// [ExportTs]
/// public class CounterState
/// {
///     public int Count { get; set; }
///     public DateTime LastUpdated { get; set; }
/// }
/// </code>
/// Generates:
/// <code>
/// export interface CounterState {
///   count: number;
///   lastUpdated: string;
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum, AllowMultiple = false)]
public class ExportTsAttribute : Attribute
{
    /// <summary>
    /// Custom name for the TypeScript type. If not set, uses the C# type name.
    /// </summary>
    public string? Name { get; set; }
    
    /// <summary>
    /// Optional namespace/module for grouping types in the output.
    /// </summary>
    public string? Namespace { get; set; }
}


namespace Shiron.BenchViewer.Data;

public record EnvInfoDto {
    public required string BenchmarkDotNetCaption { get; init; }
    public required string BenchmarkDotNetVersion { get; init; }
    public required string OsVersion { get; init; }
    public required int PhysicalProcessorCount { get; init; }
    public required int PhysicalCoreCount { get; init; }
    public required int LogicalCoreCount { get; init; }
    public required string RuntimeVersion { get; init; }
    public required string Architecture { get; init; }
    public required bool HasAttachedDebugger { get; init; }
    public required bool HasRyuJit { get; init; }
    public required string Configuration { get; init; }
}

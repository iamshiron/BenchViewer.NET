namespace Shiron.BenchViewer.Data;

public record BenchmarkMethodDto {
    public required string Name { get; init; }
    public required string FullName { get; init; }
}

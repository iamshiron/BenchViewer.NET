namespace Shiron.BenchViewer.Data;

public record BenchmarkClassDto {
    public required string FullName { get; init; }
    public required string NamespaceName { get; init; }
    public required string TypeName { get; init; }

    public List<BenchmarkMethodDto> Methods { get; init; } = [];
    public required BenchmarkProjectDto Project { get; init; }
}

namespace Shiron.BenchViewer.Data;

public record BenchmarkClassDto {
    public required string FullName { get; init; }
    public required string NamespaceName { get; init; }
    public required string TypeName { get; init; }

    public IList<BenchmarkMethodDto> Methods { get; init; } = [];
}

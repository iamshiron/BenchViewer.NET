namespace Shiron.BenchViewer.Data;

public record BenchmarkProjectDto {
    public required string Name { get; set; }
    public required string Path { get; set; }
    public required string ProjectFilePath { get; set; }
    public IList<BenchmarkClassDto> Classes { get; set; } = [];
}

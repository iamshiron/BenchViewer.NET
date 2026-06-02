namespace Shiron.BenchViewer.Data;

public record BenchmarkResultFileDto {
    public required string FilePath { get; init; }
    public required string FileName { get; init; }

    public required BenchmarkResultFileDataDto Data { get; init; }
}

public record BenchmarkResultFileDataDto {
    public required EnvInfoDto HostEnvironmentInfo { get; init; }
    public required BenchmarkResultDto[] Benchmarks { get; init; } = [];
}

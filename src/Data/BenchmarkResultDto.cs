namespace Shiron.BenchViewer.Data;

public record BenchmarkResultDto {
    public required string DisplayInfo { get; init; }
    public required string Namespace { get; init; }
    public required string Type { get; init; }
    public required string Method { get; init; }
    public required string MethodTitle { get; init; }
    public required string Parameters { get; init; }
    public required string FullName { get; init; }
    public required string HardwareIntrinsics { get; init; }

    public required BenchmarkStatisticsDto Statistics { get; init; }
    public required MemoryDto Memory { get; init; }
}

public record BenchmarkStatisticsDto {
    public required double[] OriginalValues { get; init; }
    public required int N { get; init; }
    public required double Mean { get; init; }
    public required double Median { get; init; }
    public required double Min { get; init; }
    public required double Max { get; init; }
    public required double Variance { get; init; }
    public required double StandardDeviation { get; init; }
    public required double Skewness { get; init; }
    public required double Kurtosis { get; init; }
    public required double StandardError { get; init; }

    public required double Q1 { get; init; }
    public required double Q3 { get; init; }
    public required double LowerFence { get; init; }
    public required double UpperFence { get; init; }
    public required double InterquartileRange { get; init; }

    public required PercentilesDto Percentiles { get; init; }
}

public record MemoryDto {
    public required int Gen0Collections { get; init; }
    public required int Gen1Collections { get; init; }
    public required int Gen2Collections { get; init; }
    public required int TotalOperations { get; init; }
    public required int BytesAllocatedPerOperation { get; init; }
}

public record PercentilesDto {
    public required double P0 { get; init; }
    public required double P25 { get; init; }
    public required double P50 { get; init; }
    public required double P67 { get; init; }
    public required double P80 { get; init; }
    public required double P85 { get; init; }
    public required double P90 { get; init; }
    public required double P95 { get; init; }
    public required double P100 { get; init; }
}

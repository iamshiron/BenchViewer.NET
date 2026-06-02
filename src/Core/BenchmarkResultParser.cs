using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Text.Json;
using Shiron.BenchViewer.Data;

namespace Shiron.BenchViewer.Core;

public static class BenchmarkResultParser {
    public static async Task<IImmutableList<BenchmarkResultFileDto>> Parse(string artifactsDir, CancellationToken cancellationToken = default) {
        if (!Directory.Exists(artifactsDir)) throw new InvalidOperationException($"Results directory '{artifactsDir}' does not exist");

        var results = new ConcurrentBag<BenchmarkResultFileDto>();
        var tasks = new List<Task>();
        using var throttler = new SemaphoreSlim(10, 10);

        var files = Directory.EnumerateFiles(
            artifactsDir,
            "*-report-full-compressed.json",
            SearchOption.AllDirectories);

        foreach (var f in files) {
            await throttler.WaitAsync(cancellationToken);
            var processTask = Task.Run(async () => {
                try {
                    await using var stream = File.OpenRead(f);
                    var data = await JsonSerializer.DeserializeAsync<BenchmarkResultFileDataDto>(
                        stream,
                        cancellationToken: cancellationToken);

                    var dto = new BenchmarkResultFileDto {
                        FileName = Path.GetFileNameWithoutExtension(f),
                        FilePath = Path.GetFullPath(f),
                        Data = data ?? throw new InvalidOperationException($"Failed to deserialize '{f}'")
                    };

                    results.Add(dto);
                } finally {
                    // ReSharper disable once AccessToDisposedClosure
                    // Throttler is disposed when the process task completes and tasks are explicitly awaited
                    throttler.Release();
                }
            }, cancellationToken);

            tasks.Add(processTask);
        }

        await Task.WhenAll(tasks);
        return results.ToImmutableList();
    }
}

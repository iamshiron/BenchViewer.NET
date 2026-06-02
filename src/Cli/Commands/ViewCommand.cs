using System.Collections.Concurrent;
using System.ComponentModel;
using System.Text.Json;
using Shiron.BenchViewer.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shiron.BenchViewer.Cli.Commands;

public sealed class ViewCommand : AsyncCommand<ViewCommand.Settings> {
    public sealed class Settings : CommandSettings {
        [CommandArgument(0, "<results-directory>")]
        [Description("The directory containing the benchmark results")]
        public string ResultsDirectory { get; set; } = null!;
    }

    protected async override Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken) {
        var resultsDir = settings.ResultsDirectory;
        if (!Directory.Exists(resultsDir)) throw new InvalidOperationException($"Results directory '{resultsDir}' does not exist");

        var results = new ConcurrentBag<BenchmarkResultFileDto>();
        var tasks = new List<Task>();
        using var throttler = new SemaphoreSlim(10, 10);

        var files = Directory.EnumerateFiles(
            resultsDir,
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

        return 0;
    }
}

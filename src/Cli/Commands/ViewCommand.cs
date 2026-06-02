using System.Collections.Concurrent;
using System.ComponentModel;
using System.Text.Json;
using Shiron.BenchViewer.Core;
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
        var benchmarkResults = await BenchmarkResultParser.Parse(settings.ResultsDirectory, cancellationToken);

        if (benchmarkResults.Count == 0) {
            AnsiConsole.MarkupLine($"No benchmark results found in '{settings.ResultsDirectory}'");
            return 0;
        }

        AnsiConsole.WriteLine(
            $"Found {benchmarkResults.Count} benchmark result(s) with {benchmarkResults.Sum(b => b.Data.Benchmarks.Length)} a total of benchmark(s)");

        return 0;
    }
}

using System.ComponentModel;
using System.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shiron.BenchViewer.Cli.SelectionNodes;
using Shiron.BenchViewer.Core;
using Shiron.BenchViewer.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shiron.BenchViewer.Cli.Commands;

[Description("Executes a benchmark and generates reports")]
public sealed class ExecuteCommand : AsyncCommand<ExecuteCommand.Settings> {
    private const string SelectionClassPrefix = "Class - ";
    private const string SelectionMethodPrefix = "Method - ";
    private const string SelectionProjectPrefix = "Project - ";

    public sealed class Settings : CommandSettings {
        [CommandOption("-d|--dir")]
        [Description("The base directory to store the artifacts")]
        public string? Directory { get; init; }

        [CommandOption("-p|--project <project>")]
        [Description("The project files to execute")]
        public string[] ProjectFiles { get; init; } = [];

        [CommandOption("-s|--solution <solution>")]
        [Description("The solution file to execute")]
        public string? Solution { get; init; } = null;
    }

    protected async override Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken) {
        if (settings.ProjectFiles.Length == 0 && settings.Solution == null)
            throw new InvalidOperationException("Either project files or a solution file must be specified");

        try {
            var artifactsDir = settings.Directory ?? Path.Combine(Directory.GetCurrentDirectory(), "artifacts");

            var benchmarkRunner = new BenchmarkRunner();
            foreach (var projectFile in settings.ProjectFiles) {
                benchmarkRunner.AddProjectFile(projectFile);
            }
            if (settings.Solution != null) {
                await benchmarkRunner.AddSolutionFile(settings.Solution, cancellationToken);
            }

            AnsiConsole.WriteLine($"Found the following files:\n{string.Join(", ", benchmarkRunner.ProjectFiles)}");
            var prompt = new MultiSelectionPrompt<IBenchmarkSelectionNode>()
                .Title("Select benchmarks to run:")
                .PageSize(10)
                .InstructionsText(
                    "[grey](Press [blue]<space>[/] to toggle a benchmark, " +
                    "[green]<enter>[/] to accept)[/]")
                .UseConverter(node => node.DisplayName);

            var rootNode = prompt.AddChoice(new AllSelectionNode());
            foreach (var benchmarkProject in await benchmarkRunner.ResolveBenchmarks(cancellationToken)) {
                var projectNode = rootNode.AddChild(new ProjectSelectionNode(benchmarkProject));
                foreach (var benchmarkClass in benchmarkProject.Classes) {
                    var classNode = projectNode.AddChild(new ClassSelectionNode(benchmarkClass));
                    foreach (var method in benchmarkClass.Methods) {
                        classNode.AddChild(new MethodSelectionNode(method));
                    }
                }
            }

            var selectedBenchmarks = AnsiConsole.Prompt(prompt).OfType<MethodSelectionNode>();
            AnsiConsole.WriteLine($"Selected benchmarks: {string.Join(", ", selectedBenchmarks.Select(b => b.DisplayName))}");
        } catch (Exception e) {
            AnsiConsole.WriteException(e);
            throw;
        }

        return 0;
    }
}

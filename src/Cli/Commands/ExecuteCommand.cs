using System.ComponentModel;
using System.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shiron.BenchViewer.Core;
using Shiron.BenchViewer.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shiron.BenchViewer.Cli.Commands;

[Description("Executes a benchmark and generates reports")]
public sealed class ExecuteCommand : AsyncCommand<ExecuteCommand.Settings> {
    private const string SelectionClassPrefix = "Class - ";
    private const string SelectionMethodPrefix = "Method - ";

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
            var benchmarkRunner = new BenchmarkRunner();
            foreach (var projectFile in settings.ProjectFiles) {
                benchmarkRunner.AddProjectFile(projectFile);
            }
            if (settings.Solution != null) {
                await benchmarkRunner.AddSolutionFile(settings.Solution, cancellationToken);
            }

            AnsiConsole.WriteLine($"Found the following files:\n{string.Join(", ", benchmarkRunner.ProjectFiles)}");

            foreach (var projFile in benchmarkRunner.ProjectFiles) {
                var artifactsDir = settings.Directory ?? Path.Combine(Directory.GetCurrentDirectory(), "artifacts");

                AnsiConsole.WriteLine($"[Debug]: Project file: {projFile}");
                AnsiConsole.WriteLine($"[Debug]: Artifacts directory: {Path.GetFullPath(artifactsDir)}");

                if (!Directory.Exists(artifactsDir)) throw new InvalidOperationException($"Artifacts directory '{artifactsDir}' does not exist");
                if (!File.Exists(projFile)) throw new FileNotFoundException("Project file not found", projFile);

                var folder = Path.GetDirectoryName(projFile) ?? throw new InvalidOperationException("Failed to get project folder");

                AnsiConsole.WriteLine($"Compiling benchmarks for {projFile}...");
                var info = new ProcessStartInfo("dotnet", $"build {projFile}");
                info.WorkingDirectory = folder;
                info.CreateNoWindow = true;
                info.UseShellExecute = false;

                using var process = Process.Start(info);
                if (process == null) throw new InvalidOperationException("Failed to start process");
                await process.WaitForExitAsync(cancellationToken);

                if (process.ExitCode != 0) throw new InvalidOperationException($"Failed to compile project. Exit code: {process.ExitCode}");

                AnsiConsole.WriteLine($"Scanning benchmarks for {projFile}...");
                var benchmarkProjectDto = new BenchmarkProjectDto {
                    Name = Path.GetFileName(projFile).Replace(".csproj", ""),
                    ProjectFilePath = projFile,
                    Path = folder
                };

                var sourceFiles = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
                foreach (var file in sourceFiles) {
                    AnsiConsole.WriteLine($"Scanning {file}...");

                    var data = await File.ReadAllTextAsync(file, cancellationToken);
                    var tree = CSharpSyntaxTree.ParseText(data, cancellationToken: cancellationToken);
                    var root = tree.GetCompilationUnitRoot(cancellationToken);
                    var namespaces = root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>();

                    AnsiConsole.WriteLine($"[Debug]: Namespaces ({namespaces.Count()}): {string.Join(", ", namespaces.Select(n => n.Name.ToString()))}");

                    foreach (var n in namespaces) {
                        var classes = n.DescendantNodes().OfType<ClassDeclarationSyntax>();
                        foreach (var c in classes) {
                            var className = c.Identifier.ValueText;
                            var methods =
                                c.DescendantNodes().OfType<MethodDeclarationSyntax>()
                                    .Where(m => m.AttributeLists
                                        .SelectMany(al => al.Attributes)
                                        .Any(a => a.Name.ToString().Equals("Benchmark", StringComparison.OrdinalIgnoreCase))
                                    ).ToList();

                            if (methods.Count == 0) continue;
                            var benchmarkClassDto = new BenchmarkClassDto {
                                FullName = $"{n.Name}.{c.Identifier.ValueText}",
                                NamespaceName = n.Name.ToString(),
                                TypeName = c.Identifier.ValueText,
                                Methods = methods.Select(m => new BenchmarkMethodDto {
                                    FullName = $"{n.Name}.{c.Identifier.ValueText}.{m.Identifier.ValueText}",
                                    Name = m.Identifier.ValueText
                                }).ToList()
                            };

                            benchmarkProjectDto.Classes.Add(benchmarkClassDto);
                        }
                    }
                }

                AnsiConsole.WriteLine("Found benchmarks:");

                foreach (var benchmarkClass in benchmarkProjectDto.Classes) {
                    AnsiConsole.WriteLine($"Class: {benchmarkClass.FullName}");
                    foreach (var method in benchmarkClass.Methods) {
                        AnsiConsole.WriteLine($"  Method: {method.FullName}");
                    }
                }

                var prompt = new MultiSelectionPrompt<string>()
                    .Title("Select benchmarks to run:")
                    .PageSize(10)
                    .InstructionsText(
                        "[grey](Press [blue]<space>[/] to toggle a benchmark, " +
                        "[green]<enter>[/] to accept)[/]");

                var rootNode = prompt.AddChoice("All");
                foreach (var benchmarkClass in benchmarkProjectDto.Classes) {
                    var classNode = rootNode.AddChild($"{SelectionClassPrefix}{benchmarkClass.FullName}");
                    foreach (var method in benchmarkClass.Methods) {
                        classNode.AddChild($"{SelectionMethodPrefix}{method.FullName}");
                    }
                }

                var rawSelection = AnsiConsole.Prompt(prompt);
                AnsiConsole.WriteLine($"[Debug]: Raw selection: {string.Join(", ", rawSelection)}");

                var selectedBenchmarks = rawSelection
                    .Select(s => s.StartsWith(SelectionClassPrefix) ? s[SelectionClassPrefix.Length..] : s)
                    .Select(s => s.StartsWith(SelectionMethodPrefix) ? s[SelectionMethodPrefix.Length..] : s)
                    .ToArray();

                AnsiConsole.WriteLine($"Selected benchmarks: {string.Join(", ", selectedBenchmarks)}");

                AnsiConsole.WriteLine("Running benchmarks...");
                var benchmarkStartInfo = new ProcessStartInfo {
                    FileName = "dotnet",
                    Arguments =
                        $"run --project {projFile} -c Release -- --filter {string.Join(" ", selectedBenchmarks)} -e JSON --artifacts {artifactsDir}",
                    WorkingDirectory = folder,
                    CreateNoWindow = true,
                    UseShellExecute = false
                };

                var benchmarkProcess = Process.Start(benchmarkStartInfo);
                if (benchmarkProcess == null) throw new InvalidOperationException("Failed to start benchmark process");

                await benchmarkProcess.WaitForExitAsync(cancellationToken);
                if (benchmarkProcess.ExitCode != 0) throw new InvalidOperationException($"Failed to run benchmarks. Exit code: {benchmarkProcess.ExitCode}");

                var jsonFiles = benchmarkProjectDto.Classes.Select(c =>
                    Path.Combine(artifactsDir, "results", $"{benchmarkProjectDto.Name}.{c.TypeName}-report-full-compressed.json")
                ).Select(f => new Tuple<string, bool>(
                    f, File.Exists(f)
                ));

                foreach (var (file, exists) in jsonFiles) {
                    AnsiConsole.WriteLine($"[Debug]: File: '{file}', Exists: {exists}");
                }

                AnsiConsole.WriteLine("Done.");
            }
        } catch (Exception e) {
            AnsiConsole.WriteException(e);
            throw;
        }

        return 0;
    }
}

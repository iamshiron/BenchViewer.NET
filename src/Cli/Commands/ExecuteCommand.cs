using System.Diagnostics;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shiron.BenchViewer.Data;
using Spectre.Console;
using Spectre.Console.Cli;

namespace Shiron.BenchViewer.Cli.Commands;

public sealed class ExecuteCommand : AsyncCommand<ExecuteCommand.Settings> {
    public sealed class Settings : CommandSettings {
        [CommandArgument(0, "<project>")] public string Project { get; init; } = null!;
    }

    protected async override Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken) {
        var projFile = Path.Combine(Directory.GetCurrentDirectory(), settings.Project);
        if (!projFile.EndsWith(".csproj")) throw new ArgumentException("Project file must be a .csproj file", nameof(settings.Project));
        if (!File.Exists(projFile)) throw new FileNotFoundException("Project file not found", projFile);

        var folder = Path.GetDirectoryName(projFile);

        AnsiConsole.WriteLine($"Compiling benchmarks for {settings.Project}...");
        var info = new ProcessStartInfo("dotnet", $"build {projFile}");
        info.WorkingDirectory = folder;
        info.CreateNoWindow = true;
        info.UseShellExecute = false;

        using var process = Process.Start(info);
        if (process == null) throw new InvalidOperationException("Failed to start process");
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != 0) throw new InvalidOperationException($"Failed to compile project. Exit code: {process.ExitCode}");

        AnsiConsole.WriteLine($"Scanning benchmarks for {settings.Project}...");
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

                    AnsiConsole.WriteLine(benchmarkClassDto.ToString());
                    AnsiConsole.WriteLine(string.Join("\n", benchmarkClassDto.Methods));
                }
            }
        }

        return 0;
    }
}

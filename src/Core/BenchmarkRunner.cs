using System.Collections.Immutable;
using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Shiron.BenchViewer.Data;

namespace Shiron.BenchViewer.Core;

public partial class BenchmarkRunner {
    private readonly List<string> _projectFiles = [];
    public IReadOnlyList<string> ProjectFiles => _projectFiles;

    [GeneratedRegex(@"Project\(""[^""]+""\)\s*=\s*""[^""]+"",\s*""([^""]+\.(?:cs|fs|vb)proj)""")]
    private static partial Regex SolutionProjectRegex();

    public BenchmarkRunner AddProjectFile(string file) {
        if (!File.Exists(file)) throw new ArgumentException($"Project file '{file}' does not exist");
        _projectFiles.Add(Path.GetFullPath(file));
        return this;
    }

    public async Task AddSolutionFile(string file, CancellationToken cancellationToken = default) {
        if (!File.Exists(file)) throw new ArgumentException($"Solution file '{file}' does not exist");
        var slnDirectory = Path.GetDirectoryName(file) ?? string.Empty;

        if (file.EndsWith(".sln")) {
            var slnContent = await File.ReadAllTextAsync(file, cancellationToken);

            var projectPaths = SolutionProjectRegex().Matches(slnContent)
                .Select(match => match.Groups[1].Value)
                .Select(relativePath => Path.GetFullPath(Path.Combine(slnDirectory, relativePath)))
                .Where(File.Exists);

            foreach (var path in projectPaths) {
                AddProjectFile(path);
            }

            return;
        }
        if (file.EndsWith(".slnx")) {
            await using var stream = File.OpenRead(file);
            var document = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);

            var projectPaths = document.Descendants("Project")
                .Select(p => p.Attribute("Path")?.Value)
                .OfType<string>()
                .Select(p => Path.Combine(slnDirectory, p))
                .Where(File.Exists);

            foreach (var path in projectPaths) {
                AddProjectFile(path);
            }

            return;
        }

        throw new ArgumentException($"Solution file '{file}' is not a valid solution file. It must end with '.sln' or '.slnx'");
    }

    public async Task<IImmutableList<BenchmarkProjectDto>> ResolveBenchmarks(CancellationToken cancellationToken = default) {
        List<BenchmarkProjectDto> projects = [];

        foreach (var projFile in ProjectFiles) {
            var folder = Path.GetDirectoryName(projFile) ?? throw new InvalidOperationException($"Failed to get project folder for {projFile}");

            var benchmarkProjectDto = new BenchmarkProjectDto {
                Name = Path.GetFileName(projFile).Replace(".csproj", ""),
                ProjectFilePath = projFile,
                Path = folder
            };

            var sourceFiles = Directory.GetFiles(folder, "*.cs", SearchOption.AllDirectories);
            foreach (var file in sourceFiles) {
                var data = await File.ReadAllTextAsync(file, cancellationToken);
                var tree = CSharpSyntaxTree.ParseText(data, cancellationToken: cancellationToken);
                var root = tree.GetCompilationUnitRoot(cancellationToken);
                var namespaces = root.DescendantNodes().OfType<BaseNamespaceDeclarationSyntax>();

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
                            Project = benchmarkProjectDto
                        };

                        benchmarkClassDto.Methods.AddRange(methods.Select(m => new BenchmarkMethodDto {
                            FullName = $"{n.Name}.{c.Identifier.ValueText}.{m.Identifier.ValueText}",
                            Name = m.Identifier.ValueText,
                            Class = benchmarkClassDto
                        }));

                        benchmarkProjectDto.Classes.Add(benchmarkClassDto);
                    }
                }
            }

            projects.Add(benchmarkProjectDto);
        }

        return projects.ToImmutableList();
    }

    public async Task ExecuteBenchmarksAsync(IEnumerable<BenchmarkMethodDto> methods, string artifactsDir, CancellationToken cancellationToken = default) {
        Dictionary<BenchmarkProjectDto, List<BenchmarkMethodDto>> benchmarks = [];

        foreach (var method in methods) {
            if (!benchmarks.ContainsKey(method.Class.Project)) benchmarks.Add(method.Class.Project, []);
            benchmarks[method.Class.Project].Add(method);
        }

        foreach (var project in benchmarks.Keys) {
            var benchmarkMethods = benchmarks[project];

            var startInfo = new ProcessStartInfo {
                FileName = "dotnet",
                Arguments =
                    $"run --project {project.ProjectFilePath} -c Release -- --filter {string.Join(" ", benchmarkMethods.Select(m => m.FullName))} -e JSON --artifacts {artifactsDir}",
                UseShellExecute = false,
                WorkingDirectory = Directory.GetCurrentDirectory(),
                CreateNoWindow = true
            };

            using var process = Process.Start(startInfo);
            if (process == null) throw new InvalidOperationException($"Failed to start process for {project.ProjectFilePath}");

            await process.WaitForExitAsync(cancellationToken);
            if (process.ExitCode != 0) throw new InvalidOperationException($"Process for {project.ProjectFilePath} exited with code: {process.ExitCode}");
        }
    }
}

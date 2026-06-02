using System.Text.RegularExpressions;
using System.Xml.Linq;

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
}

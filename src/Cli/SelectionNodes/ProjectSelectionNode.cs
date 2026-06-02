using Shiron.BenchViewer.Data;

namespace Shiron.BenchViewer.Cli.SelectionNodes;

public record ProjectSelectionNode(BenchmarkProjectDto Project) : IBenchmarkSelectionNode {
    public string DisplayName => $"Project - {Project.Name}";
}

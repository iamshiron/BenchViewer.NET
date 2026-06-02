using Shiron.BenchViewer.Data;

namespace Shiron.BenchViewer.Cli.SelectionNodes;

public record MethodSelectionNode(BenchmarkMethodDto Method) : IBenchmarkSelectionNode {
    public string DisplayName => $"Method - {Method.FullName}";
}

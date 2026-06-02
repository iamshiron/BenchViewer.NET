using Shiron.BenchViewer.Data;

namespace Shiron.BenchViewer.Cli.SelectionNodes;

public record ClassSelectionNode(BenchmarkClassDto Class) : IBenchmarkSelectionNode {
    public string DisplayName => $"Class - {Class.FullName}";
}

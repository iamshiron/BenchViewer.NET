using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Running;

namespace Shiron.Benchviewer.Samples.Basic;

public static class Program {
    public static void Main(string[] args) {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}

[MemoryDiagnoser]
public class ListBenchmarks {
    private const int Size = 1000;

    [Benchmark(Baseline = true)]
    public List<int> AddWithCapacity() {
        var list = new List<int>(Size);
        for (var i = 0; i < Size; i++) {
            list.Add(i);
        }
        return list;
    }

    [Benchmark]
    public List<int> AddWithoutCapacity() {
        var list = new List<int>();
        for (var i = 0; i < Size; i++) {
            list.Add(i);
        }
        return list;
    }

    [Benchmark]
    public List<int> AddRange() {
        var list = new List<int>(Size);
        list.AddRange(Enumerable.Range(0, Size));
        return list;
    }

    [Benchmark]
    public int IterateFor() {
        var list = new List<int>(Size);
        for (var i = 0; i < Size; i++) {
            list.Add(i);
        }

        var sum = 0;
        for (var i = 0; i < list.Count; i++) {
            sum += list[i];
        }
        return sum;
    }

    [Benchmark]
    public int IterateForeach() {
        var list = new List<int>(Size);
        for (var i = 0; i < Size; i++) {
            list.Add(i);
        }

        var sum = 0;
        foreach (var item in list) {
            sum += item;
        }
        return sum;
    }

    [Benchmark]
    public int LinqSum() {
        var list = new List<int>(Size);
        for (var i = 0; i < Size; i++) {
            list.Add(i);
        }
        return list.Sum();
    }

    [Benchmark]
    public List<int> CollectionExpression() {
        List<int> list = [.. Enumerable.Range(0, Size)];
        return list;
    }

    [Benchmark]
    public List<int> RemoveAll() {
        var list = new List<int>(Size);
        for (var i = 0; i < Size; i++) {
            list.Add(i);
        }
        list.RemoveAll(i => i % 2 == 0);
        return list;
    }
}

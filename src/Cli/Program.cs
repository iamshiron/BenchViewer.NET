using Shiron.BenchViewer.Cli.Commands;
using Shiron.BenchViewer.Core;
using Spectre.Console.Cli;

var app = new CommandApp();
app.Configure(c => {
    c.SetApplicationName("benchviewer");
    c.SetApplicationVersion(BenchViewer.Version);

    c.AddCommand<ExecuteCommand>("execute");
    c.AddCommand<ViewCommand>("view");
});

await app.RunAsync(args);

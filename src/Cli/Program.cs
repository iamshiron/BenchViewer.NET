using Shiron.BenchViewer.Core;
using Spectre.Console.Cli;

var app = new CommandApp();
app.Configure(c => {
    c.SetApplicationName("benchviewer");
    c.SetApplicationVersion(BenchViewer.Version);
});

await app.RunAsync(args);

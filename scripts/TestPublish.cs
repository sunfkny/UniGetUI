#!/usr/bin/env dotnet
#:property PublishAot=false
#:include lib/Publish.cs
#:include lib/IntegrityTree.cs

using System.Diagnostics;
using static Publish;

if (args is ["--help"] or ["-h"])
{
    Console.WriteLine("dotnet run --file scripts/TestPublish.cs -- [--sdk VERSION] [--launch]");
    return;
}

await PublishAsync(Directory.GetCurrentDirectory(), args);

static async Task PublishAsync(string root, string[] arguments)
{
    var options = ParseOptions(arguments, release: false);
    string output = Directory.CreateTempSubdirectory("UniGetUI-test-").FullName;
    await PublishToAsync(root, output, options.Sdk);
    Console.WriteLine($"Test publish output: {output}");
    if (options.Launch)
    {
        using Process? app = Process.Start(new ProcessStartInfo(Path.Combine(output, "UniGetUI.exe"))
        {
            WorkingDirectory = output,
            UseShellExecute = true
        });
    }
}

#!/usr/bin/env dotnet
#:property PublishAot=false
#:include lib/Publish.cs
#:include lib/IntegrityTree.cs

using System.IO.Compression;
using System.Security.Cryptography;
using static Publish;

if (args is ["--help"] or ["-h"])
{
    Console.WriteLine("dotnet run --file scripts/Release.cs -- [--sdk VERSION] [--inno-compiler PATH]");
    return;
}

await CreateAsync(Directory.GetCurrentDirectory(), args);

static async Task CreateAsync(string root, string[] arguments)
{
    var options = ParseOptions(arguments, release: true);
    string? compiler = FindInnoSetupCompiler(options.InnoCompiler);
    await RunAsync(root, "dotnet", WithSdk(["test", "src/UniGetUI.sln", "--nologo", "-p:Platform=x64"], options.Sdk));

    DirectoryInfo workspace = Directory.CreateTempSubdirectory("UniGetUI-release-");
    try
    {
        string payload = Path.Combine(workspace.FullName, "app");
        await PublishToAsync(root, payload, options.Sdk, legacyExecutable: true);

        string archive = Path.Combine(workspace.FullName, "UniGetUI.x64.zip");
        ZipFile.CreateFromDirectory(payload, archive, CompressionLevel.Optimal, includeBaseDirectory: false);
        if (compiler is not null)
        {
            await RunAsync(root, compiler,
            [
                $"/DReleasePayload={payload}", $"--output-dir={workspace.FullName}",
                "--output-filename=UniGetUI.Installer", "UniGetUI.iss"
            ]);
        }
        else
        {
            Console.WriteLine("Inno Setup 7 was not found. The release will contain the ZIP archive.");
        }

        string output = Directory.CreateDirectory(Path.Combine(root, "output")).FullName;
        foreach (FileInfo artifact in workspace.GetFiles())
        {
            string destination = Path.Combine(output, artifact.Name);
            artifact.MoveTo(destination, overwrite: true);
            using FileStream stream = File.OpenRead(destination);
            Console.WriteLine($"{artifact.Name} SHA256: {Convert.ToHexString(SHA256.HashData(stream))}");
        }
    }
    finally
    {
        workspace.Delete(recursive: true);
    }
}

static string? FindInnoSetupCompiler(string? overridePath)
{
    if (overridePath is not null)
    {
        string path = Path.GetFullPath(overridePath);
        return File.Exists(path) ? path : throw new FileNotFoundException("Could not find ISCC.exe.", path);
    }

    string[] roots =
    [
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs"),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
        Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86)
    ];
    return roots.Where(root => !string.IsNullOrEmpty(root))
        .Select(root => Path.Combine(root, "Inno Setup 7", "ISCC.exe"))
        .Concat((Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(root => Path.Combine(root.Trim('"'), "ISCC.exe")))
        .FirstOrDefault(File.Exists);
}

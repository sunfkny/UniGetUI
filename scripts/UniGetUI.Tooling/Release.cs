using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;

namespace UniGetUI.Tooling;

internal static class Release
{
    private const string AppProject = "src/UniGetUI/UniGetUI.csproj";
    private const string ArchiveFile = "UniGetUI.x64.zip";

    public static async Task PublishAsync(string root, string[] arguments)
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

    public static async Task CreateAsync(string root, string[] arguments)
    {
        var options = ParseOptions(arguments, release: true);
        string? compiler = FindInnoSetupCompiler(options.InnoCompiler);
        await RunAsync(root, "dotnet", WithSdk(["test", "src/UniGetUI.sln", "--nologo", "-p:Platform=x64"], options.Sdk));

        DirectoryInfo workspace = Directory.CreateTempSubdirectory("UniGetUI-release-");
        try
        {
            string payload = Path.Combine(workspace.FullName, "app");
            await PublishToAsync(root, payload, options.Sdk, legacyExecutable: true);

            string archive = Path.Combine(workspace.FullName, ArchiveFile);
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

    private static async Task PublishToAsync(string root, string output, string? sdk, bool legacyExecutable = false)
    {
        await RunAsync(root, "dotnet", WithSdk(
            ["publish", AppProject, "--nologo", "-c", "Release", "-p:Platform=x64", "--output", output], sdk));
        if (legacyExecutable)
            File.Copy(Path.Combine(output, "UniGetUI.exe"), Path.Combine(output, "WingetUI.exe"));

        BuildFiles.GenerateIntegrityTree(output);
    }

    private static string[] WithSdk(string[] arguments, string? sdk) =>
        sdk is null ? arguments : [.. arguments, $"-p:CsWinRTWindowsMetadata={sdk}"];

    private static async Task RunAsync(string root, string executable, string[] arguments)
    {
        var startInfo = new ProcessStartInfo(executable) { WorkingDirectory = root };
        foreach (string argument in arguments)
            startInfo.ArgumentList.Add(argument);

        using Process process = Process.Start(startInfo)
            ?? throw new InvalidOperationException($"Could not start {executable}.");
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{executable} exited with code {process.ExitCode}.");
    }

    private static string? FindInnoSetupCompiler(string? overridePath)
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

    private static (string? Sdk, string? InnoCompiler, bool Launch) ParseOptions(string[] arguments, bool release)
    {
        string? sdk = null;
        string? innoCompiler = null;
        bool launch = false;
        for (int i = 0; i < arguments.Length; i++)
        {
            switch (arguments[i])
            {
                case "--sdk" when i + 1 < arguments.Length && Version.TryParse(arguments[i + 1], out _):
                    sdk = arguments[++i];
                    break;
                case "--inno-compiler" when release && i + 1 < arguments.Length:
                    innoCompiler = arguments[++i];
                    break;
                case "--launch" when !release:
                    launch = true;
                    break;
                default:
                    throw new ArgumentException($"Invalid option: {arguments[i]}");
            }
        }

        return (sdk, innoCompiler, launch);
    }
}

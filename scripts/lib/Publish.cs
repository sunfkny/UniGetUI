using System.Diagnostics;

internal static class Publish
{
    private const string AppProject = "src/UniGetUI/UniGetUI.csproj";

    public static async Task PublishToAsync(string root, string output, string? sdk, bool legacyExecutable = false)
    {
        await RunAsync(root, "dotnet", WithSdk(
            ["publish", AppProject, "--nologo", "-c", "Release", "-p:Platform=x64", "--output", output], sdk));
        if (legacyExecutable)
            File.Copy(Path.Combine(output, "UniGetUI.exe"), Path.Combine(output, "WingetUI.exe"));

        IntegrityTree.Generate(output);
    }

    public static string[] WithSdk(string[] arguments, string? sdk) =>
        sdk is null ? arguments : [.. arguments, $"-p:CsWinRTWindowsMetadata={sdk}"];

    public static async Task RunAsync(string root, string executable, string[] arguments)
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

    public static (string? Sdk, string? InnoCompiler, bool Launch) ParseOptions(string[] arguments, bool release)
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

#!/usr/bin/env dotnet
#:property PublishAot=false

using System.Text.Json;

if (args.Length is < 1 or > 2)
{
    Console.Error.WriteLine("Usage: build-info FILE [COMMIT]");
    return 1;
}

GenerateBuildInfo(args[0], args.ElementAtOrDefault(1) ?? "");
return 0;

static void GenerateBuildInfo(string path, string commitId)
{
    static string ReadLiteral(string name, string fallback)
    {
        string? value = Environment.GetEnvironmentVariable(name);
        return JsonSerializer.Serialize(string.IsNullOrEmpty(value) ? fallback : value);
    }

    string clientId = ReadLiteral("GH_UGUI_CLIENT_ID", "CLIENT_ID_UNSET");
    string clientSecret = ReadLiteral("GH_UGUI_CLIENT_SECRET", "CLIENT_SECRET_UNSET");
    string commit = JsonSerializer.Serialize(commitId);
    string destination = Path.GetFullPath(path);
    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
    string source = $$"""
        [assembly: System.Reflection.AssemblyMetadata("CommitId", {{commit}})]

        namespace UniGetUI.Services;

        internal static class BuildInfo
        {
            public const string CommitId = {{commit}};
        }

        internal static partial class Secrets
        {
            public static partial string GetGitHubClientId() => {{clientId}};
            public static partial string GetGitHubClientSecret() => {{clientSecret}};
        }
        """;

    if (!File.Exists(destination) || File.ReadAllText(destination) != source)
        File.WriteAllText(destination, source);
}

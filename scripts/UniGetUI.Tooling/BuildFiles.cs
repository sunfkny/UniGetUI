using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace UniGetUI.Tooling;

internal static class BuildFiles
{
    private const string IntegrityFileName = "IntegrityTree.json";
    private static readonly JsonSerializerOptions IndentedJson = new() { WriteIndented = true };

    public static void GenerateIntegrityTree(string directory)
    {
        string root = Path.GetFullPath(directory);
        string output = Path.Combine(root, IntegrityFileName);
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).Equals(IntegrityFileName, StringComparison.OrdinalIgnoreCase))
                continue;

            using FileStream stream = File.OpenRead(file);
            string relativePath = Path.GetRelativePath(root, file).Replace('\\', '/');
            hashes.Add(relativePath, Convert.ToHexString(MD5.HashData(stream)).ToLowerInvariant());
        }

        File.WriteAllText(output, JsonSerializer.Serialize(hashes, IndentedJson));
        Console.WriteLine($"Wrote {output}");
    }

    public static void GenerateSecrets(string path)
    {
        static string ReadLiteral(string name, string fallback)
        {
            string? value = Environment.GetEnvironmentVariable(name);
            return JsonSerializer.Serialize(string.IsNullOrEmpty(value) ? fallback : value);
        }

        string clientId = ReadLiteral("GH_UGUI_CLIENT_ID", "CLIENT_ID_UNSET");
        string clientSecret = ReadLiteral("GH_UGUI_CLIENT_SECRET", "CLIENT_SECRET_UNSET");
        string destination = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        string source = $$"""
            namespace UniGetUI.Services;

            internal static partial class Secrets
            {
                public static partial string GetGitHubClientId() => {{clientId}};
                public static partial string GetGitHubClientSecret() => {{clientSecret}};
            }
            """;

        if (!File.Exists(destination) || File.ReadAllText(destination) != source)
            File.WriteAllText(destination, source);
    }

    public static void UpdateVersion(string root, string display, string assembly, bool beta)
    {
        if (!Regex.IsMatch(display, @"^[0-9]+(?:\.[0-9]+){2}(?:[-+][0-9A-Za-z.-]+)*$")
            || !Version.TryParse(assembly, out Version? parsed) || parsed.Revision < 0)
        {
            throw new ArgumentException("Expected a display version such as 3.3.7 and a four-part assembly version such as 3.3.7.0.");
        }

        string buildNumberPath = Path.Combine(root, "scripts", "BuildNumber");
        int build = checked(int.Parse(File.ReadAllText(buildNumberPath), CultureInfo.InvariantCulture) + 1);
        string applicationName = beta ? "UniGetUI (PreRelease)" : "UniGetUI";
        var files = new Dictionary<string, string>
        {
            [buildNumberPath] = build.ToString(CultureInfo.InvariantCulture),
            [Path.Combine(root, "src/UniGetUI.Core.Data/CoreData.cs")] = ReadUpdated(root, "src/UniGetUI.Core.Data/CoreData.cs",
                ("""(?<=VersionName = ")[^"]+""", display),
                (@"(?<=BuildNumber = )\d+", build.ToString(CultureInfo.InvariantCulture))),
            [Path.Combine(root, "src/SharedAssemblyInfo.cs")] = ReadUpdated(root, "src/SharedAssemblyInfo.cs",
                ("""(?<=AssemblyVersion\(")[^"]+""", assembly),
                ("""(?<=AssemblyFileVersion\(")[^"]+""", assembly),
                ("""(?<=AssemblyInformationalVersion\(")[^"]+""", display)),
            [Path.Combine(root, "src/UniGetUI/app.manifest")] = ReadUpdated(root, "src/UniGetUI/app.manifest",
                ("""(?<=version= ")[^"]+""", assembly)),
            [Path.Combine(root, "UniGetUI.iss")] = ReadUpdated(root, "UniGetUI.iss",
                ("""(?<=#define MyAppVersion ")[^"]+""", display),
                (@"(?<=VersionInfoVersion=)[^\r\n]+", assembly),
                ("""(?<=UninstallDisplayName=")[^"]+""", applicationName))
        };

        foreach (var (file, content) in files)
            File.WriteAllText(file, content, new UTF8Encoding(false));

        Console.WriteLine($"Version {display}, assembly {assembly}, build {build}");
    }

    private static string ReadUpdated(string root, string path, params (string Pattern, string Value)[] replacements)
    {
        string text = Encoding.UTF8.GetString(File.ReadAllBytes(Path.Combine(root, path)));
        foreach (var (pattern, value) in replacements)
        {
            var regex = new Regex(pattern);
            if (regex.Matches(text).Count != 1)
                throw new InvalidDataException($"Could not find a unique version field in {path}.");

            text = regex.Replace(text, _ => value);
        }

        return text;
    }
}

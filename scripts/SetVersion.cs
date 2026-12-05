#!/usr/bin/env dotnet
#:property PublishAot=false

using System.Text;
using System.Text.RegularExpressions;

return VersionFiles.Run(args);

internal static class VersionFiles
{
    private const string CoreDataFile = "src/UniGetUI.Core.Data/CoreData.cs";
    private const string DisplayVersionPattern = """(?<=VersionName = ")[^"]+""";

    public static int Run(string[] args)
    {
        string root = Directory.GetCurrentDirectory();
        try
        {
            switch (args)
            {
                case ["--bump", var level]:
                    BumpVersion(root, level);
                    return 0;
                case [var version] when !version.StartsWith('-'):
                    UpdateVersion(root, version);
                    return 0;
                default:
                    Console.Error.WriteLine("Usage: set-version VERSION | --bump major|minor|patch");
                    return 1;
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    public static void BumpVersion(string root, string level)
    {
        string source = File.ReadAllText(Path.Combine(root, CoreDataFile));
        Version current = ParseVersion(Regex.Match(source, DisplayVersionPattern).Value);
        string version = (level switch
        {
            "major" => new Version(current.Major + 1, 0, 0),
            "minor" => new Version(current.Major, current.Minor + 1, 0),
            "patch" => new Version(current.Major, current.Minor, current.Build + 1),
            _ => throw new ArgumentException("Expected --bump major, minor, or patch.")
        }).ToString();
        UpdateVersion(root, version);
        Console.WriteLine("After committing the version changes, run:");
        Console.WriteLine($"  git tag v{version}");
        Console.WriteLine($"  git push origin v{version}");
    }

    public static void UpdateVersion(string root, string display)
    {
        Version version = ParseVersion(display);
        string assembly = new Version(version.Major, version.Minor, version.Build, 0).ToString();
        var files = new Dictionary<string, string>
        {
            [Path.Combine(root, CoreDataFile)] = ReadUpdated(root, CoreDataFile, (DisplayVersionPattern, display)),
            [Path.Combine(root, "src/SharedAssemblyInfo.cs")] = ReadUpdated(root, "src/SharedAssemblyInfo.cs",
                ("""(?<=AssemblyVersion\(")[^"]+""", assembly),
                ("""(?<=AssemblyFileVersion\(")[^"]+""", assembly),
                ("""(?<=AssemblyInformationalVersion\(")[^"]+""", display)),
            [Path.Combine(root, "src/UniGetUI/app.manifest")] = ReadUpdated(root, "src/UniGetUI/app.manifest",
                ("""(?<=version= ")[^"]+""", assembly)),
            [Path.Combine(root, "UniGetUI.iss")] = ReadUpdated(root, "UniGetUI.iss",
                ("""(?<=#define MyAppVersion ")[^"]+""", display),
                (@"(?<=VersionInfoVersion=)[^\r\n]+", assembly))
        };

        foreach (var (file, content) in files)
            File.WriteAllText(file, content, new UTF8Encoding(false));

        Console.WriteLine($"Version {display}");
    }

    private static Version ParseVersion(string value)
    {
        if (!Regex.IsMatch(value, @"^[0-9]+(?:\.[0-9]+){2}$") || !Version.TryParse(value, out Version? version)
            || version.Major >= ushort.MaxValue || version.Minor >= ushort.MaxValue || version.Build >= ushort.MaxValue)
        {
            throw new ArgumentException($"Expected a version in MAJOR.MINOR.PATCH format. Received \"{value}\".");
        }

        return version;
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

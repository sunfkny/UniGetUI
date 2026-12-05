using System.Text.Json;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace UniGetUI.Tooling;

internal static class RepositoryMaintenance
{
    private const string LanguageDirectory = "src/UniGetUI.Core.LanguageEngine/Assets/Languages";
    private const string CreditsKey = "0 0 0 Contributors, please add your names/usernames separated by comas (for credit purposes). DO NOT Translate this entry";
    private static readonly Regex FormatItem = new(@"\{\s*([a-zA-Z0-9]+)\s*(?=[,}])");
    private static readonly Regex TranslatedCall = new("""\b(?:Translate|AutoTranslated)\s*\(\s*"((?:\\.|[^"\\])*)["]""");
    private static readonly HashSet<string> TranslatedAttributes =
        new(["Text", "ButtonText", "CheckboxText", "WarningText", "UnderText", "Placeholder"], StringComparer.Ordinal);

    public static async Task UpdateContributorsAsync(string root)
    {
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("UniGetUI-Tooling");
        List<string> contributors = [];
        for (int page = 1; ; page++)
        {
            string url = $"https://api.github.com/repos/sunfkny/UniGetUI/contributors?anon=1&per_page=100&page={page}";
            using Stream response = await http.GetStreamAsync(url);
            using JsonDocument document = await JsonDocument.ParseAsync(response);
            foreach (JsonElement item in document.RootElement.EnumerateArray())
            {
                if (item.TryGetProperty("type", out JsonElement type) && type.GetString() == "User"
                    && item.TryGetProperty("login", out JsonElement value) && value.GetString() is { Length: > 0 } login)
                {
                    contributors.Add(login.Equals("marticliment", StringComparison.OrdinalIgnoreCase) ? "Martí Climent" : login);
                }
            }

            if (document.RootElement.GetArrayLength() < 100)
                break;
        }

        if (contributors.Count == 0)
            throw new InvalidDataException("GitHub returned no contributors.");

        File.WriteAllLines(Path.Combine(root, "src/UniGetUI.Core.Data/Assets/Data/Contributors.list"),
            contributors.Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public static void ReportTranslations(string root)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var sourceOptions = new EnumerationOptions
        {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        foreach (string project in Directory.EnumerateDirectories(Path.Combine(root, "src")))
        {
            if (!Directory.EnumerateFiles(project, "*.csproj").Any())
                continue;

            foreach (string source in Directory.EnumerateFiles(project, "*", sourceOptions))
            {
                string[] parts = Path.GetRelativePath(project, source).Split(Path.DirectorySeparatorChar);
                if (parts.Any(part => part is "bin" or "obj" or "Generated Files"))
                    continue;

                if (source.EndsWith(".cs", StringComparison.Ordinal))
                {
                    foreach (Match match in TranslatedCall.Matches(File.ReadAllText(source)))
                        keys.Add(Regex.Unescape(match.Groups[1].Value));
                }
                else if (source.EndsWith(".xaml", StringComparison.Ordinal))
                {
                    foreach (XElement element in XDocument.Load(source).Descendants())
                    {
                        if (!element.Name.NamespaceName.StartsWith("using:", StringComparison.Ordinal))
                            continue;

                        foreach (XAttribute attribute in element.Attributes())
                        {
                            if (TranslatedAttributes.Contains(attribute.Name.LocalName)
                                && !attribute.Value.StartsWith('{') && attribute.Value.Length > 0)
                                keys.Add(attribute.Value);
                        }
                    }
                }
            }
        }

        using var english = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, LanguageDirectory, "lang_en.json")));
        var bundledKeys = english.RootElement.EnumerateObject().Select(property => property.Name)
            .Where(key => key != CreditsKey).ToHashSet(StringComparer.Ordinal);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            not_used = bundledKeys.Except(keys).Order(StringComparer.Ordinal),
            not_translated = keys.Except(bundledKeys).Order(StringComparer.Ordinal)
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    public static bool VerifyTranslations(string root)
    {
        bool valid = true;
        foreach (string file in Directory.EnumerateFiles(Path.Combine(root, LanguageDirectory), "lang_*.json"))
        {
            using var document = JsonDocument.Parse(File.ReadAllText(file));
            foreach (JsonProperty property in document.RootElement.EnumerateObject())
            {
                if (property.Value.ValueKind != JsonValueKind.String || property.Value.GetString() is not { Length: > 0 } translated)
                    continue;

                var translatedFields = FormatItem.Matches(translated).Cast<Match>()
                    .Select(match => match.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
                foreach (string field in FormatItem.Matches(property.Name).Cast<Match>()
                    .Select(match => match.Groups[1].Value).Distinct(StringComparer.Ordinal))
                {
                    if (translatedFields.Contains(field))
                        continue;

                    Console.Error.WriteLine($"{Path.GetFileName(file)}: {JsonSerializer.Serialize(property.Name)} is missing field {field}");
                    valid = false;
                }
            }
        }

        return valid;
    }
}

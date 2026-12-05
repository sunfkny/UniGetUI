#!/usr/bin/env dotnet
#:property PublishAot=false

using System.Text.Json;

await UpdateContributorsAsync(Directory.GetCurrentDirectory());

static async Task UpdateContributorsAsync(string root)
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

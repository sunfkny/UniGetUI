using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using UniGetUI.Core.Data;
using UniGetUI.Core.Logging;
using UniGetUI.Core.SettingsEngine;
using UniGetUI.Core.Tools;

namespace UniGetUI.Core.IconEngine
{
    /// <summary>
    /// This class represents the structure of the icon and screenshot database. It is used to deserialize the JSON data.
    /// </summary>
    public class IconDatabase
    {
        public struct IconCount
        {
            public int PackagesWithIconCount = 0;
            public int TotalScreenshotCount = 0;
            public int PackagesWithScreenshotCount = 0;
            public IconCount() { }
        }


        private static IconDatabase? __instance;
        public static IconDatabase Instance
        {
            get => __instance ??= new();
        }

        /// <summary>
        /// The icon and screenshot database
        /// </summary>
        private Dictionary<string, IconScreenshotDatabase_v2.PackageIconAndScreenshots> IconDatabaseData = [];
        private IconCount __icon_count = new();

        private const string DatabaseFileName = "screenshot-database-v2.json";

        private static Uri GetDatabaseUri() =>
            ProjectRepository.GetUri($"raw/refs/heads/main/WebBasedData/{DatabaseFileName}");

        private static string GetCachePath(Uri source)
        {
            string hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source.AbsoluteUri)));
            return Path.Join(CoreData.UniGetUICacheDirectory_Data, $"Icon Database {hash}.json");
        }

        public async Task LoadIconAndScreenshotsDatabaseAsync()
        {
            string bundledFile = Path.Join(CoreData.UniGetUIExecutableDirectory, "Assets", DatabaseFileName);
            string cacheFile = GetCachePath(GetDatabaseUri());
            if (File.Exists(cacheFile) && await TryLoadFileAsync(cacheFile))
                return;

            await TryLoadFileAsync(bundledFile);
        }

        public async Task RefreshFromRepositoryAsync()
        {
            try
            {
                Uri source = GetDatabaseUri();
                using HttpClient client = new(CoreTools.GenericHttpClientParameters)
                {
                    Timeout = TimeSpan.FromSeconds(10)
                };
                client.DefaultRequestHeaders.UserAgent.ParseAdd(CoreData.UserAgentString);
                string json = await client.GetStringAsync(source);
                ApplyDatabase(json);
                await File.WriteAllTextAsync(GetCachePath(source), json);
            }
            catch (Exception ex)
            {
                Logger.Warn("Failed to refresh the repository icon and screenshot database");
                Logger.Warn(ex);
            }
        }

        private async Task<bool> TryLoadFileAsync(string path)
        {
            try
            {
                ApplyDatabase(await File.ReadAllTextAsync(path));
                return true;
            }
            catch (Exception ex)
            {
                Logger.Warn($"Failed to read icon and screenshot database from {path}");
                Logger.Warn(ex);
                return false;
            }
        }

        private void ApplyDatabase(string json)
        {
            var data = JsonSerializer.Deserialize<IconScreenshotDatabase_v2>(json, SerializationHelpers.DefaultOptions);
            IconDatabaseData = data.icons_and_screenshots ?? throw new JsonException("The icon and screenshot database has no entries.");
            __icon_count = new IconCount
            {
                PackagesWithIconCount = data.package_count.packages_with_icon,
                PackagesWithScreenshotCount = data.package_count.packages_with_screenshot,
                TotalScreenshotCount = data.package_count.total_screenshots,
            };
        }

        public string? GetIconUrlForId(string id)
        {
            if (IconDatabaseData.TryGetValue(id, out var value) && !string.IsNullOrEmpty(value.icon))
            {
                return value.icon;
            }

            return null;
        }

        public string[] GetScreenshotsUrlForId(string id)
        {
            return IconDatabaseData.TryGetValue(id, out var value) ? value.images?.ToArray() ?? [] : [];
        }

        public IconCount GetIconCount()
        {
            return __icon_count;
        }

    }
}

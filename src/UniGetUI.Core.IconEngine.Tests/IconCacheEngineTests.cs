using System.Security.Cryptography;
using UniGetUI.Core.Data;
using UniGetUI.Tests;

namespace UniGetUI.Core.IconEngine.Tests
{
    public static class IconCacheEngineTests
    {
        private static readonly byte[] Icon = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "icon.png"));
        private static readonly byte[] AlternateIcon = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "icon_old.png"));

        private static LoopbackHttpServer CreateServer() => new(new Dictionary<string, byte[]>
        {
            ["icon.png"] = Icon,
            ["icon_old.png"] = AlternateIcon
        });

        [Fact]
        public static void TestCacheEngineForSha256()
        {
            using var server = CreateServer();
            Uri ICON_1 = server.GetUri("icon.png");
            byte[] HASH_1 = SHA256.HashData(Icon);
            Uri ICON_2 = server.GetUri("icon_old.png");
            byte[] HASH_2 = SHA256.HashData(AlternateIcon);

            string managerName = "TestManager";
            string packageId = "Package55";

            string extension = ICON_1.ToString().Split(".")[^1];
            string expectedFile = Path.Join(CoreData.UniGetUICacheDirectory_Icons, managerName, packageId, $"icon.{extension}");
            if (File.Exists(expectedFile))
            {
                File.Delete(expectedFile);
            }

            // Download a hashed icon
            CacheableIcon icon = new(ICON_1, HASH_1);
            string? path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            DateTime oldModificationDate = File.GetLastWriteTime(path);

            // Test the same icon, modification date shouldn't change
            icon = new CacheableIcon(ICON_1, HASH_1);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            DateTime newModificationDate = File.GetLastWriteTime(path);

            Assert.Equal(oldModificationDate, newModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            // Attempt to retrieve a different icon. The modification date SHOULD have changed
            icon = new CacheableIcon(ICON_2, HASH_2);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            DateTime newIconModificationDate = File.GetLastWriteTime(path);

            Assert.NotEqual(oldModificationDate, newIconModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            // Give an invalid hash: The icon should not be cached not returned
            icon = new CacheableIcon(ICON_2, HASH_1);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.Null(path);
            Assert.False(File.Exists(path));
        }

        [Fact]
        public static void TestCacheEngineForPackageVersion()
        {
            using var server = CreateServer();
            Uri URI = server.GetUri("icon.png");
            string VERSION = "v3.01";
            string MANAGER_NAME = "TestManager";
            string PACKAGE_ID = "Package2";

            string extension = URI.ToString().Split(".")[^1];
            string expectedFile = Path.Join(CoreData.UniGetUICacheDirectory_Icons, MANAGER_NAME, PACKAGE_ID, $"icon.{extension}");
            if (File.Exists(expectedFile))
            {
                File.Delete(expectedFile);
            }

            // Download an icon through version verification
            CacheableIcon icon = new(URI, VERSION);
            string? path = IconCacheEngine.GetCacheOrDownloadIcon(icon, MANAGER_NAME, PACKAGE_ID, 0);
            Assert.NotNull(path);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            DateTime oldModificationDate = File.GetLastWriteTime(path);

            // Test the same version, the icon should not get touched
            icon = new CacheableIcon(URI, VERSION);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, MANAGER_NAME, PACKAGE_ID, 0);
            Assert.NotNull(path);
            DateTime newModificationDate = File.GetLastWriteTime(path);

            Assert.Equal(oldModificationDate, newModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            // Test a new version, the icon should be downloaded again
            icon = new CacheableIcon(URI, VERSION + "-beta0");
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, MANAGER_NAME, PACKAGE_ID, 0);
            Assert.NotNull(path);
            DateTime newNewModificationDate = File.GetLastWriteTime(path);

            Assert.Equal(oldModificationDate, newNewModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));
        }

        [Fact]
        public static void TestCacheEngineForIconUri()
        {
            using var server = CreateServer();
            Uri URI_1 = server.GetUri("icon.png");
            Uri URI_2 = server.GetUri("icon_old.png");
            string managerName = "TestManager";
            string packageId = "Package12";

            string extension = URI_1.ToString().Split(".")[^1];
            string expectedFile = Path.Join(CoreData.UniGetUICacheDirectory_Icons, managerName, packageId, $"icon.{extension}");
            if (File.Exists(expectedFile))
            {
                File.Delete(expectedFile);
            }

            // Download an icon through URI verification
            CacheableIcon icon = new(URI_1);
            string? path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            DateTime oldModificationDate = File.GetLastWriteTime(path);

            // Test the same URI, the icon should not get touched
            icon = new CacheableIcon(URI_1);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            DateTime newModificationDate = File.GetLastWriteTime(path);

            Assert.Equal(oldModificationDate, newModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            // Test a new URI, the icon should be downloaded again
            icon = new CacheableIcon(URI_2);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            DateTime newNewModificationDate = File.GetLastWriteTime(path);

            Assert.NotEqual(oldModificationDate, newNewModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));
        }

        [Fact]
        public static void TestCacheEngineForPackageSize()
        {
            using var server = CreateServer();
            Uri ICON_1 = server.GetUri("icon.png");
            int ICON_1_SIZE = Icon.Length;
            Uri ICON_2 = server.GetUri("icon_old.png");
            int ICON_2_SIZE = AlternateIcon.Length;
            string managerName = "TestManager";
            string packageId = "Package3";

            // Clear any cache for reproducible data
            string extension = ICON_1.ToString().Split(".")[^1];
            string expectedFile = Path.Join(CoreData.UniGetUICacheDirectory_Icons, managerName, packageId, $"icon.{extension}");
            if (File.Exists(expectedFile))
            {
                File.Delete(expectedFile);
            }

            // Cache an icon
            CacheableIcon icon = new(ICON_1, ICON_1_SIZE);
            string? path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            DateTime oldModificationDate = File.GetLastWriteTime(path);

            // Attempt to retrieve the same icon again.
            icon = new CacheableIcon(ICON_1, ICON_1_SIZE);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            DateTime newModificationDate = File.GetLastWriteTime(path);

            // The modification date shouldn't have changed
            Assert.Equal(oldModificationDate, newModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            // Attempt to retrieve a different icon. The modification date SHOULD have changed
            icon = new CacheableIcon(ICON_2, ICON_2_SIZE);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.NotNull(path);
            DateTime newIconModificationDate = File.GetLastWriteTime(path);

            Assert.NotEqual(oldModificationDate, newIconModificationDate);
            Assert.Equal(expectedFile, path);
            Assert.True(File.Exists(path));

            // Give an invalid size: The icon should not be cached not returned
            icon = new CacheableIcon(ICON_1, ICON_1_SIZE + 1);
            path = IconCacheEngine.GetCacheOrDownloadIcon(icon, managerName, packageId, 0);
            Assert.Null(path);
            Assert.False(File.Exists(path));
        }
    }
}

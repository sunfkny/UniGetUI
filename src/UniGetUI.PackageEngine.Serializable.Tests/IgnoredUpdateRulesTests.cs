using UniGetUI.Core.Data;
using UniGetUI.PackageEngine.Classes.Packages.Classes;

namespace UniGetUI.PackageEngine.Serializable.Tests;

[CollectionDefinition(nameof(IgnoredUpdateRulesTests), DisableParallelization = true)]
public sealed class IgnoredUpdateRulesCollection { }

[Collection(nameof(IgnoredUpdateRulesTests))]
public sealed class IgnoredUpdateRulesTests : IDisposable
{
    private readonly DirectoryInfo _settingsDirectory = Directory.CreateTempSubdirectory();
    private readonly string _id = Guid.NewGuid().ToString();

    public IgnoredUpdateRulesTests()
    {
        CoreData.TEST_DataDirectoryOverride = _settingsDirectory.FullName;
    }

    [Theory]
    [InlineData("< 0.6.65", "0.6.64", true)]
    [InlineData("< 0.6.65", "v0.6.64", true)]
    [InlineData("< 0.6.65", "0.6.65", false)]
    [InlineData("< 0.6.65", "0.6.66", false)]
    [InlineData("< 0.6.65", "*", false)]
    [InlineData("< invalid", "0.6.64", false)]
    [InlineData("<2099-01-01", "0.6.64", true)]
    [InlineData("<2000-01-01", "0.6.64", false)]
    [InlineData("*", "0.6.64", true)]
    [InlineData("0.6.65", "0.6.65", true)]
    public void MatchesSavedRule(string rule, string version, bool expected)
    {
        IgnoredUpdatesDatabase.Add(_id, rule);

        Assert.Equal(expected, IgnoredUpdatesDatabase.HasUpdatesIgnored(_id, version));
    }

    public void Dispose()
    {
        if (IgnoredUpdatesDatabase.GetIgnoredVersion(_id) is not null)
            IgnoredUpdatesDatabase.Remove(_id);

        CoreData.TEST_DataDirectoryOverride = null;
        _settingsDirectory.Delete(recursive: true);
    }
}

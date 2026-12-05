namespace UniGetUI.Core.SettingsEngine;

public static class ProjectRepository
{
    public const string DefaultUrl = "https://github.com/sunfkny/UniGetUI";

    public static Uri GetUri(string relativePath = "")
    {
        string url = Settings.GetValue(Settings.K.ProjectRepositoryUrl).Trim();
        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? repository)
            || (repository.Scheme != Uri.UriSchemeHttps && repository.Scheme != Uri.UriSchemeHttp)
            || string.IsNullOrEmpty(repository.Host)
            || repository.UserInfo.Length != 0
            || repository.Query.Length != 0
            || repository.Fragment.Length != 0)
        {
            url = DefaultUrl;
        }

        return new Uri(url.TrimEnd('/') + "/" + relativePath);
    }
}

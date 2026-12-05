namespace UniGetUI.Tooling;

internal static class Program
{
    private static async Task<int> Main(string[] args)
    {
        try
        {
            switch (args)
            {
                case ["integrity", var directory]:
                    BuildFiles.GenerateIntegrityTree(directory);
                    return 0;
                case ["secrets", var path]:
                    BuildFiles.GenerateSecrets(path);
                    return 0;
                case [] or ["--help"] or ["help"]:
                    ShowHelp();
                    return 0;
            }

            string root = FindRepository();
            switch (args)
            {
                case ["test-publish", .. var publishOptions]:
                    await Release.PublishAsync(root, publishOptions);
                    return 0;
                case ["release", .. var releaseOptions]:
                    await Release.CreateAsync(root, releaseOptions);
                    return 0;
                case ["version", var display, var assembly]:
                    BuildFiles.UpdateVersion(root, display, assembly, beta: false);
                    return 0;
                case ["version", var display, var assembly, "--beta"]:
                    BuildFiles.UpdateVersion(root, display, assembly, beta: true);
                    return 0;
                case ["contributors"]:
                    await RepositoryMaintenance.UpdateContributorsAsync(root);
                    return 0;
                case ["translations", "report"]:
                    RepositoryMaintenance.ReportTranslations(root);
                    return 0;
                case ["translations", "verify"]:
                    return RepositoryMaintenance.VerifyTranslations(root) ? 0 : 1;
            }

            ShowHelp();
            return 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.Message);
            return 1;
        }
    }

    private static string FindRepository()
    {
        foreach (string location in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
        {
            for (DirectoryInfo? directory = new(location); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "UniGetUI.iss")))
                    return directory.FullName;
            }
        }

        throw new DirectoryNotFoundException("Could not find the UniGetUI repository.");
    }

    private static void ShowHelp() => Console.WriteLine("""
        dotnet run --project scripts/UniGetUI.Tooling -- <command>
          release [--sdk VERSION] [--inno-compiler PATH]
          test-publish [--sdk VERSION] [--launch]
          version DISPLAY_VERSION ASSEMBLY_VERSION [--beta]
          integrity DIRECTORY
          contributors
          translations report
          translations verify
        """);
}

using System.Security.Cryptography;
using System.Text.Json;

internal static class IntegrityTree
{
    private const string FileName = "IntegrityTree.json";

    public static void Generate(string directory)
    {
        string root = Path.GetFullPath(directory);
        string output = Path.Combine(root, FileName);
        var hashes = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
        {
            if (Path.GetFileName(file).Equals(FileName, StringComparison.OrdinalIgnoreCase))
                continue;

            using FileStream stream = File.OpenRead(file);
            string relativePath = Path.GetRelativePath(root, file).Replace('\\', '/');
            hashes.Add(relativePath, Convert.ToHexString(MD5.HashData(stream)).ToLowerInvariant());
        }

        File.WriteAllText(output, JsonSerializer.Serialize(hashes, new JsonSerializerOptions { WriteIndented = true }));
        Console.WriteLine($"Wrote {output}");
    }
}

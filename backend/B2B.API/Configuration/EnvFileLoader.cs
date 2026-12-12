namespace B2B.API.Configuration;

/// <summary>
/// .env dosyasındaki ortam değişkenlerini (varsa) başlangıçta okur.
/// Mevcut sistem ortam değişkenlerinin üzerine yazmaz ve hiçbir sırrı loglamaz.
/// </summary>
public static class EnvFileLoader
{
    public static void LoadIfPresent(string contentRootPath)
    {
        string[] candidates =
        [
            Path.GetFullPath(Path.Combine(contentRootPath, ".env")),
            Path.GetFullPath(Path.Combine(contentRootPath, "..", "..", ".env"))
        ];

        foreach (string path in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (!File.Exists(path)) continue;

            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;

                int sepIdx = line.IndexOf('=');
                if (sepIdx <= 0) continue;

                string key = line[..sepIdx].Trim();
                string value = line[(sepIdx + 1)..].Trim().Trim('"').Trim('\'');

                if (!string.IsNullOrEmpty(key) &&
                    !string.IsNullOrEmpty(value) &&
                    string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
                {
                    Environment.SetEnvironmentVariable(key, value);
                }
            }
            break;
        }
    }
}

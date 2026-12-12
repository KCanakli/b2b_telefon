namespace B2B.Domain.Constants;

public static class ThemeNames
{
    public const string CorporateNavy = "corporate-navy";
    public const string ModernMinimal = "modern-minimal";
    public const string DarkExecutive = "dark-executive";
    public const string WarmCommerce = "warm-commerce";
    public const string TechCyan = "tech-cyan";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        CorporateNavy,
        ModernMinimal,
        DarkExecutive,
        WarmCommerce,
        TechCyan
    };

    public static bool IsValid(string? themeKey) =>
        !string.IsNullOrWhiteSpace(themeKey) && All.Contains(themeKey.Trim());
}

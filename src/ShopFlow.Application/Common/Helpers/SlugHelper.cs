using System.Text.RegularExpressions;

namespace ShopFlow.Application.Common.Helpers;

public static partial class SlugHelper
{
    [GeneratedRegex(@"[^a-z0-9\s-]")]
    private static partial Regex InvalidCharsRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"-{2,}")]
    private static partial Regex MultipleHyphensRegex();

    public static string Generate(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return string.Empty;

        var normalized = text.Trim()
            .Replace("İ", "i")
            .Replace("I", "i")
            .Replace("ı", "i")
            .Replace("Ğ", "g")
            .Replace("ğ", "g")
            .Replace("Ü", "u")
            .Replace("ü", "u")
            .Replace("Ş", "s")
            .Replace("ş", "s")
            .Replace("Ö", "o")
            .Replace("ö", "o")
            .Replace("Ç", "c")
            .Replace("ç", "c")
            .ToLowerInvariant();

        normalized = InvalidCharsRegex().Replace(normalized, string.Empty);
        normalized = WhitespaceRegex().Replace(normalized, "-");
        normalized = MultipleHyphensRegex().Replace(normalized, "-");

        return normalized.Trim('-');
    }
}
using System.Text.RegularExpressions;

namespace ModernTorrent.Core.Search;

public static partial class QualityExtractor
{
    private static readonly (string Pattern, string Label)[] QualityPatterns =
    [
        ("2160p|4k|uhd", "2160p"),
        ("1080p|1080i", "1080p"),
        ("720p", "720p"),
        ("480p", "480p")
    ];

    public static string Extract(string title)
    {
        var normalized = title.ToLowerInvariant();
        foreach (var (pattern, label) in QualityPatterns)
        {
            if (Regex.IsMatch(normalized, pattern, RegexOptions.IgnoreCase))
                return label;
        }

        return "Unknown";
    }
}

using System.Text.RegularExpressions;

namespace AmongUsModManager.Helpers;

public sealed record ParsedModVersion(
    int Major,
    int Minor,
    int Patch,
    int Build,
    char? Letter,
    string NormalizedString) : IComparable<ParsedModVersion>
{
    public int CompareTo(ParsedModVersion? other)
    {
        if (other is null) return 1;

        int cmp = Major.CompareTo(other.Major);
        if (cmp != 0) return cmp;

        cmp = Minor.CompareTo(other.Minor);
        if (cmp != 0) return cmp;

        cmp = Patch.CompareTo(other.Patch);
        if (cmp != 0) return cmp;

        cmp = Build.CompareTo(other.Build);
        if (cmp != 0) return cmp;

        // Brak litery (null) nie jest tożsamy z 'A': null < 'A' < 'B' < 'C'
        if (Letter == other.Letter) return 0;
        if (!Letter.HasValue) return -1;
        if (!other.Letter.HasValue) return 1;
        return char.ToUpperInvariant(Letter.Value).CompareTo(char.ToUpperInvariant(other.Letter.Value));
    }

    public Version ToSystemVersion()
    {
        int letterVal = Letter.HasValue ? (char.ToUpperInvariant(Letter.Value) - 'A' + 1) : 0;
        int finalBuild = (Build > 0 && Letter.HasValue)
            ? (Build * 100) + letterVal
            : (Build > 0 ? Build : letterVal);

        return finalBuild > 0
            ? new Version(Major, Minor, Patch, finalBuild)
            : new Version(Major, Minor, Patch);
    }

    public override string ToString() => NormalizedString;
}

public static partial class ModVersionHelper
{
    [GeneratedRegex(@"v?(?<major>\d+)\.(?<minor>\d+)\.(?<patch>\d+)(?:\.(?<build>\d+))?(?:[.\-_\s]*(?<letter>[a-zA-Z])(?![a-zA-Z]))?", RegexOptions.IgnoreCase)]
    private static partial Regex VersionRegex();

    public static bool TryParse(string? input, out ParsedModVersion? parsed)
    {
        parsed = null;
        if (string.IsNullOrWhiteSpace(input))
            return false;

        var match = VersionRegex().Match(input.Trim());
        if (!match.Success)
            return false;

        int major = int.Parse(match.Groups["major"].Value);
        int minor = int.Parse(match.Groups["minor"].Value);
        int patch = int.Parse(match.Groups["patch"].Value);

        int build = 0;
        if (match.Groups["build"].Success)
        {
            int.TryParse(match.Groups["build"].Value, out build);
        }

        char? letter = null;
        if (match.Groups["letter"].Success && !string.IsNullOrEmpty(match.Groups["letter"].Value))
        {
            letter = char.ToLowerInvariant(match.Groups["letter"].Value[0]);
        }

        string normalized = build > 0
            ? (letter.HasValue ? $"v{major}.{minor}.{patch}.{build}{letter.Value}" : $"v{major}.{minor}.{patch}.{build}")
            : (letter.HasValue ? $"v{major}.{minor}.{patch}{letter.Value}" : $"v{major}.{minor}.{patch}");

        parsed = new ParsedModVersion(major, minor, patch, build, letter, normalized);
        return true;
    }

    /// <summary>
    /// Porównuje dwie wersje tekstowe. Zwraca null, jeśli którejś nie da się jednoznacznie odczytać.
    /// </summary>
    public static int? Compare(string? left, string? right)
    {
        if (!TryParse(left, out var l) || !TryParse(right, out var r) || l is null || r is null)
            return null;

        return l.CompareTo(r);
    }
}

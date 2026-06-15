using System.Globalization;
using System.Text;

namespace SportingData.Application.Common;

public static class TeamCodeUtility
{
    private static readonly HashSet<string> OrganizationPrefixes = new(
        [
            "AC", "AFC", "AS", "CA", "CD", "CF", "CR", "EC", "FC", "FK",
            "PAE", "RB", "RC", "RCD", "SC", "SE", "SK", "SL", "SSC"
        ],
        StringComparer.OrdinalIgnoreCase);

    public static string CreateUnique(
        string? preferredCode,
        string teamName,
        ISet<string> usedCodes)
    {
        var preferred = Sanitize(preferredCode, 5);
        if (string.IsNullOrWhiteSpace(preferred))
        {
            preferred = BuildReadableCode(teamName);
        }

        if (usedCodes.Add(preferred))
        {
            return preferred;
        }

        var readable = BuildReadableCode(teamName);
        if (!string.Equals(readable, preferred, StringComparison.OrdinalIgnoreCase) &&
            usedCodes.Add(readable))
        {
            return readable;
        }

        var suffix = 1;
        var prefix = readable[..Math.Min(readable.Length, 5)];
        while (true)
        {
            var suffixText = suffix.ToString(CultureInfo.InvariantCulture);
            var prefixLength = Math.Min(prefix.Length, Math.Max(1, 10 - suffixText.Length));
            var candidate = $"{prefix[..prefixLength]}{suffixText}";
            if (usedCodes.Add(candidate))
            {
                return candidate;
            }

            suffix++;
        }
    }

    public static string Normalize(string? value)
        => Sanitize(value, 10);

    private static string BuildReadableCode(string teamName)
    {
        var tokens = teamName
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(token => Sanitize(token, 20))
            .Where(token => !string.IsNullOrWhiteSpace(token))
            .ToList();

        var meaningfulToken = tokens.FirstOrDefault(token => !OrganizationPrefixes.Contains(token))
            ?? tokens.FirstOrDefault()
            ?? "TEAM";

        return meaningfulToken[..Math.Min(meaningfulToken.Length, 3)];
    }

    private static string Sanitize(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalized = value.Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(normalized.Length);
        foreach (var character in normalized)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToUpperInvariant(character));
            }

            if (builder.Length == maxLength)
            {
                break;
            }
        }

        return builder.ToString();
    }
}

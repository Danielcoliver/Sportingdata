using System.Globalization;
using System.Text;

namespace SportingData.Infrastructure.Services;

internal static class SofaScoreTeamNameMatcher
{
    private static readonly HashSet<string> IgnorableEdgeTokens = new(StringComparer.Ordinal)
    {
        "1", "ac", "af", "afc", "as", "ca", "cd", "cf", "cp", "cr",
        "ec", "fc", "fbc", "fbpa", "fk", "fsv", "gd", "if", "rc", "rb",
        "sc", "sd", "se", "sk", "ss", "sv", "tsg", "ud", "us", "vfb", "vfl"
    };

    private static readonly HashSet<string> IgnorableNameTokens = new(StringComparer.Ordinal)
    {
        "association", "club", "clube", "da", "de", "del", "do", "football", "the"
    };

    private static readonly HashSet<string> DisallowedCandidateTokens = new(StringComparer.Ordinal)
    {
        "b", "reserves", "reserve", "u17", "u18", "u19", "u20", "u21", "u23", "women", "youth"
    };

    private static readonly IReadOnlyDictionary<string, string> TokenAliases =
        new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["muenchen"] = "munich",
            ["munchen"] = "munich"
        };

    public static string NormalizeCacheKey(string? value)
        => NormalizeText(value);

    public static string NormalizeName(string? value)
    {
        var normalized = NormalizeText(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        var parts = normalized
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(MapTokenAlias)
            .Where(token => !IgnorableNameTokens.Contains(token))
            .ToList();

        while (parts.Count > 1 && IgnorableEdgeTokens.Contains(parts[0]))
        {
            parts.RemoveAt(0);
        }

        while (parts.Count > 1 && IgnorableEdgeTokens.Contains(parts[^1]))
        {
            parts.RemoveAt(parts.Count - 1);
        }

        return string.Join(' ', parts);
    }

    public static bool IsMatch(string? candidateName, string normalizedRequestedName)
    {
        var normalizedCandidateName = NormalizeName(candidateName);
        if (string.IsNullOrWhiteSpace(normalizedCandidateName) ||
            string.IsNullOrWhiteSpace(normalizedRequestedName))
        {
            return false;
        }

        if (string.Equals(
                normalizedCandidateName,
                normalizedRequestedName,
                StringComparison.Ordinal))
        {
            return true;
        }

        var candidateTokens = SplitTokens(normalizedCandidateName);
        if (candidateTokens.Any(token => DisallowedCandidateTokens.Contains(token)))
        {
            return false;
        }

        var requestedTokens = SplitTokens(normalizedRequestedName);
        return IsSubset(requestedTokens, candidateTokens) ||
               IsSubset(candidateTokens, requestedTokens);
    }

    private static string MapTokenAlias(string token)
        => TokenAliases.TryGetValue(token, out var alias) ? alias : token;

    private static IReadOnlyCollection<string> SplitTokens(string value)
        => value.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    private static bool IsSubset(
        IReadOnlyCollection<string> expected,
        IReadOnlyCollection<string> actual)
    {
        if (expected.Count == 0 || actual.Count == 0)
        {
            return false;
        }

        if (expected.Count == 1 && expected.First().Length < 4)
        {
            return false;
        }

        var actualSet = actual.ToHashSet(StringComparer.Ordinal);
        return expected.All(actualSet.Contains);
    }

    private static string NormalizeText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var pendingSpace = false;
        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                if (pendingSpace && builder.Length > 0)
                {
                    builder.Append(' ');
                }

                builder.Append(char.ToLowerInvariant(character));
                pendingSpace = false;
            }
            else
            {
                pendingSpace = true;
            }
        }

        return builder.ToString();
    }
}

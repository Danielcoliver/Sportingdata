using SportingData.Application.Models;

namespace SportingData.Application.Common;

public static class ImportCompetitionCatalog
{
    private static readonly IReadOnlyDictionary<string, string> Competitions =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["WC"] = "FIFA World Cup",
            ["CL"] = "UEFA Champions League",
            ["BL1"] = "Bundesliga",
            ["DED"] = "Eredivisie",
            ["BSA"] = "Campeonato Brasileiro Serie A",
            ["PD"] = "Primera Division",
            ["FL1"] = "Ligue 1",
            ["ELC"] = "Championship",
            ["PPL"] = "Primeira Liga",
            ["EC"] = "European Championship",
            ["SA"] = "Serie A",
            ["PL"] = "Premier League"
        };

    public static IReadOnlyCollection<CompetitionOptionResponse> GetAll()
    {
        return Competitions
            .Select(item => new CompetitionOptionResponse { Code = item.Key, Name = item.Value })
            .ToList();
    }

    public static string ValidateCode(string competitionCode)
    {
        var normalizedCode = competitionCode.Trim().ToUpperInvariant();
        if (!Competitions.ContainsKey(normalizedCode))
        {
            throw new BadRequestException(
                $"Competition code '{competitionCode}' is not supported. " +
                $"Allowed codes: {string.Join(", ", Competitions.Keys)}.");
        }

        return normalizedCode;
    }

    public static int ValidateSeason(int season)
    {
        var maximumSeason = DateTime.UtcNow.Year + 1;
        if (season < 1900 || season > maximumSeason)
        {
            throw new BadRequestException(
                $"Season must be between 1900 and {maximumSeason}.");
        }

        return season;
    }

    public static int ValidateSeason(string competitionCode, int season)
    {
        var validatedSeason = ValidateSeason(season);
        if (string.Equals(competitionCode, "WC", StringComparison.OrdinalIgnoreCase) &&
            (validatedSeason - 2022) % 4 != 0)
        {
            throw new BadRequestException(
                "For WC, Season must be the FIFA World Cup edition year, for example 2022 or 2026.");
        }

        return validatedSeason;
    }
}

using System.Globalization;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SportingData.Application.Abstractions;
using SportingData.Application.Models;
using SportingData.Infrastructure.Persistence;

namespace SportingData.Infrastructure.Services;

public sealed class RapidApiOptions
{
    public const string SectionName = "RapidApi";

    public bool Enabled { get; set; } = true;
    public string ApiKey { get; set; } = string.Empty;
    public string Host { get; set; } = "sofascore.p.rapidapi.com";
    public string BaseUrl { get; set; } = "https://sofascore.p.rapidapi.com/";
    public int CacheDurationMinutes { get; set; } = 1440;
    public decimal MinimumRequestIntervalSeconds { get; set; } = 13;
    public int MaxTeamsPerImport { get; set; } = 50;
    public bool MetricsEnabled { get; set; } = true;
    public int MaxMetricRequestsPerRun { get; set; } = 30;
    public int MaxMatchesPerMetricSync { get; set; } = 10;
    public int CompletedMatchCacheDurationMinutes { get; set; } = 525600;
}

public sealed class SofaScorePlayerEnrichmentService(
    HttpClient httpClient,
    IOptions<RapidApiOptions> options,
    SportingDataDbContext dbContext,
    ILogger<SofaScorePlayerEnrichmentService> logger) : IPlayerProfileEnrichmentService
{
    private static readonly SemaphoreSlim EnrichmentLock = new(1, 1);

    public async Task<int> EnrichAsync(
        ExternalImportPayload payload,
        CancellationToken cancellationToken = default)
    {
        var rapidApiOptions = options.Value;
        if (!rapidApiOptions.Enabled ||
            string.IsNullOrWhiteSpace(rapidApiOptions.ApiKey) ||
            payload.Teams.Count == 0 ||
            payload.Players.Count == 0)
        {
            return 0;
        }

        if (!Uri.TryCreate(
                $"{rapidApiOptions.BaseUrl.Trim().TrimEnd('/')}/",
                UriKind.Absolute,
                out var baseUri))
        {
            logger.LogWarning("RapidAPI SofaScore enrichment was skipped because the base URL is invalid.");
            return 0;
        }

        var teamsWithPlayers = payload.Teams
            .Where(team => payload.Players.Any(player =>
                string.Equals(player.TeamShortCode, team.ShortCode, StringComparison.OrdinalIgnoreCase)))
            .Take(Math.Max(rapidApiOptions.MaxTeamsPerImport, 0))
            .ToList();

        if (teamsWithPlayers.Count == 0)
        {
            return 0;
        }

        await EnrichmentLock.WaitAsync(cancellationToken);
        try
        {
            var enrichedPlayers = 0;
            foreach (var team in teamsWithPlayers)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    var teamId = await ResolveTeamIdAsync(
                        baseUri,
                        rapidApiOptions,
                        team,
                        cancellationToken);
                    if (!teamId.HasValue)
                    {
                        logger.LogWarning(
                            "RapidAPI SofaScore did not resolve one unambiguous team for {TeamCode}.",
                            team.ShortCode);
                        continue;
                    }

                    var squadJson = await GetCachedOrFetchJsonAsync(
                        $"rapidapi:sofascore:squad:{teamId.Value}",
                        new Uri(baseUri, $"teams/get-squad?teamId={teamId.Value}"),
                        rapidApiOptions,
                        cancellationToken);

                    enrichedPlayers += ApplySquad(
                        squadJson,
                        payload.Players.Where(player =>
                            string.Equals(player.TeamShortCode, team.ShortCode, StringComparison.OrdinalIgnoreCase))
                            .ToList());
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception) when (
                    exception is HttpRequestException or JsonException or InvalidOperationException or TaskCanceledException)
                {
                    logger.LogWarning(
                        "RapidAPI SofaScore enrichment failed for team {TeamCode}: {FailureType}.",
                        team.ShortCode,
                        exception.GetType().Name);
                }
            }

            logger.LogInformation(
                "RapidAPI SofaScore enriched {PlayerCount} player records across {TeamCount} teams.",
                enrichedPlayers,
                teamsWithPlayers.Count);
            return enrichedPlayers;
        }
        finally
        {
            EnrichmentLock.Release();
        }
    }

    private async Task<long?> ResolveTeamIdAsync(
        Uri baseUri,
        RapidApiOptions rapidApiOptions,
        TeamSeed team,
        CancellationToken cancellationToken)
    {
        var normalizedTeamName = NormalizeTeamName(team.Name);
        var cacheKey = $"rapidapi:sofascore:team-search:{normalizedTeamName}";
        var searchUri = new Uri(
            baseUri,
            $"search?q={Uri.EscapeDataString(team.Name.Trim())}&type=all&page=0");
        var json = await GetCachedOrFetchJsonAsync(
            cacheKey,
            searchUri,
            rapidApiOptions,
            cancellationToken);

        using var document = JsonDocument.Parse(json);
        var candidates = ReadTeamCandidates(document.RootElement)
            .Where(candidate =>
                candidate.Id > 0 &&
                string.Equals(
                    NormalizeTeamName(candidate.Name),
                    normalizedTeamName,
                    StringComparison.Ordinal) &&
                (string.IsNullOrWhiteSpace(candidate.Gender) ||
                 string.Equals(candidate.Gender, "M", StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrWhiteSpace(candidate.Sport) ||
                 candidate.Sport.Contains("football", StringComparison.OrdinalIgnoreCase)))
            .ToList();

        if (candidates.Count > 1 && !string.IsNullOrWhiteSpace(team.Country))
        {
            var normalizedCountry = NormalizeText(team.Country);
            var countryMatches = candidates
                .Where(candidate =>
                    string.Equals(
                        NormalizeText(candidate.Country),
                        normalizedCountry,
                        StringComparison.Ordinal))
                .ToList();

            if (countryMatches.Count == 1)
            {
                return countryMatches[0].Id;
            }
        }

        return candidates.Count == 1 ? candidates[0].Id : null;
    }

    private async Task<string> GetCachedOrFetchJsonAsync(
        string cacheKey,
        Uri requestUri,
        RapidApiOptions rapidApiOptions,
        CancellationToken cancellationToken)
    {
        var cachedJson = await dbContext.ExternalImportSnapshots
            .AsNoTracking()
            .Where(snapshot =>
                snapshot.CacheKey == cacheKey &&
                snapshot.ExpiresAtUtc > DateTime.UtcNow)
            .Select(snapshot => snapshot.PayloadJson)
            .SingleOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(cachedJson))
        {
            using var _ = JsonDocument.Parse(cachedJson);
            return cachedJson;
        }

        await SofaScoreRequestLimiter.WaitAsync(rapidApiOptions, cancellationToken);
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUri);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        request.Headers.TryAddWithoutValidation("X-RapidAPI-Key", rapidApiOptions.ApiKey.Trim());
        request.Headers.TryAddWithoutValidation("X-RapidAPI-Host", rapidApiOptions.Host.Trim());

        using var response = await httpClient.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            cancellationToken);
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync(cancellationToken);

        using var __ = JsonDocument.Parse(json);
        await SaveCacheAsync(cacheKey, json, rapidApiOptions, cancellationToken);
        return json;
    }

    private async Task SaveCacheAsync(
        string cacheKey,
        string json,
        RapidApiOptions rapidApiOptions,
        CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var snapshot = await dbContext.ExternalImportSnapshots
            .SingleOrDefaultAsync(item => item.CacheKey == cacheKey, cancellationToken);

        if (snapshot is null)
        {
            snapshot = new ExternalImportSnapshot
            {
                CacheKey = cacheKey,
                Provider = "RapidAPI SofaScore"
            };
            await dbContext.ExternalImportSnapshots.AddAsync(snapshot, cancellationToken);
        }

        snapshot.PayloadJson = json;
        snapshot.FetchedAtUtc = now;
        snapshot.ExpiresAtUtc = now.AddMinutes(Math.Max(rapidApiOptions.CacheDurationMinutes, 1));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static int ApplySquad(string json, IReadOnlyCollection<PlayerSeed> targetPlayers)
    {
        using var document = JsonDocument.Parse(json);
        if (!TryFindArray(document.RootElement, "players", out var squad))
        {
            return 0;
        }

        var enrichedCount = 0;
        foreach (var item in squad.EnumerateArray())
        {
            var source = TryGetProperty(item, "player", out var nestedPlayer) &&
                         nestedPlayer.ValueKind == JsonValueKind.Object
                ? nestedPlayer
                : item;

            var playerId = GetInt64(source, "id");
            var playerName = GetString(source, "name");
            if (!playerId.HasValue || string.IsNullOrWhiteSpace(playerName))
            {
                continue;
            }

            var sourceBirthDate = ReadBirthDate(source);
            var candidates = targetPlayers
                .Where(player =>
                    string.Equals(
                        NormalizeText(player.FullName),
                        NormalizeText(playerName),
                        StringComparison.Ordinal))
                .ToList();

            if (sourceBirthDate.HasValue)
            {
                candidates = candidates
                    .Where(player => player.BirthDate == sourceBirthDate.Value)
                    .ToList();
            }

            if (candidates.Count != 1)
            {
                continue;
            }

            var target = candidates[0];
            target.SofaScorePlayerId = playerId;
            target.Nationality = ReadCountryName(source);
            target.HeightCm = GetInt32(source, "height");
            target.PreferredFoot = GetString(source, "preferredFoot");
            enrichedCount++;
        }

        return enrichedCount;
    }

    private static IReadOnlyCollection<TeamCandidate> ReadTeamCandidates(JsonElement root)
    {
        if (!TryFindArray(root, "results", out var results) &&
            !TryFindArray(root, "data", out results))
        {
            return [];
        }

        var candidates = new List<TeamCandidate>();
        foreach (var result in results.EnumerateArray())
        {
            var entity = TryGetProperty(result, "entity", out var nestedEntity) &&
                         nestedEntity.ValueKind == JsonValueKind.Object
                ? nestedEntity
                : result;
            var type = GetString(result, "type") ?? GetString(entity, "type");
            if (string.IsNullOrWhiteSpace(type) ||
                !type.Contains("team", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var id = GetInt64(entity, "id");
            var name = GetString(entity, "name");
            if (!id.HasValue || string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            candidates.Add(new TeamCandidate(
                id.Value,
                name,
                ReadCountryName(entity),
                ReadNestedString(entity, "sport", "name") ??
                ReadNestedString(entity, "sport", "slug"),
                GetString(entity, "gender")));
        }

        return candidates;
    }

    private static DateOnly? ReadBirthDate(JsonElement player)
    {
        var timestamp = GetInt64(player, "dateOfBirthTimestamp");
        if (timestamp.HasValue)
        {
            var seconds = timestamp.Value > 100_000_000_000
                ? timestamp.Value / 1000
                : timestamp.Value;
            return DateOnly.FromDateTime(DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime);
        }

        var value = GetString(player, "dateOfBirth");
        return DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed)
            ? parsed
            : null;
    }

    private static string? ReadCountryName(JsonElement element)
        => ReadNestedString(element, "country", "name") ??
           GetString(element, "nationality");

    private static string? ReadNestedString(
        JsonElement element,
        string propertyName,
        string nestedPropertyName)
    {
        return TryGetProperty(element, propertyName, out var nested) &&
               nested.ValueKind == JsonValueKind.Object
            ? GetString(nested, nestedPropertyName)
            : null;
    }

    private static string? GetString(JsonElement element, string propertyName)
    {
        if (!TryGetProperty(element, propertyName, out var value))
        {
            return null;
        }

        return value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;
    }

    private static int? GetInt32(JsonElement element, string propertyName)
    {
        var value = GetInt64(element, propertyName);
        return value is > 0 and <= int.MaxValue ? (int)value.Value : null;
    }

    private static long? GetInt64(JsonElement element, string propertyName)
    {
        if (!TryGetProperty(element, propertyName, out var value))
        {
            return null;
        }

        if (value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out var number))
        {
            return number;
        }

        return value.ValueKind == JsonValueKind.String &&
               long.TryParse(value.GetString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out number)
            ? number
            : null;
    }

    private static bool TryFindArray(
        JsonElement element,
        string propertyName,
        out JsonElement result)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            if (TryGetProperty(element, propertyName, out result) &&
                result.ValueKind == JsonValueKind.Array)
            {
                return true;
            }

            foreach (var property in element.EnumerateObject())
            {
                if (TryFindArray(property.Value, propertyName, out result))
                {
                    return true;
                }
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in element.EnumerateArray())
            {
                if (TryFindArray(item, propertyName, out result))
                {
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    private static bool TryGetProperty(
        JsonElement element,
        string propertyName,
        out JsonElement result)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
                {
                    result = property.Value;
                    return true;
                }
            }
        }

        result = default;
        return false;
    }

    private static string NormalizeTeamName(string? value)
    {
        var normalized = NormalizeText(value);
        var suffixes = new HashSet<string>(StringComparer.Ordinal)
        {
            "afc", "cf", "fc", "sc"
        };
        var parts = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToList();
        while (parts.Count > 1 && suffixes.Contains(parts[^1]))
        {
            parts.RemoveAt(parts.Count - 1);
        }

        return string.Join(' ', parts);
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
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category == UnicodeCategory.NonSpacingMark)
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

    private sealed record TeamCandidate(
        long Id,
        string Name,
        string? Country,
        string? Sport,
        string? Gender);
}

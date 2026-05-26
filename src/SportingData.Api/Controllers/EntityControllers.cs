using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportingData.Api.Security;
using SportingData.Application.Abstractions;
using SportingData.Application.Models;

namespace SportingData.Api.Controllers;

[ApiController]
[Authorize(Policy = AppPolicies.AuthenticatedUser)]
[Route("api/teams")]
public sealed class TeamsController(ITeamService teamService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<TeamResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<TeamResponse>>> GetAll(CancellationToken cancellationToken)
        => Ok(await teamService.GetAllAsync(cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TeamResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TeamResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await teamService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(TeamResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<TeamResponse>> Create([FromBody] TeamRequest request, CancellationToken cancellationToken)
    {
        var response = await teamService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(TeamResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TeamResponse>> Update(Guid id, [FromBody] TeamRequest request, CancellationToken cancellationToken)
        => Ok(await teamService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await teamService.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AppPolicies.AuthenticatedUser)]
[Route("api/players")]
public sealed class PlayersController(IPlayerService playerService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<PlayerResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<PlayerResponse>>> GetAll([FromQuery] Guid? teamId, CancellationToken cancellationToken)
        => Ok(await playerService.GetAllAsync(teamId, cancellationToken));

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(PlayerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlayerResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await playerService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(PlayerResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<PlayerResponse>> Create([FromBody] PlayerRequest request, CancellationToken cancellationToken)
    {
        var response = await playerService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(PlayerResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<PlayerResponse>> Update(Guid id, [FromBody] PlayerRequest request, CancellationToken cancellationToken)
        => Ok(await playerService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await playerService.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AppPolicies.AuthenticatedUser)]
[Route("api/matches")]
public sealed class MatchesController(IMatchService matchService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<MatchResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<MatchResponse>>> GetAll(
        [FromQuery] Guid? teamId,
        [FromQuery] DateTime? fromUtc,
        [FromQuery] DateTime? toUtc,
        CancellationToken cancellationToken)
    {
        var filter = new MatchFilter
        {
            TeamId = teamId,
            FromUtc = fromUtc,
            ToUtc = toUtc
        };

        return Ok(await matchService.GetAllAsync(filter, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MatchResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MatchResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await matchService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(MatchResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<MatchResponse>> Create([FromBody] MatchRequest request, CancellationToken cancellationToken)
    {
        var response = await matchService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(MatchResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MatchResponse>> Update(Guid id, [FromBody] MatchRequest request, CancellationToken cancellationToken)
        => Ok(await matchService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await matchService.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AppPolicies.AuthenticatedUser)]
[Route("api/metrics")]
public sealed class MetricsController(IMetricService metricService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<MetricResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<MetricResponse>>> GetAll(
        [FromQuery] Guid? playerId,
        [FromQuery] Guid? teamId,
        [FromQuery] Guid? matchId,
        [FromQuery] string? name,
        CancellationToken cancellationToken)
    {
        var filter = new MetricFilter
        {
            PlayerId = playerId,
            TeamId = teamId,
            MatchId = matchId,
            Name = name
        };

        return Ok(await metricService.GetAllAsync(filter, cancellationToken));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(MetricResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MetricResponse>> GetById(Guid id, CancellationToken cancellationToken)
        => Ok(await metricService.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(MetricResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<MetricResponse>> Create([FromBody] MetricRequest request, CancellationToken cancellationToken)
    {
        var response = await metricService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(typeof(MetricResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<MetricResponse>> Update(Guid id, [FromBody] MetricRequest request, CancellationToken cancellationToken)
        => Ok(await metricService.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = AppPolicies.AdministratorOnly)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        await metricService.ArchiveAsync(id, cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize(Policy = AppPolicies.AdministratorOnly)]
[Route("api/imports")]
public sealed class ImportsController(IImportService importService) : ControllerBase
{
    [HttpPost("sample")]
    [ProducesResponseType(typeof(ImportSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ImportSummaryResponse>> ImportSample(CancellationToken cancellationToken)
        => Ok(await importService.ImportAsync(true, cancellationToken));

    [HttpPost("real")]
    [ProducesResponseType(typeof(ImportSummaryResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<ImportSummaryResponse>> ImportReal(CancellationToken cancellationToken)
        => Ok(await importService.ImportAsync(false, cancellationToken));
}

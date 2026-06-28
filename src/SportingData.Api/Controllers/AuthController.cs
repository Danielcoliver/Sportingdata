using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using SportingData.Api.Security;
using SportingData.Application.Abstractions;
using SportingData.Application.Models;
using SportingData.Domain.Enums;
using SportingData.Infrastructure.Services;

namespace SportingData.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthService authService,
    IOptions<JwtOptions> jwtOptions,
    IWebHostEnvironment environment) : ControllerBase
{
    /// <summary>
    /// Registers a new user and starts an authenticated cookie session.
    /// </summary>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.RegisterAsync(request, cancellationToken);
        WriteSessionCookie(response.Token, persistent: false);
        return StatusCode(StatusCodes.Status201Created, response);
    }

    /// <summary>
    /// Authenticates a user and starts an authenticated cookie session.
    /// </summary>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken cancellationToken)
    {
        var response = await authService.LoginAsync(request, cancellationToken);
        WriteSessionCookie(response.Token, request.RememberSession);
        return Ok(response);
    }

    /// <summary>
    /// Returns the authenticated user represented by the current session cookie or bearer token.
    /// </summary>
    [Authorize(Policy = AppPolicies.AuthenticatedUser)]
    [HttpGet("session")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public ActionResult<AuthResponse> Session()
    {
        var userIdClaim = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        var email = User.FindFirstValue(JwtRegisteredClaimNames.Email)
            ?? User.FindFirstValue(ClaimTypes.Email);
        var fullName = User.FindFirstValue(ClaimTypes.Name);
        var roleClaim = User.FindFirstValue(ClaimTypes.Role);

        if (!Guid.TryParse(userIdClaim, out var userId) ||
            string.IsNullOrWhiteSpace(email) ||
            string.IsNullOrWhiteSpace(fullName) ||
            !Enum.TryParse<UserRole>(roleClaim, out var role))
        {
            return Unauthorized();
        }

        return Ok(new AuthResponse
        {
            UserId = userId,
            FullName = fullName,
            Email = email,
            Role = role
        });
    }

    /// <summary>
    /// Clears the authenticated cookie session.
    /// </summary>
    [HttpPost("logout")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(AuthCookies.Session, BuildCookieOptions(persistent: false));
        return NoContent();
    }

    private void WriteSessionCookie(string token, bool persistent)
    {
        Response.Cookies.Append(AuthCookies.Session, token, BuildCookieOptions(persistent));
    }

    private CookieOptions BuildCookieOptions(bool persistent)
    {
        var lifetime = TimeSpan.FromMinutes(Math.Max(jwtOptions.Value.ExpirationMinutes, 1));
        var options = new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            Path = "/",
            SameSite = SameSiteMode.Strict,
            Secure = !environment.IsDevelopment()
        };

        if (persistent)
        {
            options.MaxAge = lifetime;
            options.Expires = DateTimeOffset.UtcNow.Add(lifetime);
        }

        return options;
    }
}

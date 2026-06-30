using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EasyEssay.Application.DTOs;
using EasyEssay.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace EasyEssay.Api.Controllers;

[ApiController, Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _authService;
    public AuthController(AuthService authService) => _authService = authService;

    private void SetCookie(string userId)
    {
        var secret = Environment.GetEnvironmentVariable("JWT_SECRET") ?? "super_secreta_chave_de_emergencia_123!super_secreta";
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
        var token = new JwtSecurityToken(
            claims: new[] { new Claim("userId", userId) },
            expires: DateTime.UtcNow.AddDays(7),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));
        var tokenStr = new JwtSecurityTokenHandler().WriteToken(token);
        Response.Cookies.Append("auth_session", tokenStr, new CookieOptions
        {
            HttpOnly = true, SameSite = SameSiteMode.Lax, MaxAge = TimeSpan.FromDays(7), Path = "/"
        });
    }

    [HttpPost("signup")]
    public async Task<IActionResult> SignUp([FromBody] RegisterRequest req)
    {
        try
        {
            var user = await _authService.RegisterAsync(req);
            SetCookie(user.Id);
            return StatusCode(201, new { id = user.Id, username = user.Username });
        }
        catch (InvalidOperationException ex) when (ex.Message == "USERNAME_TAKEN")
        { return Conflict(new { error = "Nome de usuário já está em uso." }); }
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest req)
    {
        try
        {
            var user = await _authService.LoginAsync(req);
            SetCookie(user.Id);
            return Ok(new { id = user.Id, username = user.Username });
        }
        catch (UnauthorizedAccessException)
        { return Unauthorized(new { error = "Credenciais inválidas." }); }
    }

    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete("auth_session");
        return Ok(new { message = "Logged out successfully" });
    }

    [Authorize, HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var userId = User.FindFirst("userId")?.Value;
        if (userId == null) return Unauthorized();
        var user = await _authService.GetCurrentUserAsync(userId);
        if (user == null) { Response.Cookies.Delete("auth_session"); return NotFound(new { error = "User not found" }); }
        return Ok(new { id = user.Id, username = user.Username });
    }
}

[ApiController, Route("api/users"), Authorize]
public class UserController : ControllerBase
{
    private readonly ProfileService _profileService;
    public UserController(ProfileService profileService) => _profileService = profileService;

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? cursor, [FromQuery] string? q)
    {
        var (profiles, nextCursor) = await _profileService.GetAllAsync(cursor, q);
        return Ok(new { data = profiles, nextCursor });
    }
}

[ApiController, Authorize]
public class ProfileController : ControllerBase
{
    private readonly ProfileService _profileService;
    public ProfileController(ProfileService profileService) => _profileService = profileService;
    private string UserId => User.FindFirst("userId")!.Value;

    [HttpGet("api/profiles")]
    public async Task<IActionResult> GetAll([FromQuery] string? cursor, [FromQuery] string? q)
    {
        var (profiles, nextCursor) = await _profileService.GetAllAsync(cursor, q);
        return Ok(new { data = profiles, nextCursor });
    }

    [HttpPost("api/profile")]
    public async Task<IActionResult> Create([FromBody] CreateProfileRequest req)
    {
        try { return StatusCode(201, await _profileService.CreateAsync(UserId, req)); }
        catch (InvalidOperationException) { return Conflict(new { message = "Profile already exists" }); }
    }

    [HttpGet("api/profile/{userId}")]
    public async Task<IActionResult> Get(string userId)
    {
        if (userId == "me") userId = UserId;
        var profile = await _profileService.GetByUserIdAsync(userId);
        return profile != null ? Ok(profile) : NotFound(new { message = "Profile not found" });
    }

    [HttpPut("api/profile/{userId}")]
    public async Task<IActionResult> Update(string userId, [FromBody] UpdateProfileRequest req)
    {
        if (userId == "me") userId = UserId;
        try
        {
            var profile = await _profileService.UpdateAsync(userId, UserId, req);
            return profile != null ? Ok(profile) : NotFound(new { message = "Profile not found" });
        }
        catch (UnauthorizedAccessException) { return StatusCode(403, new { message = "Forbidden" }); }
    }
}

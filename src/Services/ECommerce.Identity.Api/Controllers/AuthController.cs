using ECommerce.Domain.Entities;
using ECommerce.Identity.Api.Data;
using ECommerce.Identity.Api.Models;
using ECommerce.Identity.Api.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ECommerce.Identity.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IdentityDbContext db, JwtTokenService jwt) : ControllerBase
{
    [HttpPost("demo-token")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TokenResponse>> DemoToken(CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == IdentityDbInitializer.DemoUserId, cancellationToken);
        if (user is null)
            return Problem("Demo user not seeded. Run database migration and seed.", statusCode: 500);

        return jwt.CreateToken(user);
    }

    [HttpPost("admin-demo-token")]
    [ProducesResponseType(typeof(TokenResponse), StatusCodes.Status200OK)]
    public async Task<ActionResult<TokenResponse>> AdminDemoToken(CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == "admin@example.com", cancellationToken);
        if (user is null)
            return Problem("Admin seed user missing.", statusCode: 500);

        return jwt.CreateToken(user);
    }

    [HttpPost("register")]
    public async Task<ActionResult<TokenResponse>> Register([FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
            return BadRequest("Email and password are required.");

        var exists = await db.Users.AnyAsync(u => u.Email == request.Email, cancellationToken);
        if (exists)
            return Conflict("Email already registered.");

        var user = new UserAccount
        {
            Id = Guid.NewGuid(),
            ExternalSub = "local|" + request.Email,
            Email = request.Email.Trim(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            CountryCode = request.CountryCode,
            CreatedAt = DateTimeOffset.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        return jwt.CreateToken(user);
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login([FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == request.Email, cancellationToken);
        if (user?.PasswordHash is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized();

        return jwt.CreateToken(user!);
    }
}

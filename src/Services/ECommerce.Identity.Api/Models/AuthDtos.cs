namespace ECommerce.Identity.Api.Models;

public record RegisterRequest(string Email, string Password, string CountryCode = "US");

public record LoginRequest(string Email, string Password);

public record TokenResponse(string AccessToken, DateTimeOffset ExpiresAtUtc);

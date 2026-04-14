namespace ECommerce.Domain.Entities;

public class UserAccount
{
    public Guid Id { get; set; }
    public string ExternalSub { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PasswordHash { get; set; }
    public string CountryCode { get; set; } = "US";
    public DateTimeOffset CreatedAt { get; set; }
}

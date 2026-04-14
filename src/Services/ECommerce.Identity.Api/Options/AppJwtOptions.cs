namespace ECommerce.Identity.Api.Options;

public class AppJwtOptions
{
    public const string SectionName = "Jwt";
    public string Issuer { get; set; } = "ECommerceApp";
    public string Audience { get; set; } = "ECommerceClients";
    public string SigningKey { get; set; } = string.Empty;
    public int AccessTokenMinutes { get; set; } = 60;
}

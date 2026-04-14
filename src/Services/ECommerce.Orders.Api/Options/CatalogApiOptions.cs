namespace ECommerce.Orders.Api.Options;

public class CatalogApiOptions
{
    public const string SectionName = "Catalog";
    public string BaseUrl { get; set; } = "http://localhost:5102";
    public string InternalApiKey { get; set; } = string.Empty;
}

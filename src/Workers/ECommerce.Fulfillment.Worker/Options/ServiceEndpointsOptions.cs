namespace ECommerce.Fulfillment.Worker.Options;

public class OrdersServiceOptions
{
    public const string SectionName = "Orders";
    public string BaseUrl { get; set; } = "http://localhost:5103";
    public string InternalApiKey { get; set; } = string.Empty;
}

public class CatalogServiceOptions
{
    public const string SectionName = "Catalog";
    public string BaseUrl { get; set; } = "http://localhost:5102";
    public string InternalApiKey { get; set; } = string.Empty;
}

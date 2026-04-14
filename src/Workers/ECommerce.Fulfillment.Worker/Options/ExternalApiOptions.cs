namespace ECommerce.Fulfillment.Worker.Options;

public class ExternalApiOptions
{
    public const string SectionName = "ExternalApis";

    public bool UseSimulatedProviders { get; set; } = true;
    public string StripeHealthUrl { get; set; } = "https://httpstat.us/200";
    public string PayPalHealthUrl { get; set; } = "https://httpstat.us/200";
    public string FedExHealthUrl { get; set; } = "https://httpstat.us/200";
    public string UpsHealthUrl { get; set; } = "https://httpstat.us/200";
}

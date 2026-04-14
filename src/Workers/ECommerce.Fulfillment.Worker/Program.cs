using ECommerce.Fulfillment.Worker.Abstractions;
using ECommerce.Fulfillment.Worker.Consumers;
using ECommerce.Fulfillment.Worker.Infrastructure;
using ECommerce.Fulfillment.Worker.Options;
using ECommerce.Fulfillment.Worker.Services;
using MassTransit;
using Microsoft.Extensions.Options;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.Configure<ExternalApiOptions>(builder.Configuration.GetSection(ExternalApiOptions.SectionName));
builder.Services.Configure<OrdersServiceOptions>(builder.Configuration.GetSection(OrdersServiceOptions.SectionName));
builder.Services.Configure<CatalogServiceOptions>(builder.Configuration.GetSection(CatalogServiceOptions.SectionName));

builder.Services.AddScoped<IPaymentGatewayClient, ResilientPaymentGatewayClient>();
builder.Services.AddScoped<IShippingGatewayClient, ResilientShippingGatewayClient>();

builder.Services.AddHttpClient("PaymentProvider", c => { c.Timeout = TimeSpan.FromSeconds(15); })
    .AddPaymentResilience();
builder.Services.AddHttpClient("ShippingCarrier", c => { c.Timeout = TimeSpan.FromSeconds(15); })
    .AddShippingResilience();

builder.Services.AddHttpClient("OrdersInternal", (sp, client) =>
{
    var o = sp.GetRequiredService<IOptions<OrdersServiceOptions>>().Value;
    client.BaseAddress = new Uri(o.BaseUrl.TrimEnd('/') + "/");
    if (!string.IsNullOrEmpty(o.InternalApiKey))
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Internal-Key", o.InternalApiKey);
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpClient("CatalogInternal", (sp, client) =>
{
    var o = sp.GetRequiredService<IOptions<CatalogServiceOptions>>().Value;
    client.BaseAddress = new Uri(o.BaseUrl.TrimEnd('/') + "/");
    if (!string.IsNullOrEmpty(o.InternalApiKey))
        client.DefaultRequestHeaders.TryAddWithoutValidation("X-Internal-Key", o.InternalApiKey);
    client.Timeout = TimeSpan.FromSeconds(60);
});

var rabbitHost = builder.Configuration["RabbitMq:Host"] ?? "localhost";
var rabbitUser = builder.Configuration["RabbitMq:Username"] ?? "guest";
var rabbitPass = builder.Configuration["RabbitMq:Password"] ?? "guest";
var rabbitVhost = builder.Configuration["RabbitMq:VirtualHost"] ?? "/";

builder.Services.AddMassTransit(x =>
{
    x.AddConsumer<OrderCreatedConsumer>();
    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(rabbitHost, rabbitVhost, h =>
        {
            h.Username(rabbitUser);
            h.Password(rabbitPass);
        });
        cfg.UseMessageRetry(r => r.Intervals(1000, 2000, 5000, 10000));
        cfg.ConfigureEndpoints(context);
    });
});

var host = builder.Build();
await host.RunAsync();

namespace ECommerce.Fulfillment.Worker.Models;

public record CatalogReleaseLineDto(Guid ProductId, Guid WarehouseId, int Qty);

public record PaymentPendingResponse(IReadOnlyList<CatalogReleaseLineDto> CatalogLines);

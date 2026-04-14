namespace ECommerce.Contracts.Catalog;

public record ReserveLine(Guid ProductId, int Qty, Guid WarehouseId);
public record ReserveInventoryRequest(IReadOnlyList<ReserveLine> Lines);

public record ReservedLineItem(
    Guid ProductId,
    string Sku,
    string Title,
    int Qty,
    long UnitPriceCents,
    string Currency);

public record ReserveInventoryResponse(
    IReadOnlyList<ReservedLineItem> Items,
    long TotalCents,
    string Currency);

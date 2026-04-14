namespace ECommerce.Contracts.Catalog;

public record ReleaseInventoryRequest(IReadOnlyList<ReserveLine> Lines);

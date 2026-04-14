namespace ECommerce.Analytics.Api.Models;

public record AnalyticsIngestDto(string EventType, string? SessionId, string? Path, string? MetadataJson);

public record AnalyticsSummaryDto(long EventsLast24h);

namespace ECommerce.Domain.Entities;

public class AnalyticsEvent
{
    public long Id { get; set; }
    public string EventType { get; set; } = string.Empty;
    public string? SessionId { get; set; }
    public Guid? UserId { get; set; }
    public string? Path { get; set; }
    public string? MetadataJson { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
}

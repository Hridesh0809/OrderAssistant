namespace OrderAssistant.Models
{
    public record OrderStatusChanged(Guid EventId, int OrderId, string Status, DateTimeOffset ChangedAt);
    public record UpdateStatusRequest(string Status);
}

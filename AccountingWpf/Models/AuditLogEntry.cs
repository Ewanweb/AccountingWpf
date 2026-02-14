using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class AuditLogEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public DateTime Timestamp { get; set; } = DateTime.Now;
    public string Username { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Entity { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    [JsonIgnore]
    public string TimestampDisplay => Timestamp.ToString("yyyy/MM/dd HH:mm", new CultureInfo("fa-IR"));
}

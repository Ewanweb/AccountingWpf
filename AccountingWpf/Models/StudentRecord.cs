using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class StudentRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string FullName { get; set; } = string.Empty;
    public string StudentCode { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string NationalCode { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string DisplayName => $"{FullName} ({StudentCode})";
}

using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class FinancialAccount
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Name { get; set; } = string.Empty;
    public string AccountNumber { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(AccountNumber)
        ? Name
        : $"{Name} ({AccountNumber})";
}

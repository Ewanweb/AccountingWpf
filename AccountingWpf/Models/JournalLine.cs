using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class JournalLine
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string AccountCode { get; set; } = string.Empty;
    public string AccountTitle { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public string Note { get; set; } = string.Empty;

    [JsonIgnore]
    public string DebitDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0}", Debit);

    [JsonIgnore]
    public string CreditDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0}", Credit);
}

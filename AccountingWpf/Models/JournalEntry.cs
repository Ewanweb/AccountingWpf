using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class JournalEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string EntryNumber { get; set; } = string.Empty;
    public DateTime Date { get; set; } = DateTime.Today;
    public string ReferenceType { get; set; } = string.Empty;
    public string ReferenceId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public List<JournalLine> Lines { get; set; } = [];

    [JsonIgnore]
    public decimal TotalDebit => Lines.Sum(x => x.Debit);

    [JsonIgnore]
    public decimal TotalCredit => Lines.Sum(x => x.Credit);

    [JsonIgnore]
    public string DateDisplay => Date.ToString("yyyy/MM/dd", new CultureInfo("fa-IR"));

    [JsonIgnore]
    public string TotalDebitDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0}", TotalDebit);

    [JsonIgnore]
    public string TotalCreditDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0}", TotalCredit);
}

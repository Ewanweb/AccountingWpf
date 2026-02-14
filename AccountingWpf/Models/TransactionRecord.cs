using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class TransactionRecord
{
    private static readonly CultureInfo PersianCulture = new("fa-IR");

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Type { get; set; } = "income";
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string AccountName { get; set; } = "صندوق";
    public decimal Amount { get; set; }
    public DateTime Date { get; set; } = DateTime.Today;
    public string Note { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string TypeLabel => Type == "income" ? "درآمد" : "هزینه";

    [JsonIgnore]
    public string AmountDisplay => $"{Amount:N0} تومان";

    [JsonIgnore]
    public string SignedAmountDisplay => $"{(Type == "expense" ? "-" : "+")}{Amount:N0} تومان";

    [JsonIgnore]
    public string DateDisplay => Date.ToString("yyyy/MM/dd", PersianCulture);

    [JsonIgnore]
    public string LatestDisplay => $"{Title} | {SignedAmountDisplay} | {DateDisplay} | {AccountName}";
}

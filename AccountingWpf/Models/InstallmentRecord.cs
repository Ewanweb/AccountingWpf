using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class InstallmentRecord
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string InvoiceId { get; set; } = string.Empty;
    public int InstallmentNumber { get; set; }
    public DateTime DueDate { get; set; } = DateTime.Today;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public string Status { get; set; } = "pending";
    public string PaymentMethod { get; set; } = string.Empty;
    public string AccountName { get; set; } = string.Empty;
    public DateTime? LastPaymentDate { get; set; }
    public string Note { get; set; } = string.Empty;

    [JsonIgnore]
    public decimal OutstandingAmount => Math.Max(0, Amount - PaidAmount);

    [JsonIgnore]
    public string AmountDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", Amount);

    [JsonIgnore]
    public string PaidAmountDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", PaidAmount);

    [JsonIgnore]
    public string OutstandingAmountDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", OutstandingAmount);

    [JsonIgnore]
    public string DueDateDisplay => DueDate.ToString("yyyy/MM/dd", new CultureInfo("fa-IR"));

    [JsonIgnore]
    public string DisplayTitle => $"قسط {InstallmentNumber} | {DueDateDisplay} | مانده: {OutstandingAmountDisplay}";
}

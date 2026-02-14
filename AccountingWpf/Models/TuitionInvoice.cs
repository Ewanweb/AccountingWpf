using System.Globalization;
using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class TuitionInvoice
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string InvoiceNumber { get; set; } = string.Empty;
    public string StudentId { get; set; } = string.Empty;
    public string StudentName { get; set; } = string.Empty;
    public string CourseId { get; set; } = string.Empty;
    public string CourseTitle { get; set; } = string.Empty;
    public decimal GrossAmount { get; set; }
    public string DiscountType { get; set; } = "none";
    public decimal DiscountValue { get; set; }
    public decimal NetAmount { get; set; }
    public DateTime IssueDate { get; set; } = DateTime.Today;
    public string Status { get; set; } = "unpaid";
    public string Note { get; set; } = string.Empty;
    public List<InstallmentRecord> Installments { get; set; } = [];
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public decimal PaidAmount => Installments.Sum(x => x.PaidAmount);

    [JsonIgnore]
    public decimal OutstandingAmount => Math.Max(0, NetAmount - PaidAmount);

    [JsonIgnore]
    public string NetAmountDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", NetAmount);

    [JsonIgnore]
    public string OutstandingAmountDisplay => string.Format(new CultureInfo("fa-IR"), "{0:N0} تومان", OutstandingAmount);

    [JsonIgnore]
    public string IssueDateDisplay => IssueDate.ToString("yyyy/MM/dd", new CultureInfo("fa-IR"));
}

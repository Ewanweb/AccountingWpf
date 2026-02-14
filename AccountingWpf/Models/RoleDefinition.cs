using System.Text.Json.Serialization;

namespace AccountingWpf.Models;

public sealed class RoleDefinition
{
    public string Name { get; set; } = string.Empty;
    public bool CanAddTransaction { get; set; }
    public bool CanDeleteTransaction { get; set; }
    public bool CanManageUsers { get; set; }
    public bool CanManageRoles { get; set; }
    public bool CanManageEducationData { get; set; }
    public bool CanManageBilling { get; set; }
    public bool CanRegisterTuitionPayment { get; set; }
    public bool CanViewAccounting { get; set; }
    public bool CanViewReports { get; set; }
    public bool CanBackupRestore { get; set; }
    public bool CanExportExcel { get; set; }

    [JsonIgnore]
    public string PermissionSummary
    {
        get
        {
            var values = new List<string>();
            if (CanAddTransaction) values.Add("ثبت تراکنش");
            if (CanDeleteTransaction) values.Add("حذف تراکنش");
            if (CanManageUsers) values.Add("مدیریت کاربران");
            if (CanManageRoles) values.Add("مدیریت نقش‌ها");
            if (CanManageEducationData) values.Add("مدیریت دانشجو/دوره");
            if (CanManageBilling) values.Add("صدور شهریه");
            if (CanRegisterTuitionPayment) values.Add("ثبت پرداخت");
            if (CanViewAccounting) values.Add("نمایش حسابداری");
            if (CanViewReports) values.Add("نمایش گزارش");
            if (CanBackupRestore) values.Add("پشتیبان/بازیابی");
            if (CanExportExcel) values.Add("خروجی اکسل");
            return values.Count == 0 ? "بدون دسترسی" : string.Join("، ", values);
        }
    }
}

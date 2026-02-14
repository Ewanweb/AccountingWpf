namespace AccountingWpf.Models;

public sealed class AppData
{
    public string ThemeMode { get; set; } = "Light";
    public List<UserAccount> Users { get; set; } = [];
    public List<RoleDefinition> Roles { get; set; } = [];
    public List<ChartAccount> ChartOfAccounts { get; set; } = [];
    public List<FinancialAccount> Accounts { get; set; } = [];
    public List<StudentRecord> Students { get; set; } = [];
    public List<CourseRecord> Courses { get; set; } = [];
    public List<TuitionInvoice> TuitionInvoices { get; set; } = [];
    public List<JournalEntry> JournalEntries { get; set; } = [];
    public List<AuditLogEntry> AuditLogs { get; set; } = [];
    public List<EmployeeRecord> Employees { get; set; } = [];
    public List<SalaryPaymentRecord> SalaryPayments { get; set; } = [];
    public List<TransactionRecord> Transactions { get; set; } = [];
}

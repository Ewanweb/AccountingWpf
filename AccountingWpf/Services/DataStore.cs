using System.IO;
using System.Text.Json;
using AccountingWpf.Models;

namespace AccountingWpf.Services;

public sealed class DataStore
{
    private const string FolderName = "AccountingWpf";
    private const string FileName = "data.json";

    private readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;

    public DataStore()
    {
        var basePath = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var folderPath = Path.Combine(basePath, FolderName);
        Directory.CreateDirectory(folderPath);
        _filePath = Path.Combine(folderPath, FileName);
    }

    public string DataFilePath => _filePath;

    public AppData Load()
    {
        if (!File.Exists(_filePath))
        {
            var newData = CreateDefaultData();
            Save(newData);
            return newData;
        }

        var content = File.ReadAllText(_filePath);
        if (string.IsNullOrWhiteSpace(content))
        {
            var newData = CreateDefaultData();
            Save(newData);
            return newData;
        }

        try
        {
            var data = JsonSerializer.Deserialize<AppData>(content, _jsonOptions) ?? new AppData();
            EnsureDefaults(data);
            Save(data);
            return data;
        }
        catch
        {
            var newData = CreateDefaultData();
            Save(newData);
            return newData;
        }
    }

    public void Save(AppData data)
    {
        EnsureDefaults(data);
        var content = JsonSerializer.Serialize(data, _jsonOptions);
        File.WriteAllText(_filePath, content);
    }

    public void BackupTo(string destinationPath)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destinationPath) ?? ".");
        File.Copy(_filePath, destinationPath, true);
    }

    public bool TryRestoreFrom(string sourcePath, out string error)
    {
        error = string.Empty;
        try
        {
            if (!File.Exists(sourcePath))
            {
                error = "فایل پشتیبان پیدا نشد.";
                return false;
            }

            var text = File.ReadAllText(sourcePath);
            var data = JsonSerializer.Deserialize<AppData>(text, _jsonOptions);
            if (data is null)
            {
                error = "محتوای فایل معتبر نیست.";
                return false;
            }

            EnsureDefaults(data);
            Save(data);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    private static AppData CreateDefaultData()
    {
        var invoice = CreateSampleInvoice();

        return new AppData
        {
            Roles =
            [
                CreateAdminRole(),
                CreateAccountantRole(),
                CreateReceptionRole(),
                CreateViewerRole()
            ],
            Users =
            [
                new UserAccount
                {
                    Username = "admin",
                    Password = "123456",
                    FullName = "مدیر سیستم",
                    RoleName = "Admin"
                }
            ],
            ChartOfAccounts = CreateDefaultChartOfAccounts(),
            Accounts =
            [
                new FinancialAccount
                {
                    Name = "صندوق",
                    AccountNumber = "CASH-01",
                    Description = "موجودی نقدی",
                    IsActive = true
                },
                new FinancialAccount
                {
                    Name = "بانک ملت",
                    AccountNumber = "BM-4451",
                    Description = "حساب جاری شرکت",
                    IsActive = true
                }
            ],
            Students =
            [
                new StudentRecord
                {
                    FullName = "محمد احمدی",
                    StudentCode = "STD-1001",
                    Phone = "09120000000",
                    NationalCode = "1111111111",
                    IsActive = true
                }
            ],
            Courses =
            [
                new CourseRecord
                {
                    Title = "برق صنعتی",
                    GroupName = "گروه عصر",
                    InstructorName = "مهندس حسینی",
                    Sessions = 20,
                    TuitionFee = 28000000,
                    IsActive = true
                }
            ],
            TuitionInvoices =
            [
                invoice
            ],
            JournalEntries = CreateSampleJournals(invoice),
            AuditLogs =
            [
                new AuditLogEntry
                {
                    Username = "system",
                    Action = "SeedData",
                    Entity = "AppData",
                    EntityId = "init",
                    Description = "اطلاعات اولیه سیستم ساخته شد."
                }
            ],
            Employees =
            [
                new EmployeeRecord
                {
                    FullName = "علی رضایی",
                    EmployeeCode = "EMP-1001",
                    JobTitle = "کارشناس فروش",
                    RoleDescription = "پیگیری ثبت‌نام و وصول شهریه",
                    BaseSalary = 22000000,
                    IsActive = true
                }
            ],
            SalaryPayments = [],
            Transactions =
            [
                new TransactionRecord
                {
                    Type = "income",
                    Title = "فروش اولیه",
                    Category = "فروش",
                    AccountName = "صندوق",
                    Amount = 8500000,
                    Date = DateTime.Today.AddDays(-3),
                    Note = "فروش محصولات هفته",
                    CreatedAt = DateTime.Now.AddDays(-3)
                },
                new TransactionRecord
                {
                    Type = "expense",
                    Title = "پرداخت اجاره",
                    Category = "هزینه ثابت",
                    AccountName = "بانک ملت",
                    Amount = 3200000,
                    Date = DateTime.Today.AddDays(-2),
                    Note = "اجاره ماه جاری",
                    CreatedAt = DateTime.Now.AddDays(-2)
                }
            ]
        };
    }

    private static void EnsureDefaults(AppData data)
    {
        if (!string.Equals(data.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(data.ThemeMode, "Light", StringComparison.OrdinalIgnoreCase))
        {
            data.ThemeMode = "Light";
        }

        data.Users ??= [];
        data.Roles ??= [];
        data.ChartOfAccounts ??= [];
        data.Accounts ??= [];
        data.Students ??= [];
        data.Courses ??= [];
        data.TuitionInvoices ??= [];
        data.JournalEntries ??= [];
        data.AuditLogs ??= [];
        data.Employees ??= [];
        data.SalaryPayments ??= [];
        data.Transactions ??= [];

        UpsertRole(data, CreateAdminRole());
        UpsertRole(data, CreateAccountantRole());
        UpsertRole(data, CreateReceptionRole());
        UpsertRole(data, CreateViewerRole());

        EnsureDefaultChart(data);
        EnsureDefaultAccounts(data);
        EnsureAdminUser(data);
        EnsureStudents(data);
        EnsureCourses(data);
        EnsureInvoices(data);
        EnsureJournals(data);
        EnsureAuditLogs(data);
        EnsureEmployees(data);
        EnsureTransactions(data);
    }

    private static RoleDefinition CreateAdminRole()
    {
        return new RoleDefinition
        {
            Name = "Admin",
            CanAddTransaction = true,
            CanDeleteTransaction = true,
            CanManageUsers = true,
            CanManageRoles = true,
            CanManageEducationData = true,
            CanManageBilling = true,
            CanRegisterTuitionPayment = true,
            CanViewAccounting = true,
            CanViewReports = true,
            CanBackupRestore = true,
            CanExportExcel = true
        };
    }

    private static RoleDefinition CreateAccountantRole()
    {
        return new RoleDefinition
        {
            Name = "Accountant",
            CanAddTransaction = true,
            CanDeleteTransaction = true,
            CanManageUsers = false,
            CanManageRoles = false,
            CanManageEducationData = true,
            CanManageBilling = true,
            CanRegisterTuitionPayment = true,
            CanViewAccounting = true,
            CanViewReports = true,
            CanBackupRestore = false,
            CanExportExcel = true
        };
    }

    private static RoleDefinition CreateReceptionRole()
    {
        return new RoleDefinition
        {
            Name = "Reception",
            CanAddTransaction = false,
            CanDeleteTransaction = false,
            CanManageUsers = false,
            CanManageRoles = false,
            CanManageEducationData = true,
            CanManageBilling = true,
            CanRegisterTuitionPayment = true,
            CanViewAccounting = false,
            CanViewReports = true,
            CanBackupRestore = false,
            CanExportExcel = false
        };
    }

    private static RoleDefinition CreateViewerRole()
    {
        return new RoleDefinition
        {
            Name = "Viewer",
            CanAddTransaction = false,
            CanDeleteTransaction = false,
            CanManageUsers = false,
            CanManageRoles = false,
            CanManageEducationData = false,
            CanManageBilling = false,
            CanRegisterTuitionPayment = false,
            CanViewAccounting = true,
            CanViewReports = true,
            CanBackupRestore = false,
            CanExportExcel = false
        };
    }

    private static void UpsertRole(AppData data, RoleDefinition template)
    {
        var existing = data.Roles.FirstOrDefault(x => x.Name.Equals(template.Name, StringComparison.OrdinalIgnoreCase));
        if (existing is null)
        {
            data.Roles.Add(template);
            return;
        }

        existing.CanAddTransaction = template.CanAddTransaction;
        existing.CanDeleteTransaction = template.CanDeleteTransaction;
        existing.CanManageUsers = template.CanManageUsers;
        existing.CanManageRoles = template.CanManageRoles;
        existing.CanManageEducationData = template.CanManageEducationData;
        existing.CanManageBilling = template.CanManageBilling;
        existing.CanRegisterTuitionPayment = template.CanRegisterTuitionPayment;
        existing.CanViewAccounting = template.CanViewAccounting;
        existing.CanViewReports = template.CanViewReports;
        existing.CanBackupRestore = template.CanBackupRestore;
        existing.CanExportExcel = template.CanExportExcel;
    }

    private static List<ChartAccount> CreateDefaultChartOfAccounts()
    {
        return
        [
            new ChartAccount { Code = "1", Title = "دارایی‌ها", Level = "کل", ParentCode = "" },
            new ChartAccount { Code = "11", Title = "دارایی جاری", Level = "معین", ParentCode = "1" },
            new ChartAccount { Code = "1101", Title = "صندوق", Level = "تفصیلی", ParentCode = "11" },
            new ChartAccount { Code = "1102", Title = "بانک", Level = "تفصیلی", ParentCode = "11" },
            new ChartAccount { Code = "1103", Title = "حساب‌های دریافتنی دانشجو", Level = "تفصیلی", ParentCode = "11" },
            new ChartAccount { Code = "4", Title = "درآمدها", Level = "کل", ParentCode = "" },
            new ChartAccount { Code = "41", Title = "درآمد آموزشی", Level = "معین", ParentCode = "4" },
            new ChartAccount { Code = "4101", Title = "درآمد شهریه", Level = "تفصیلی", ParentCode = "41" },
            new ChartAccount { Code = "5", Title = "هزینه‌ها", Level = "کل", ParentCode = "" },
            new ChartAccount { Code = "51", Title = "هزینه عملیاتی", Level = "معین", ParentCode = "5" },
            new ChartAccount { Code = "5101", Title = "هزینه حقوق", Level = "تفصیلی", ParentCode = "51" }
        ];
    }

    private static TuitionInvoice CreateSampleInvoice()
    {
        var id = Guid.NewGuid().ToString("N");
        var amount = 28000000m;
        var half = amount / 2m;
        return new TuitionInvoice
        {
            Id = id,
            InvoiceNumber = "INV-1001",
            StudentId = "STD-1001",
            StudentName = "محمد احمدی",
            CourseId = "CRS-1001",
            CourseTitle = "برق صنعتی",
            GrossAmount = amount,
            DiscountType = "none",
            DiscountValue = 0,
            NetAmount = amount,
            IssueDate = DateTime.Today.AddDays(-10),
            Status = "partial",
            Note = "نمونه اولیه",
            Installments =
            [
                new InstallmentRecord
                {
                    InvoiceId = id,
                    InstallmentNumber = 1,
                    DueDate = DateTime.Today.AddDays(-5),
                    Amount = half,
                    PaidAmount = half,
                    Status = "paid",
                    PaymentMethod = "card",
                    AccountName = "بانک ملت",
                    LastPaymentDate = DateTime.Today.AddDays(-4),
                    Note = "پرداخت کامل"
                },
                new InstallmentRecord
                {
                    InvoiceId = id,
                    InstallmentNumber = 2,
                    DueDate = DateTime.Today.AddDays(25),
                    Amount = amount - half,
                    PaidAmount = 0,
                    Status = "pending",
                    PaymentMethod = "",
                    AccountName = "",
                    Note = ""
                }
            ],
            CreatedAt = DateTime.Now.AddDays(-10)
        };
    }

    private static List<JournalEntry> CreateSampleJournals(TuitionInvoice invoice)
    {
        return
        [
            new JournalEntry
            {
                EntryNumber = "JRN-1001",
                Date = invoice.IssueDate,
                ReferenceType = "invoice",
                ReferenceId = invoice.Id,
                Description = "صدور صورتحساب شهریه",
                CreatedBy = "system",
                Lines =
                [
                    new JournalLine { AccountCode = "1103", AccountTitle = "حساب‌های دریافتنی دانشجو", Debit = invoice.NetAmount, Credit = 0, Note = "بدهکار" },
                    new JournalLine { AccountCode = "4101", AccountTitle = "درآمد شهریه", Debit = 0, Credit = invoice.NetAmount, Note = "بستانکار" }
                ]
            }
        ];
    }

    private static void EnsureDefaultChart(AppData data)
    {
        if (data.ChartOfAccounts.Count > 0)
        {
            return;
        }

        data.ChartOfAccounts.AddRange(CreateDefaultChartOfAccounts());
    }

    private static void EnsureDefaultAccounts(AppData data)
    {
        if (data.Accounts.Count == 0)
        {
            data.Accounts.Add(new FinancialAccount
            {
                Name = "صندوق",
                AccountNumber = "CASH-01",
                Description = "موجودی نقدی",
                IsActive = true
            });
        }

        foreach (var account in data.Accounts)
        {
            if (string.IsNullOrWhiteSpace(account.Id))
            {
                account.Id = Guid.NewGuid().ToString("N");
            }

            account.Name = string.IsNullOrWhiteSpace(account.Name) ? "بدون نام" : account.Name.Trim();
        }
    }

    private static void EnsureAdminUser(AppData data)
    {
        var admin = data.Users.FirstOrDefault(x => x.Username.Equals("admin", StringComparison.OrdinalIgnoreCase));
        if (admin is null)
        {
            data.Users.Add(new UserAccount
            {
                Username = "admin",
                Password = "123456",
                FullName = "مدیر سیستم",
                RoleName = "Admin"
            });
        }
        else
        {
            admin.RoleName = "Admin";
            if (string.IsNullOrWhiteSpace(admin.FullName))
            {
                admin.FullName = "مدیر سیستم";
            }
        }

        foreach (var user in data.Users)
        {
            if (string.IsNullOrWhiteSpace(user.RoleName) ||
                data.Roles.All(r => !r.Name.Equals(user.RoleName, StringComparison.OrdinalIgnoreCase)))
            {
                user.RoleName = "Viewer";
            }
        }
    }

    private static void EnsureStudents(AppData data)
    {
        foreach (var student in data.Students)
        {
            if (string.IsNullOrWhiteSpace(student.Id))
            {
                student.Id = Guid.NewGuid().ToString("N");
            }

            student.StudentCode = string.IsNullOrWhiteSpace(student.StudentCode)
                ? $"STD-{Random.Shared.Next(1000, 9999)}"
                : student.StudentCode.Trim();
        }
    }

    private static void EnsureCourses(AppData data)
    {
        foreach (var course in data.Courses)
        {
            if (string.IsNullOrWhiteSpace(course.Id))
            {
                course.Id = Guid.NewGuid().ToString("N");
            }
        }
    }

    private static void EnsureInvoices(AppData data)
    {
        foreach (var invoice in data.TuitionInvoices)
        {
            if (string.IsNullOrWhiteSpace(invoice.Id))
            {
                invoice.Id = Guid.NewGuid().ToString("N");
            }

            invoice.InvoiceNumber = string.IsNullOrWhiteSpace(invoice.InvoiceNumber)
                ? $"INV-{Random.Shared.Next(1000, 9999)}"
                : invoice.InvoiceNumber;

            invoice.Installments ??= [];
            foreach (var installment in invoice.Installments)
            {
                if (string.IsNullOrWhiteSpace(installment.Id))
                {
                    installment.Id = Guid.NewGuid().ToString("N");
                }

                installment.InvoiceId = invoice.Id;
                installment.Status = ResolveInstallmentStatus(installment);
            }

            invoice.Status = ResolveInvoiceStatus(invoice);
        }
    }

    private static void EnsureJournals(AppData data)
    {
        foreach (var journal in data.JournalEntries)
        {
            if (string.IsNullOrWhiteSpace(journal.Id))
            {
                journal.Id = Guid.NewGuid().ToString("N");
            }

            journal.EntryNumber = string.IsNullOrWhiteSpace(journal.EntryNumber)
                ? $"JRN-{Random.Shared.Next(1000, 9999)}"
                : journal.EntryNumber;

            journal.Lines ??= [];
            foreach (var line in journal.Lines)
            {
                if (string.IsNullOrWhiteSpace(line.Id))
                {
                    line.Id = Guid.NewGuid().ToString("N");
                }
            }
        }
    }

    private static void EnsureAuditLogs(AppData data)
    {
        foreach (var log in data.AuditLogs)
        {
            if (string.IsNullOrWhiteSpace(log.Id))
            {
                log.Id = Guid.NewGuid().ToString("N");
            }
        }
    }

    private static void EnsureEmployees(AppData data)
    {
        foreach (var employee in data.Employees)
        {
            if (string.IsNullOrWhiteSpace(employee.Id))
            {
                employee.Id = Guid.NewGuid().ToString("N");
            }

            employee.EmployeeCode = string.IsNullOrWhiteSpace(employee.EmployeeCode)
                ? $"EMP-{Random.Shared.Next(1000, 9999)}"
                : employee.EmployeeCode.Trim();
        }
    }

    private static void EnsureTransactions(AppData data)
    {
        var defaultAccountName = data.Accounts.First().Name;
        foreach (var transaction in data.Transactions)
        {
            transaction.AccountName = string.IsNullOrWhiteSpace(transaction.AccountName)
                ? defaultAccountName
                : transaction.AccountName.Trim();
        }
    }

    private static string ResolveInstallmentStatus(InstallmentRecord installment)
    {
        if (installment.PaidAmount <= 0)
        {
            return installment.DueDate < DateTime.Today ? "overdue" : "pending";
        }

        if (installment.PaidAmount >= installment.Amount)
        {
            return "paid";
        }

        return installment.DueDate < DateTime.Today ? "overdue" : "partial";
    }

    private static string ResolveInvoiceStatus(TuitionInvoice invoice)
    {
        if (invoice.OutstandingAmount <= 0)
        {
            return "paid";
        }

        if (invoice.PaidAmount <= 0)
        {
            return invoice.Installments.Any(x => x.DueDate < DateTime.Today && x.OutstandingAmount > 0)
                ? "overdue"
                : "unpaid";
        }

        return invoice.Installments.Any(x => x.DueDate < DateTime.Today && x.OutstandingAmount > 0)
            ? "overdue"
            : "partial";
    }
}

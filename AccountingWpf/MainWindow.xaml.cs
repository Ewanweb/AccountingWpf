using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using AccountingWpf.Models;
using AccountingWpf.Services;
using Microsoft.Win32;

namespace AccountingWpf;

public partial class MainWindow : Window
{
    private static readonly CultureInfo PersianCulture = new("fa-IR");

    private readonly DataStore _dataStore = new();
    private readonly ObservableCollection<TransactionRecord> _transactions = [];
    private readonly ObservableCollection<TransactionRecord> _latestTransactions = [];
    private readonly ObservableCollection<UserAccount> _users = [];
    private readonly ObservableCollection<RoleDefinition> _roles = [];
    private readonly ObservableCollection<FinancialAccount> _accounts = [];
    private readonly ObservableCollection<EmployeeRecord> _employees = [];
    private readonly ObservableCollection<SalaryPaymentRecord> _salaryPayments = [];
    private readonly DispatcherTimer _clockTimer = new();
    private readonly DispatcherTimer _toastTimer = new();
    private bool _isDarkTheme;

    private AppData _appData = new();
    private ICollectionView? _transactionView;
    private UserAccount? _currentUser;
    private RoleDefinition? _currentRole;

    public MainWindow()
    {
        InitializeComponent();

        _appData = _dataStore.Load();
        _isDarkTheme = string.Equals(_appData.ThemeMode, "Dark", StringComparison.OrdinalIgnoreCase);

        _transactionView = CollectionViewSource.GetDefaultView(_transactions);
        _transactionView.Filter = TransactionFilter;
        TransactionsDataGrid.ItemsSource = _transactionView;

        LatestTransactionsListBox.ItemsSource = _latestTransactions;
        LatestTransactionsListBox.DisplayMemberPath = nameof(TransactionRecord.LatestDisplay);

        UsersDataGrid.ItemsSource = _users;
        RolesDataGrid.ItemsSource = _roles;
        AccountsDataGrid.ItemsSource = _accounts;
        EmployeesDataGrid.ItemsSource = _employees;
        SalaryPaymentsDataGrid.ItemsSource = _salaryPayments;

        InitializeEducationModules();
        InitializeReportingModule();

        TypeComboBox.SelectedIndex = 0;
        FilterTypeComboBox.SelectedIndex = 0;
        TransactionDatePicker.SelectedDate = DateTime.Today;
        SalaryDatePicker.SelectedDate = DateTime.Today;

        SetSidebarCollapsed(false, false);
        ApplyTheme();
        InitializeClock();
        ShowLoginPanel();
    }

    private void Login_Click(object sender, RoutedEventArgs e)
    {
        var username = UsernameTextBox.Text.Trim();
        var password = PasswordBox.Password.Trim();

        var user = _appData.Users.FirstOrDefault(x =>
            string.Equals(x.Username, username, StringComparison.OrdinalIgnoreCase) &&
            x.Password == password);

        if (user is null)
        {
            LoginErrorTextBlock.Text = "نام کاربری یا رمز عبور اشتباه است.";
            return;
        }

        _currentUser = user;
        _currentRole = ResolveRole(user.RoleName);

        LoginErrorTextBlock.Text = string.Empty;
        UsernameTextBox.Text = string.Empty;
        PasswordBox.Password = string.Empty;

        WelcomeTextBlock.Text = $"سلام، {user.FullName}";
        SidebarUserTextBlock.Text = user.FullName;
        SidebarRoleTextBlock.Text = $"نقش: {_currentRole?.Name ?? "-"}";

        RefreshCollections();
        ApplyAccessControls();
        RefreshDashboard();
        ShowDashboardPanel();
    }

    private void Logout_Click(object sender, RoutedEventArgs e)
    {
        _currentUser = null;
        _currentRole = null;
        ShowLoginPanel();
    }

    private void AddTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanAddTransaction))
        {
            MessageBox.Show("شما دسترسی ثبت تراکنش ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryReadTransaction(out var transaction, out var error))
        {
            MessageBox.Show(error, "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _appData.Transactions.Add(transaction);
        _dataStore.Save(_appData);

        RefreshDashboard();
        ClearTransactionForm();
    }

    private void DeleteTransaction_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanDeleteTransaction))
        {
            MessageBox.Show("شما دسترسی حذف تراکنش ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (sender is not Button button || button.Tag is not string id)
        {
            return;
        }

        var row = _appData.Transactions.FirstOrDefault(x => x.Id == id);
        if (row is null)
        {
            return;
        }

        _appData.Transactions.Remove(row);
        _dataStore.Save(_appData);
        RefreshDashboard();
    }

    private void AddUser_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageUsers))
        {
            MessageBox.Show("شما دسترسی مدیریت کاربران ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var fullName = NewUserFullNameTextBox.Text.Trim();
        var username = NewUsernameTextBox.Text.Trim();
        var password = NewUserPasswordBox.Password.Trim();
        var canManageRoles = HasPermission(r => r.CanManageRoles);
        var roleName = canManageRoles
            ? NewUserRoleComboBox.SelectedItem as string
            : "Viewer";

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("نام، نام کاربری و رمز عبور الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Users.Any(x => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("این نام کاربری قبلا ثبت شده است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (string.IsNullOrWhiteSpace(roleName) || _appData.Roles.All(x => !x.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("یک نقش معتبر انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _appData.Users.Add(new UserAccount
        {
            FullName = fullName,
            Username = username,
            Password = password,
            RoleName = roleName
        });

        _dataStore.Save(_appData);
        RefreshCollections();

        NewUserFullNameTextBox.Text = string.Empty;
        NewUsernameTextBox.Text = string.Empty;
        NewUserPasswordBox.Password = string.Empty;

        MessageBox.Show("کاربر جدید اضافه شد.", "موفق", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void DeleteUser_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageUsers))
        {
            MessageBox.Show("شما دسترسی مدیریت کاربران ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (sender is not Button button || button.Tag is not string username)
        {
            return;
        }

        if (username.Equals("admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("کاربر admin قابل حذف نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_currentUser is not null && username.Equals(_currentUser.Username, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("نمی‌توانید کاربر وارد شده را حذف کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var user = _appData.Users.FirstOrDefault(x => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (user is null)
        {
            return;
        }

        _appData.Users.Remove(user);
        _dataStore.Save(_appData);
        RefreshCollections();
    }

    private void AssignRole_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageRoles))
        {
            MessageBox.Show("شما دسترسی مدیریت نقش کاربران ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var username = ExistingUserComboBox.SelectedItem as string;
        var roleName = AssignRoleComboBox.SelectedItem as string;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(roleName))
        {
            MessageBox.Show("کاربر و نقش را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (username.Equals("admin", StringComparison.OrdinalIgnoreCase) && !roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("نقش کاربر admin باید Admin باقی بماند.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var user = _appData.Users.FirstOrDefault(x => x.Username.Equals(username, StringComparison.OrdinalIgnoreCase));
        if (user is null)
        {
            return;
        }

        user.RoleName = roleName;
        _dataStore.Save(_appData);

        if (_currentUser is not null && _currentUser.Username.Equals(username, StringComparison.OrdinalIgnoreCase))
        {
            _currentUser.RoleName = roleName;
            _currentRole = ResolveRole(roleName);
            SidebarRoleTextBlock.Text = $"نقش: {_currentRole?.Name ?? "-"}";
            ApplyAccessControls();
        }

        RefreshCollections();
    }

    private void AddRole_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageRoles))
        {
            MessageBox.Show("شما دسترسی مدیریت نقش‌ها ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var roleName = NewRoleNameTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(roleName))
        {
            MessageBox.Show("نام نقش الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Roles.Any(x => x.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("این نقش قبلا ثبت شده است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _appData.Roles.Add(new RoleDefinition
        {
            Name = roleName,
            CanAddTransaction = PermissionAddTransactionCheckBox.IsChecked == true,
            CanDeleteTransaction = PermissionDeleteTransactionCheckBox.IsChecked == true,
            CanManageUsers = PermissionManageUsersCheckBox.IsChecked == true,
            CanManageRoles = PermissionManageRolesCheckBox.IsChecked == true,
            CanManageEducationData = PermissionManageEducationDataCheckBox.IsChecked == true,
            CanManageBilling = PermissionManageBillingCheckBox.IsChecked == true,
            CanRegisterTuitionPayment = PermissionRegisterTuitionPaymentCheckBox.IsChecked == true,
            CanViewAccounting = PermissionViewAccountingCheckBox.IsChecked == true,
            CanViewReports = PermissionViewReportsCheckBox.IsChecked == true,
            CanBackupRestore = PermissionBackupRestoreCheckBox.IsChecked == true,
            CanExportExcel = PermissionExportExcelCheckBox.IsChecked == true
        });

        _dataStore.Save(_appData);
        RefreshCollections();

        NewRoleNameTextBox.Text = string.Empty;
        PermissionAddTransactionCheckBox.IsChecked = false;
        PermissionDeleteTransactionCheckBox.IsChecked = false;
        PermissionManageUsersCheckBox.IsChecked = false;
        PermissionManageRolesCheckBox.IsChecked = false;
        PermissionManageEducationDataCheckBox.IsChecked = false;
        PermissionManageBillingCheckBox.IsChecked = false;
        PermissionRegisterTuitionPaymentCheckBox.IsChecked = false;
        PermissionViewAccountingCheckBox.IsChecked = false;
        PermissionViewReportsCheckBox.IsChecked = false;
        PermissionBackupRestoreCheckBox.IsChecked = false;
        PermissionExportExcelCheckBox.IsChecked = false;

        MessageBox.Show("نقش جدید اضافه شد.", "موفق", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void DeleteRole_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageRoles))
        {
            MessageBox.Show("شما دسترسی مدیریت نقش‌ها ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (sender is not Button button || button.Tag is not string roleName)
        {
            return;
        }

        if (roleName.Equals("Admin", StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("نقش Admin قابل حذف نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Users.Any(x => x.RoleName.Equals(roleName, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("ابتدا نقش کاربران این گروه را تغییر دهید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var role = _appData.Roles.FirstOrDefault(x => x.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase));
        if (role is null)
        {
            return;
        }

        _appData.Roles.Remove(role);
        _dataStore.Save(_appData);
        RefreshCollections();
    }

    private void AddEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageUsers))
        {
            MessageBox.Show("شما دسترسی مدیریت کارمندان ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var fullName = EmployeeFullNameTextBox.Text.Trim();
        var code = EmployeeCodeTextBox.Text.Trim();
        var jobTitle = EmployeeJobTitleTextBox.Text.Trim();
        var roleDescription = EmployeeRoleDescriptionTextBox.Text.Trim();
        var salaryText = EmployeeBaseSalaryTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(jobTitle))
        {
            MessageBox.Show("نام، کد کارمندی و عنوان شغلی الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Employees.Any(x => x.EmployeeCode.Equals(code, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("کد کارمندی تکراری است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        decimal baseSalary = 0;
        if (!string.IsNullOrWhiteSpace(salaryText) && !TryParseAmount(salaryText, out baseSalary))
        {
            MessageBox.Show("حقوق پایه معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _appData.Employees.Add(new EmployeeRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            FullName = fullName,
            EmployeeCode = code,
            JobTitle = jobTitle,
            RoleDescription = roleDescription,
            BaseSalary = baseSalary,
            IsActive = true,
            CreatedAt = DateTime.Now
        });

        _dataStore.Save(_appData);
        RefreshCollections();

        EmployeeFullNameTextBox.Text = string.Empty;
        EmployeeCodeTextBox.Text = string.Empty;
        EmployeeJobTitleTextBox.Text = string.Empty;
        EmployeeRoleDescriptionTextBox.Text = string.Empty;
        EmployeeBaseSalaryTextBox.Text = string.Empty;
    }

    private void DeleteEmployee_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageUsers))
        {
            MessageBox.Show("شما دسترسی مدیریت کارمندان ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (sender is not Button button || button.Tag is not string employeeId)
        {
            return;
        }

        var employee = _appData.Employees.FirstOrDefault(x => x.Id == employeeId);
        if (employee is null)
        {
            return;
        }

        _appData.Employees.Remove(employee);
        _dataStore.Save(_appData);
        RefreshCollections();
    }

    private void AddAccount_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageUsers))
        {
            MessageBox.Show("شما دسترسی مدیریت حساب‌ها ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var accountName = AccountNameTextBox.Text.Trim();
        var accountNumber = AccountNumberTextBox.Text.Trim();
        var description = AccountDescriptionTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(accountName))
        {
            MessageBox.Show("نام حساب الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Accounts.Any(x => x.Name.Equals(accountName, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("این حساب قبلا ثبت شده است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _appData.Accounts.Add(new FinancialAccount
        {
            Id = Guid.NewGuid().ToString("N"),
            Name = accountName,
            AccountNumber = accountNumber,
            Description = description,
            IsActive = true
        });

        _dataStore.Save(_appData);
        RefreshCollections();

        AccountNameTextBox.Text = string.Empty;
        AccountNumberTextBox.Text = string.Empty;
        AccountDescriptionTextBox.Text = string.Empty;
    }

    private void DeleteAccount_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageUsers))
        {
            MessageBox.Show("شما دسترسی مدیریت حساب‌ها ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (sender is not Button button || button.Tag is not string accountId)
        {
            return;
        }

        var account = _appData.Accounts.FirstOrDefault(x => x.Id == accountId);
        if (account is null)
        {
            return;
        }

        if (_appData.Accounts.Count <= 1)
        {
            MessageBox.Show("حداقل یک حساب باید باقی بماند.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Transactions.Any(x => x.AccountName.Equals(account.Name, StringComparison.OrdinalIgnoreCase)) ||
            _appData.SalaryPayments.Any(x => x.AccountName.Equals(account.Name, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("این حساب در تراکنش‌ها یا پرداخت حقوق استفاده شده و قابل حذف نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        _appData.Accounts.Remove(account);
        _dataStore.Save(_appData);
        RefreshCollections();
    }

    private void SalaryEmployeeComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SalaryEmployeeComboBox.SelectedItem is not EmployeeRecord employee)
        {
            return;
        }

        if (employee.BaseSalary > 0 && string.IsNullOrWhiteSpace(SalaryAmountTextBox.Text))
        {
            SalaryAmountTextBox.Text = employee.BaseSalary.ToString(CultureInfo.InvariantCulture);
        }
    }

    private void PaySalary_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanAddTransaction))
        {
            MessageBox.Show("شما دسترسی واریز حقوق ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SalaryEmployeeComboBox.SelectedItem is not EmployeeRecord employee)
        {
            MessageBox.Show("کارمند را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (SalaryAccountComboBox.SelectedItem is not FinancialAccount account)
        {
            MessageBox.Show("حساب پرداخت را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseAmount(SalaryAmountTextBox.Text.Trim(), out var amount) || amount <= 0)
        {
            MessageBox.Show("مبلغ حقوق معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var date = SalaryDatePicker.SelectedDate ?? DateTime.Today;
        var note = SalaryNoteTextBox.Text.Trim();

        _appData.SalaryPayments.Add(new SalaryPaymentRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            EmployeeId = employee.Id,
            EmployeeName = employee.FullName,
            AccountName = account.Name,
            Amount = amount,
            Date = date,
            Note = note,
            CreatedAt = DateTime.Now
        });

        _appData.Transactions.Add(new TransactionRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            Type = "expense",
            Title = $"واریز حقوق - {employee.FullName}",
            Category = "حقوق",
            AccountName = account.Name,
            Amount = amount,
            Date = date,
            Note = string.IsNullOrWhiteSpace(note)
                ? $"سمت: {employee.JobTitle}"
                : $"سمت: {employee.JobTitle} | {note}",
            CreatedAt = DateTime.Now
        });

        _dataStore.Save(_appData);
        RefreshCollections();
        RefreshDashboard();

        SalaryAmountTextBox.Text = employee.BaseSalary > 0
            ? employee.BaseSalary.ToString(CultureInfo.InvariantCulture)
            : string.Empty;
        SalaryNoteTextBox.Text = string.Empty;

        MessageBox.Show("پرداخت حقوق ثبت شد.", "موفق", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void ExportExcel_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanExportExcel))
        {
            MessageBox.Show("شما دسترسی خروجی اکسل ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var rows = _transactionView?.Cast<object>().OfType<TransactionRecord>().ToList() ?? [];
        if (rows.Count == 0)
        {
            MessageBox.Show("داده‌ای برای خروجی وجود ندارد.", "اطلاع", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "CSV (Excel) (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true,
            FileName = $"transactions-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        File.WriteAllText(dialog.FileName, BuildCsv(rows), new UTF8Encoding(true));
        MessageBox.Show("خروجی اکسل با موفقیت ذخیره شد.", "موفق", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string BuildCsv(IEnumerable<TransactionRecord> rows)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Title,Type,Category,Account,Date,Amount,Note");

        foreach (var row in rows)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                EscapeCsv(row.Title),
                EscapeCsv(row.TypeLabel),
                EscapeCsv(row.Category),
                EscapeCsv(row.AccountName),
                EscapeCsv(row.Date.ToString("yyyy-MM-dd")),
                EscapeCsv(row.Amount.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(row.Note)
            }));
        }

        return sb.ToString();
    }

    private static string EscapeCsv(string? value)
    {
        var text = value ?? string.Empty;
        var escaped = text.Replace("\"", "\"\"");
        return $"\"{escaped}\"";
    }

    private void Filters_Changed(object sender, EventArgs e)
    {
        _transactionView?.Refresh();
    }

    private void RefreshDashboard()
    {
        var ordered = _appData.Transactions
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt)
            .ToList();

        _transactions.Clear();
        foreach (var row in ordered)
        {
            _transactions.Add(row);
        }

        _latestTransactions.Clear();
        foreach (var row in ordered.Take(6))
        {
            _latestTransactions.Add(row);
        }

        var totalIncome = ordered.Where(x => x.Type == "income").Sum(x => x.Amount);
        var totalExpense = ordered.Where(x => x.Type == "expense").Sum(x => x.Amount);
        var totalBalance = totalIncome - totalExpense;

        TotalIncomeTextBlock.Text = FormatAmount(totalIncome);
        TotalExpenseTextBlock.Text = FormatAmount(totalExpense);
        TotalBalanceTextBlock.Text = FormatAmount(totalBalance);
        TotalCountTextBlock.Text = ordered.Count.ToString(PersianCulture);

        RefreshMonthlySummary(ordered);
        _transactionView?.Refresh();
        ShowSkeletonOverlay(DashboardSkeletonOverlay, DashboardRootGrid);
    }

    private void RefreshMonthlySummary(IEnumerable<TransactionRecord> rows)
    {
        var now = DateTime.Now;
        var monthRows = rows.Where(x => x.Date.Year == now.Year && x.Date.Month == now.Month).ToList();

        var monthIncome = monthRows.Where(x => x.Type == "income").Sum(x => x.Amount);
        var monthExpense = monthRows.Where(x => x.Type == "expense").Sum(x => x.Amount);

        MonthlyIncomeTextBlock.Text = FormatAmount(monthIncome);
        MonthlyExpenseTextBlock.Text = FormatAmount(monthExpense);

        var max = Math.Max(Math.Max(monthIncome, monthExpense), 1);
        MonthlyIncomeProgressBar.Value = (double)(monthIncome / max) * 100;
        MonthlyExpenseProgressBar.Value = (double)(monthExpense / max) * 100;
    }

    private void RefreshCollections()
    {
        _users.Clear();
        foreach (var user in _appData.Users.OrderBy(x => x.Username, StringComparer.OrdinalIgnoreCase))
        {
            _users.Add(user);
        }

        _roles.Clear();
        foreach (var role in _appData.Roles.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
        {
            _roles.Add(role);
        }

        _accounts.Clear();
        foreach (var account in _appData.Accounts.OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase))
        {
            _accounts.Add(account);
        }

        _employees.Clear();
        foreach (var employee in _appData.Employees.OrderBy(x => x.FullName, StringComparer.OrdinalIgnoreCase))
        {
            _employees.Add(employee);
        }

        _salaryPayments.Clear();
        foreach (var payment in _appData.SalaryPayments.OrderByDescending(x => x.Date).ThenByDescending(x => x.CreatedAt).Take(50))
        {
            _salaryPayments.Add(payment);
        }

        RefreshRoleSelectors();
        RefreshUserSelectors();
        RefreshAccountSelectors();
        RefreshEmployeeSelectors();
        RefreshEducationCollections();
        RefreshReports();

        AnimateElementEntrance(TransactionsDataGrid, 0.9, 170);
        AnimateElementEntrance(UsersDataGrid, 0.9, 170);
        AnimateElementEntrance(RolesDataGrid, 0.9, 170);
        AnimateElementEntrance(AccountsDataGrid, 0.9, 170);
        AnimateElementEntrance(EmployeesDataGrid, 0.9, 170);
    }

    private void RefreshRoleSelectors()
    {
        var selectedNewRole = NewUserRoleComboBox.SelectedItem as string;
        var selectedAssignRole = AssignRoleComboBox.SelectedItem as string;

        var roleNames = _roles.Select(r => r.Name).ToList();

        NewUserRoleComboBox.ItemsSource = roleNames;
        AssignRoleComboBox.ItemsSource = roleNames;

        if (!string.IsNullOrWhiteSpace(selectedNewRole) && roleNames.Contains(selectedNewRole))
        {
            NewUserRoleComboBox.SelectedItem = selectedNewRole;
        }
        else if (roleNames.Count > 0)
        {
            NewUserRoleComboBox.SelectedIndex = 0;
        }

        if (!string.IsNullOrWhiteSpace(selectedAssignRole) && roleNames.Contains(selectedAssignRole))
        {
            AssignRoleComboBox.SelectedItem = selectedAssignRole;
        }
        else if (roleNames.Count > 0)
        {
            AssignRoleComboBox.SelectedIndex = 0;
        }
    }

    private void RefreshUserSelectors()
    {
        var selectedUser = ExistingUserComboBox.SelectedItem as string;
        var users = _users.Select(u => u.Username).ToList();
        ExistingUserComboBox.ItemsSource = users;

        if (!string.IsNullOrWhiteSpace(selectedUser) && users.Contains(selectedUser))
        {
            ExistingUserComboBox.SelectedItem = selectedUser;
        }
        else if (users.Count > 0)
        {
            ExistingUserComboBox.SelectedIndex = 0;
        }
    }

    private void RefreshAccountSelectors()
    {
        var selectedTransactionAccountId = (TransactionAccountComboBox.SelectedItem as FinancialAccount)?.Id;
        var selectedSalaryAccountId = (SalaryAccountComboBox.SelectedItem as FinancialAccount)?.Id;

        var activeAccounts = _accounts.Where(x => x.IsActive).ToList();
        TransactionAccountComboBox.ItemsSource = activeAccounts;
        SalaryAccountComboBox.ItemsSource = activeAccounts;

        if (!string.IsNullOrWhiteSpace(selectedTransactionAccountId))
        {
            TransactionAccountComboBox.SelectedItem = activeAccounts.FirstOrDefault(x => x.Id == selectedTransactionAccountId);
        }

        if (TransactionAccountComboBox.SelectedItem is null && activeAccounts.Count > 0)
        {
            TransactionAccountComboBox.SelectedIndex = 0;
        }

        if (!string.IsNullOrWhiteSpace(selectedSalaryAccountId))
        {
            SalaryAccountComboBox.SelectedItem = activeAccounts.FirstOrDefault(x => x.Id == selectedSalaryAccountId);
        }

        if (SalaryAccountComboBox.SelectedItem is null && activeAccounts.Count > 0)
        {
            SalaryAccountComboBox.SelectedIndex = 0;
        }
    }

    private void RefreshEmployeeSelectors()
    {
        var selectedEmployeeId = (SalaryEmployeeComboBox.SelectedItem as EmployeeRecord)?.Id;
        var activeEmployees = _employees.Where(x => x.IsActive).ToList();

        SalaryEmployeeComboBox.ItemsSource = activeEmployees;

        if (!string.IsNullOrWhiteSpace(selectedEmployeeId))
        {
            SalaryEmployeeComboBox.SelectedItem = activeEmployees.FirstOrDefault(x => x.Id == selectedEmployeeId);
        }

        if (SalaryEmployeeComboBox.SelectedItem is null && activeEmployees.Count > 0)
        {
            SalaryEmployeeComboBox.SelectedIndex = 0;
        }
    }

    private void ApplyAccessControls()
    {
        var canAddTransaction = HasPermission(r => r.CanAddTransaction);
        var canDeleteTransaction = HasPermission(r => r.CanDeleteTransaction);
        var canManageUsers = HasPermission(r => r.CanManageUsers);
        var canManageRoles = HasPermission(r => r.CanManageRoles);
        var canExportExcel = HasPermission(r => r.CanExportExcel);

        TransactionEntryBorder.IsEnabled = canAddTransaction;
        AddTransactionButton.IsEnabled = canAddTransaction;
        DeleteTransactionColumn.Visibility = canDeleteTransaction ? Visibility.Visible : Visibility.Collapsed;
        ExportExcelButton.Visibility = canExportExcel ? Visibility.Visible : Visibility.Collapsed;

        SalaryPaymentBorder.IsEnabled = canAddTransaction;
        PaySalaryButton.IsEnabled = canAddTransaction;

        HrFinanceManagementBorder.Visibility = canManageUsers ? Visibility.Visible : Visibility.Collapsed;

        EmployeeFullNameTextBox.IsEnabled = canManageUsers;
        EmployeeCodeTextBox.IsEnabled = canManageUsers;
        EmployeeJobTitleTextBox.IsEnabled = canManageUsers;
        EmployeeRoleDescriptionTextBox.IsEnabled = canManageUsers;
        EmployeeBaseSalaryTextBox.IsEnabled = canManageUsers;
        AddEmployeeButton.IsEnabled = canManageUsers;
        EmployeesDataGrid.IsEnabled = canManageUsers;

        AccountNameTextBox.IsEnabled = canManageUsers;
        AccountNumberTextBox.IsEnabled = canManageUsers;
        AccountDescriptionTextBox.IsEnabled = canManageUsers;
        AddAccountButton.IsEnabled = canManageUsers;
        AccountsDataGrid.IsEnabled = canManageUsers;

        var canSeeAccessPanel = canManageUsers || canManageRoles;
        AccessManagementBorder.Visibility = canSeeAccessPanel ? Visibility.Visible : Visibility.Collapsed;

        NewUserFullNameTextBox.IsEnabled = canManageUsers;
        NewUsernameTextBox.IsEnabled = canManageUsers;
        NewUserPasswordBox.IsEnabled = canManageUsers;
        NewUserRoleComboBox.IsEnabled = canManageRoles;
        AddUserButton.IsEnabled = canManageUsers;
        ExistingUserComboBox.IsEnabled = canManageRoles;
        AssignRoleComboBox.IsEnabled = canManageRoles;
        AssignRoleButton.IsEnabled = canManageRoles;
        UsersDataGrid.IsEnabled = canManageUsers;

        NewRoleNameTextBox.IsEnabled = canManageRoles;
        PermissionAddTransactionCheckBox.IsEnabled = canManageRoles;
        PermissionDeleteTransactionCheckBox.IsEnabled = canManageRoles;
        PermissionManageUsersCheckBox.IsEnabled = canManageRoles;
        PermissionManageRolesCheckBox.IsEnabled = canManageRoles;
        PermissionManageEducationDataCheckBox.IsEnabled = canManageRoles;
        PermissionManageBillingCheckBox.IsEnabled = canManageRoles;
        PermissionRegisterTuitionPaymentCheckBox.IsEnabled = canManageRoles;
        PermissionViewAccountingCheckBox.IsEnabled = canManageRoles;
        PermissionViewReportsCheckBox.IsEnabled = canManageRoles;
        PermissionBackupRestoreCheckBox.IsEnabled = canManageRoles;
        PermissionExportExcelCheckBox.IsEnabled = canManageRoles;
        AddRoleButton.IsEnabled = canManageRoles;
        RolesDataGrid.IsEnabled = canManageRoles;

        ApplyEducationAccessControls();
    }

    private bool TransactionFilter(object obj)
    {
        if (obj is not TransactionRecord row)
        {
            return false;
        }

        var selectedType = (FilterTypeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "all";
        var search = SearchTextBox.Text.Trim();

        var typeMatch = selectedType == "all" || row.Type == selectedType;
        var searchMatch = string.IsNullOrWhiteSpace(search) || row.Title.Contains(search, StringComparison.OrdinalIgnoreCase) || row.AccountName.Contains(search, StringComparison.OrdinalIgnoreCase);

        return typeMatch && searchMatch;
    }

    private bool TryReadTransaction(out TransactionRecord transaction, out string error)
    {
        transaction = new TransactionRecord();
        error = string.Empty;

        var type = (TypeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString();
        var title = TitleTextBox.Text.Trim();
        var category = CategoryTextBox.Text.Trim();
        var note = NoteTextBox.Text.Trim();
        var date = TransactionDatePicker.SelectedDate;
        var account = TransactionAccountComboBox.SelectedItem as FinancialAccount;

        if (string.IsNullOrWhiteSpace(type))
        {
            error = "نوع تراکنش را انتخاب کنید.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            error = "عنوان تراکنش الزامی است.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            error = "دسته‌بندی تراکنش الزامی است.";
            return false;
        }

        if (account is null)
        {
            error = "حساب تراکنش را انتخاب کنید.";
            return false;
        }

        var amountText = AmountTextBox.Text.Trim();
        if (!TryParseAmount(amountText, out var amount))
        {
            error = "مبلغ معتبر وارد کنید.";
            return false;
        }

        if (amount <= 0)
        {
            error = "مبلغ باید بیشتر از صفر باشد.";
            return false;
        }

        transaction = new TransactionRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            Type = type,
            Title = title,
            Category = category,
            AccountName = account.Name,
            Amount = amount,
            Date = date ?? DateTime.Today,
            Note = note,
            CreatedAt = DateTime.Now
        };

        return true;
    }

    private static bool TryParseAmount(string text, out decimal amount)
    {
        return decimal.TryParse(text, NumberStyles.Number, CultureInfo.InvariantCulture, out amount) ||
               decimal.TryParse(text, NumberStyles.Number, PersianCulture, out amount);
    }

    private RoleDefinition? ResolveRole(string? roleName)
    {
        if (string.IsNullOrWhiteSpace(roleName))
        {
            return _appData.Roles.FirstOrDefault(x => x.Name.Equals("Viewer", StringComparison.OrdinalIgnoreCase));
        }

        return _appData.Roles.FirstOrDefault(x => x.Name.Equals(roleName, StringComparison.OrdinalIgnoreCase))
               ?? _appData.Roles.FirstOrDefault(x => x.Name.Equals("Viewer", StringComparison.OrdinalIgnoreCase));
    }

    private bool HasPermission(Func<RoleDefinition, bool> selector)
    {
        return _currentRole is not null && selector(_currentRole);
    }

    private static string FormatAmount(decimal amount)
    {
        return string.Format(PersianCulture, "{0:N0} تومان", amount);
    }

    private void ClearTransactionForm()
    {
        TitleTextBox.Text = string.Empty;
        CategoryTextBox.Text = string.Empty;
        AmountTextBox.Text = string.Empty;
        NoteTextBox.Text = string.Empty;
        TypeComboBox.SelectedIndex = 0;
        TransactionDatePicker.SelectedDate = DateTime.Today;
    }

    private void InitializeClock()
    {
        _clockTimer.Interval = TimeSpan.FromMinutes(1);
        _clockTimer.Tick += (_, _) => UpdateClock();
        _clockTimer.Start();
        UpdateClock();
    }

    private void UpdateClock()
    {
        ClockTextBlock.Text = DateTime.Now.ToString("dddd dd MMMM yyyy | HH:mm", PersianCulture);
    }

    private void ShowLoginPanel()
    {
        LoginPanel.Visibility = Visibility.Visible;
        DashboardPanel.Visibility = Visibility.Collapsed;
        AnimateElementEntrance(LoginPanel, 0.9, 220);
        UsernameTextBox.Focus();
    }

    private void ShowDashboardPanel()
    {
        LoginPanel.Visibility = Visibility.Collapsed;
        DashboardPanel.Visibility = Visibility.Visible;
        MainTabControl.SelectedIndex = 0;
        AnimateElementEntrance(DashboardPanel, 0.9, 220);
    }

    private void ShowToast(string message, bool isError = false)
    {
        ToastTextBlock.Text = message;
        ToastBorder.Background = isError
            ? (Resources["ErrorBrush"] as System.Windows.Media.SolidColorBrush ?? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(229, 72, 77)))
            : (Resources["SuccessBrush"] as System.Windows.Media.SolidColorBrush ?? new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(23, 178, 106)));
        ToastBorder.Opacity = 0;
        ToastBorder.Visibility = Visibility.Visible;
        ToastBorder.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(150)));

        _toastTimer.Stop();
        _toastTimer.Interval = TimeSpan.FromSeconds(2.2);
        _toastTimer.Tick -= ToastTimer_Tick;
        _toastTimer.Tick += ToastTimer_Tick;
        _toastTimer.Start();
    }

    private void ToastTimer_Tick(object? sender, EventArgs e)
    {
        _toastTimer.Stop();
        var fadeOut = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(170));
        fadeOut.Completed += (_, _) => ToastBorder.Visibility = Visibility.Collapsed;
        ToastBorder.BeginAnimation(UIElement.OpacityProperty, fadeOut);
    }
}

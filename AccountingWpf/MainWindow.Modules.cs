using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using AccountingWpf.Models;
using Microsoft.Win32;

namespace AccountingWpf;

public partial class MainWindow
{
    private const int InvoicePageSize = 8;

    private readonly ObservableCollection<StudentRecord> _students = [];
    private readonly ObservableCollection<CourseRecord> _courses = [];
    private readonly ObservableCollection<TuitionInvoice> _invoices = [];
    private readonly ObservableCollection<TuitionInvoice> _pagedInvoices = [];
    private readonly ObservableCollection<InstallmentRecord> _paymentInstallments = [];
    private readonly ObservableCollection<ChartAccount> _chartAccounts = [];
    private readonly ObservableCollection<JournalEntry> _journalEntries = [];
    private readonly ObservableCollection<AuditLogEntry> _auditLogs = [];

    private int _invoicePageIndex;
    private bool _isSidebarCollapsed;

    private void InitializeEducationModules()
    {
        InvoiceStudentComboBox.ItemsSource = _students;
        InvoiceCourseComboBox.ItemsSource = _courses;
        PaymentInvoiceComboBox.ItemsSource = _invoices;
        PaymentInstallmentComboBox.ItemsSource = _paymentInstallments;
        PaymentAccountComboBox.ItemsSource = _accounts;
        InvoicesDataGrid.ItemsSource = _pagedInvoices;

        ChartAccountsDataGrid.ItemsSource = _chartAccounts;
        JournalEntriesDataGrid.ItemsSource = _journalEntries;
        ManualJournalDebitAccountComboBox.ItemsSource = _chartAccounts;
        ManualJournalCreditAccountComboBox.ItemsSource = _chartAccounts;

        AuditLogsDataGrid.ItemsSource = _auditLogs;

        InvoiceInstallmentCountTextBox.Text = "2";
        InvoiceDiscountTypeComboBox.SelectedIndex = 0;
        InvoiceFirstDueDatePicker.SelectedDate = DateTime.Today.AddMonths(1);
        PaymentMethodComboBox.SelectedIndex = 0;
        PaymentDatePicker.SelectedDate = DateTime.Today;

        PaymentInstallmentComboBox.SelectionChanged += (_, _) =>
        {
            if (PaymentInstallmentComboBox.SelectedItem is InstallmentRecord installment)
            {
                PaymentAmountTextBox.Text = installment.OutstandingAmount.ToString(CultureInfo.InvariantCulture);
            }
        };

        RefreshEducationCollections();
    }

    private void InitializeReportingModule()
    {
        var now = DateTime.Today;
        ReportFromDatePicker.SelectedDate = new DateTime(now.Year, now.Month, 1);
        ReportToDatePicker.SelectedDate = now;
        RefreshReports();
    }

    private void RefreshEducationCollections()
    {
        var selectedStudentId = (InvoiceStudentComboBox.SelectedItem as StudentRecord)?.Id;
        var selectedCourseId = (InvoiceCourseComboBox.SelectedItem as CourseRecord)?.Id;
        var selectedInvoiceId = (PaymentInvoiceComboBox.SelectedItem as TuitionInvoice)?.Id;
        var selectedInstallmentId = (PaymentInstallmentComboBox.SelectedItem as InstallmentRecord)?.Id;
        var selectedPaymentAccountId = (PaymentAccountComboBox.SelectedItem as FinancialAccount)?.Id;
        var selectedDebitCode = (ManualJournalDebitAccountComboBox.SelectedItem as ChartAccount)?.Code;
        var selectedCreditCode = (ManualJournalCreditAccountComboBox.SelectedItem as ChartAccount)?.Code;

        _students.Clear();
        foreach (var student in _appData.Students.Where(x => x.IsActive).OrderBy(x => x.FullName, StringComparer.OrdinalIgnoreCase))
        {
            _students.Add(student);
        }

        _courses.Clear();
        foreach (var course in _appData.Courses.Where(x => x.IsActive).OrderBy(x => x.Title, StringComparer.OrdinalIgnoreCase))
        {
            _courses.Add(course);
        }

        _invoices.Clear();
        foreach (var invoice in _appData.TuitionInvoices
                     .OrderByDescending(x => x.IssueDate)
                     .ThenByDescending(x => x.CreatedAt))
        {
            _invoices.Add(invoice);
        }

        _chartAccounts.Clear();
        foreach (var account in _appData.ChartOfAccounts.OrderBy(x => x.Code, StringComparer.OrdinalIgnoreCase))
        {
            _chartAccounts.Add(account);
        }

        _journalEntries.Clear();
        foreach (var entry in _appData.JournalEntries
                     .OrderByDescending(x => x.Date)
                     .ThenByDescending(x => x.CreatedAt)
                     .Take(250))
        {
            _journalEntries.Add(entry);
        }

        _auditLogs.Clear();
        foreach (var log in _appData.AuditLogs
                     .OrderByDescending(x => x.Timestamp)
                     .Take(250))
        {
            _auditLogs.Add(log);
        }

        var activeAccounts = _accounts.Where(x => x.IsActive).ToList();
        PaymentAccountComboBox.ItemsSource = activeAccounts;

        if (!string.IsNullOrWhiteSpace(selectedStudentId))
        {
            InvoiceStudentComboBox.SelectedItem = _students.FirstOrDefault(x => x.Id == selectedStudentId);
        }

        if (InvoiceStudentComboBox.SelectedItem is null && _students.Count > 0)
        {
            InvoiceStudentComboBox.SelectedIndex = 0;
        }

        if (!string.IsNullOrWhiteSpace(selectedCourseId))
        {
            InvoiceCourseComboBox.SelectedItem = _courses.FirstOrDefault(x => x.Id == selectedCourseId);
        }

        if (InvoiceCourseComboBox.SelectedItem is null && _courses.Count > 0)
        {
            InvoiceCourseComboBox.SelectedIndex = 0;
        }

        if (!string.IsNullOrWhiteSpace(selectedInvoiceId))
        {
            PaymentInvoiceComboBox.SelectedItem = _invoices.FirstOrDefault(x => x.Id == selectedInvoiceId);
        }

        if (PaymentInvoiceComboBox.SelectedItem is null && _invoices.Count > 0)
        {
            PaymentInvoiceComboBox.SelectedIndex = 0;
        }

        if (!string.IsNullOrWhiteSpace(selectedPaymentAccountId))
        {
            PaymentAccountComboBox.SelectedItem = activeAccounts.FirstOrDefault(x => x.Id == selectedPaymentAccountId);
        }

        if (PaymentAccountComboBox.SelectedItem is null && activeAccounts.Count > 0)
        {
            PaymentAccountComboBox.SelectedIndex = 0;
        }

        if (!string.IsNullOrWhiteSpace(selectedDebitCode))
        {
            ManualJournalDebitAccountComboBox.SelectedItem = _chartAccounts.FirstOrDefault(x => x.Code == selectedDebitCode);
        }

        if (ManualJournalDebitAccountComboBox.SelectedItem is null)
        {
            ManualJournalDebitAccountComboBox.SelectedItem = _chartAccounts.FirstOrDefault(x => x.Code == "1103") ??
                                                             _chartAccounts.FirstOrDefault();
        }

        if (!string.IsNullOrWhiteSpace(selectedCreditCode))
        {
            ManualJournalCreditAccountComboBox.SelectedItem = _chartAccounts.FirstOrDefault(x => x.Code == selectedCreditCode);
        }

        if (ManualJournalCreditAccountComboBox.SelectedItem is null)
        {
            ManualJournalCreditAccountComboBox.SelectedItem = _chartAccounts.FirstOrDefault(x => x.Code == "4101") ??
                                                              _chartAccounts.FirstOrDefault();
        }

        ApplyInvoicePagination();
        RefreshInstallmentsForSelectedInvoice(selectedInstallmentId);
        AnimateElementEntrance(InvoicesDataGrid, 0.9, 170);
        AnimateElementEntrance(JournalEntriesDataGrid, 0.9, 170);
        AnimateElementEntrance(ChartAccountsDataGrid, 0.9, 170);
    }

    private void ApplyEducationAccessControls()
    {
        var canManageEducationData = HasPermission(r => r.CanManageEducationData);
        var canManageBilling = HasPermission(r => r.CanManageBilling);
        var canRegisterTuitionPayment = HasPermission(r => r.CanRegisterTuitionPayment);
        var canViewAccounting = HasPermission(r => r.CanViewAccounting);
        var canViewReports = HasPermission(r => r.CanViewReports);
        var canBackupRestore = HasPermission(r => r.CanBackupRestore);
        var canExportExcel = HasPermission(r => r.CanExportExcel);

        BillingTab.Visibility = (canManageEducationData || canManageBilling || canRegisterTuitionPayment)
            ? Visibility.Visible
            : Visibility.Collapsed;

        AccountingTab.Visibility = canViewAccounting ? Visibility.Visible : Visibility.Collapsed;
        ReportsTab.Visibility = canViewReports ? Visibility.Visible : Visibility.Collapsed;

        InvoiceStudentComboBox.IsEnabled = canManageBilling;
        InvoiceCourseComboBox.IsEnabled = canManageBilling;
        InvoiceInstallmentCountTextBox.IsEnabled = canManageBilling;
        InvoiceDiscountTypeComboBox.IsEnabled = canManageBilling;
        InvoiceDiscountValueTextBox.IsEnabled = canManageBilling;
        InvoiceFirstDueDatePicker.IsEnabled = canManageBilling;
        InvoiceNoteTextBox.IsEnabled = canManageBilling;
        CreateInvoiceButton.IsEnabled = canManageBilling;

        PaymentInvoiceComboBox.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        PaymentInstallmentComboBox.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        PaymentAccountComboBox.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        PaymentMethodComboBox.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        PaymentAmountTextBox.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        PaymentDatePicker.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        PaymentNoteTextBox.IsEnabled = canRegisterTuitionPayment || canManageBilling;
        RegisterTuitionPaymentButton.IsEnabled = canRegisterTuitionPayment || canManageBilling;

        StudentFullNameTextBox.IsEnabled = canManageEducationData;
        StudentCodeTextBox.IsEnabled = canManageEducationData;
        StudentPhoneTextBox.IsEnabled = canManageEducationData;
        AddStudentButton.IsEnabled = canManageEducationData;

        CourseTitleTextBox.IsEnabled = canManageEducationData;
        CourseGroupTextBox.IsEnabled = canManageEducationData;
        CourseInstructorTextBox.IsEnabled = canManageEducationData;
        CourseSessionsTextBox.IsEnabled = canManageEducationData;
        CourseTuitionTextBox.IsEnabled = canManageEducationData;
        AddCourseButton.IsEnabled = canManageEducationData;

        InvoicesDataGrid.IsEnabled = canManageBilling || canRegisterTuitionPayment || canViewReports;
        PrevInvoicePageButton.IsEnabled = (canManageBilling || canRegisterTuitionPayment || canViewReports) && _invoicePageIndex > 0;
        NextInvoicePageButton.IsEnabled = canManageBilling || canRegisterTuitionPayment || canViewReports;

        ChartAccountsDataGrid.IsEnabled = canViewAccounting;
        JournalEntriesDataGrid.IsEnabled = canViewAccounting;

        var canCreateManualJournal = canViewAccounting && HasPermission(r => r.CanAddTransaction);
        ManualJournalDescriptionTextBox.IsEnabled = canCreateManualJournal;
        ManualJournalDebitAccountComboBox.IsEnabled = canCreateManualJournal;
        ManualJournalCreditAccountComboBox.IsEnabled = canCreateManualJournal;
        ManualJournalAmountTextBox.IsEnabled = canCreateManualJournal;

        RefreshReportButton.IsEnabled = canViewReports;
        ExportReportExcelButton.IsEnabled = canViewReports && canExportExcel;
        ExportReportExcelButton.Visibility = canViewReports && canExportExcel ? Visibility.Visible : Visibility.Collapsed;

        BackupDataButton.IsEnabled = canBackupRestore;
        RestoreDataButton.IsEnabled = canBackupRestore;
        BackupDataButton.Visibility = canBackupRestore ? Visibility.Visible : Visibility.Collapsed;
        RestoreDataButton.Visibility = canBackupRestore ? Visibility.Visible : Visibility.Collapsed;
    }

    private void ThemeToggle_Click(object sender, RoutedEventArgs e)
    {
        _isDarkTheme = !_isDarkTheme;
        _appData.ThemeMode = _isDarkTheme ? "Dark" : "Light";
        _dataStore.Save(_appData);
        ApplyTheme();
        ShowToast(_isDarkTheme ? "تم تیره فعال شد." : "تم روشن فعال شد.");
    }

    private void ApplyTheme()
    {
        SetBrushColor("PrimaryBrush", _isDarkTheme ? Color.FromRgb(78, 146, 255) : Color.FromRgb(45, 140, 255));
        SetBrushColor("PrimaryDarkBrush", _isDarkTheme ? Color.FromRgb(143, 110, 255) : Color.FromRgb(109, 77, 255));
        SetBrushColor("TextBrush", _isDarkTheme ? Color.FromRgb(231, 238, 252) : Color.FromRgb(20, 33, 62));
        SetBrushColor("MutedTextBrush", _isDarkTheme ? Color.FromRgb(172, 185, 212) : Color.FromRgb(99, 112, 138));
        SetBrushColor("CardBrush", _isDarkTheme ? Color.FromRgb(29, 38, 58) : Color.FromRgb(255, 255, 255));
        SetBrushColor("CardAltBrush", _isDarkTheme ? Color.FromRgb(36, 48, 72) : Color.FromRgb(245, 248, 255));
        SetBrushColor("LineBrush", _isDarkTheme ? Color.FromRgb(71, 87, 118) : Color.FromRgb(215, 225, 243));
        SetBrushColor("InputBrush", _isDarkTheme ? Color.FromRgb(37, 49, 74) : Color.FromRgb(248, 250, 255));
        SetBrushColor("InputBorderBrush", _isDarkTheme ? Color.FromRgb(85, 104, 142) : Color.FromRgb(201, 216, 242));
        SetBrushColor("InputFocusBrush", _isDarkTheme ? Color.FromRgb(108, 161, 255) : Color.FromRgb(77, 134, 255));
        SetBrushColor("RowHoverBrush", _isDarkTheme ? Color.FromRgb(45, 61, 91) : Color.FromRgb(238, 244, 255));
        SetBrushColor("RowSelectedBrush", _isDarkTheme ? Color.FromRgb(56, 74, 110) : Color.FromRgb(228, 238, 255));

        SetBrushColor("KpiIncomeBrush", _isDarkTheme ? Color.FromRgb(33, 59, 57) : Color.FromRgb(234, 251, 242));
        SetBrushColor("KpiExpenseBrush", _isDarkTheme ? Color.FromRgb(69, 51, 41) : Color.FromRgb(255, 244, 234));
        SetBrushColor("KpiBalanceBrush", _isDarkTheme ? Color.FromRgb(33, 54, 74) : Color.FromRgb(236, 243, 255));
        SetBrushColor("KpiCountBrush", _isDarkTheme ? Color.FromRgb(47, 53, 72) : Color.FromRgb(245, 247, 252));

        if (Resources["PrimaryGradientBrush"] is LinearGradientBrush primaryGradient)
        {
            primaryGradient.GradientStops.Clear();
            if (_isDarkTheme)
            {
                primaryGradient.GradientStops.Add(new GradientStop(Color.FromRgb(78, 146, 255), 0));
                primaryGradient.GradientStops.Add(new GradientStop(Color.FromRgb(143, 110, 255), 1));
            }
            else
            {
                primaryGradient.GradientStops.Add(new GradientStop(Color.FromRgb(45, 140, 255), 0));
                primaryGradient.GradientStops.Add(new GradientStop(Color.FromRgb(109, 77, 255), 1));
            }
        }

        if (Resources["AppBgBrush"] is LinearGradientBrush appBackground)
        {
            appBackground.GradientStops.Clear();
            if (_isDarkTheme)
            {
                appBackground.GradientStops.Add(new GradientStop(Color.FromRgb(16, 24, 42), 0));
                appBackground.GradientStops.Add(new GradientStop(Color.FromRgb(22, 34, 56), 0.6));
                appBackground.GradientStops.Add(new GradientStop(Color.FromRgb(17, 26, 47), 1));
            }
            else
            {
                appBackground.GradientStops.Add(new GradientStop(Color.FromRgb(242, 247, 255), 0));
                appBackground.GradientStops.Add(new GradientStop(Color.FromRgb(236, 243, 255), 0.6));
                appBackground.GradientStops.Add(new GradientStop(Color.FromRgb(247, 250, 255), 1));
            }
        }

        SidebarBorder.Background = new SolidColorBrush(_isDarkTheme
            ? Color.FromRgb(22, 31, 52)
            : Color.FromRgb(25, 52, 102));

        ThemeToggleButton.Background = new SolidColorBrush(_isDarkTheme
            ? Color.FromRgb(53, 68, 102)
            : Color.FromRgb(54, 76, 132));
        ThemeToggleButton.BorderBrush = new SolidColorBrush(_isDarkTheme
            ? Color.FromRgb(68, 87, 130)
            : Color.FromRgb(65, 91, 153));
        ThemeToggleButton.Content = _isSidebarCollapsed
            ? (_isDarkTheme ? "☀" : "☾")
            : (_isDarkTheme ? "حالت روشن" : "حالت تیره");

        if (DashboardSkeletonOverlay is not null)
        {
            DashboardSkeletonOverlay.Background = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(170, 20, 29, 48)
                : Color.FromArgb(204, 255, 255, 255));
        }

        if (ReportsSkeletonOverlay is not null)
        {
            ReportsSkeletonOverlay.Background = new SolidColorBrush(_isDarkTheme
                ? Color.FromArgb(170, 20, 29, 48)
                : Color.FromArgb(204, 255, 255, 255));
        }
    }

    private void SetBrushColor(string key, Color color)
    {
        if (Resources[key] is SolidColorBrush brush)
        {
            brush.Color = color;
        }
    }

    private void ToggleSidebar_Click(object sender, RoutedEventArgs e)
    {
        SetSidebarCollapsed(!_isSidebarCollapsed, true);
    }

    private void SetSidebarCollapsed(bool collapsed, bool animate)
    {
        _isSidebarCollapsed = collapsed;
        var targetWidth = collapsed ? 88 : 260;

        if (animate)
        {
            var widthAnimation = new DoubleAnimation(targetWidth, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut }
            };
            SidebarBorder.BeginAnimation(FrameworkElement.WidthProperty, widthAnimation);
        }
        else
        {
            SidebarBorder.Width = targetWidth;
        }

        SidebarTitleTextBlock.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        SidebarSubtitleTextBlock.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        SidebarUserCaptionTextBlock.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        SidebarRoleTextBlock.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        SidebarUserCardBorder.Padding = collapsed ? new Thickness(8) : new Thickness(12);
        SidebarBorder.Padding = collapsed ? new Thickness(10, 14, 10, 14) : new Thickness(18);

        SidebarCollapseButton.Content = collapsed ? "☰" : "✕";
        ThemeToggleButton.Content = collapsed
            ? (_isDarkTheme ? "☀" : "☾")
            : (_isDarkTheme ? "حالت روشن" : "حالت تیره");
    }

    private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.Source is not TabControl)
        {
            return;
        }

        if (MainTabControl.SelectedContent is not UIElement content)
        {
            return;
        }

        content.Opacity = 0;
        var fadeAnimation = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        content.BeginAnimation(UIElement.OpacityProperty, fadeAnimation);
    }

    private void AnimateElementEntrance(UIElement element, double fromOpacity = 0.88, int durationMs = 210)
    {
        element.Opacity = fromOpacity;
        var animation = new DoubleAnimation(fromOpacity, 1, TimeSpan.FromMilliseconds(durationMs))
        {
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        element.BeginAnimation(UIElement.OpacityProperty, animation);
    }

    private void ShowSkeletonOverlay(Border overlay, UIElement content)
    {
        overlay.Visibility = Visibility.Visible;
        overlay.Opacity = 1;
        content.Opacity = 0.9;

        var overlayAnimation = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(230))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        overlayAnimation.Completed += (_, _) =>
        {
            overlay.Visibility = Visibility.Collapsed;
            overlay.Opacity = 1;
        };
        overlay.BeginAnimation(UIElement.OpacityProperty, overlayAnimation);

        var contentAnimation = new DoubleAnimation(0.9, 1, TimeSpan.FromMilliseconds(220))
        {
            BeginTime = TimeSpan.FromMilliseconds(120),
            EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut }
        };
        content.BeginAnimation(UIElement.OpacityProperty, contentAnimation);
    }

    private void AddStudent_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageEducationData))
        {
            MessageBox.Show("شما دسترسی مدیریت دانشجو را ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var fullName = StudentFullNameTextBox.Text.Trim();
        var studentCode = StudentCodeTextBox.Text.Trim();
        var phone = StudentPhoneTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(studentCode))
        {
            MessageBox.Show("نام دانشجو و کد دانشجویی الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (_appData.Students.Any(x => x.StudentCode.Equals(studentCode, StringComparison.OrdinalIgnoreCase)))
        {
            MessageBox.Show("کد دانشجویی تکراری است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var student = new StudentRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            FullName = fullName,
            StudentCode = studentCode,
            Phone = phone,
            IsActive = true,
            CreatedAt = DateTime.Now
        };

        _appData.Students.Add(student);
        AddAudit("Create", "Student", student.Id, $"دانشجو {fullName} ایجاد شد.");
        _dataStore.Save(_appData);

        RefreshCollections();

        InvoiceStudentComboBox.SelectedItem = _students.FirstOrDefault(x => x.Id == student.Id);
        StudentFullNameTextBox.Text = string.Empty;
        StudentCodeTextBox.Text = string.Empty;
        StudentPhoneTextBox.Text = string.Empty;

        ShowToast("دانشجو با موفقیت اضافه شد.");
    }

    private void AddCourse_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageEducationData))
        {
            MessageBox.Show("شما دسترسی مدیریت دوره را ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var title = CourseTitleTextBox.Text.Trim();
        var group = CourseGroupTextBox.Text.Trim();
        var instructor = CourseInstructorTextBox.Text.Trim();
        var sessionsText = CourseSessionsTextBox.Text.Trim();
        var tuitionText = CourseTuitionTextBox.Text.Trim();

        if (string.IsNullOrWhiteSpace(title))
        {
            MessageBox.Show("عنوان دوره الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseAmount(tuitionText, out var tuition) || tuition <= 0)
        {
            MessageBox.Show("شهریه دوره معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var sessions = 0;
        if (!string.IsNullOrWhiteSpace(sessionsText) && !int.TryParse(sessionsText, NumberStyles.Integer, CultureInfo.InvariantCulture, out sessions))
        {
            MessageBox.Show("تعداد جلسات معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var course = new CourseRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            Title = title,
            GroupName = group,
            InstructorName = instructor,
            Sessions = sessions,
            TuitionFee = tuition,
            IsActive = true
        };

        _appData.Courses.Add(course);
        AddAudit("Create", "Course", course.Id, $"دوره {title} ایجاد شد.");
        _dataStore.Save(_appData);

        RefreshCollections();
        InvoiceCourseComboBox.SelectedItem = _courses.FirstOrDefault(x => x.Id == course.Id);

        CourseTitleTextBox.Text = string.Empty;
        CourseGroupTextBox.Text = string.Empty;
        CourseInstructorTextBox.Text = string.Empty;
        CourseSessionsTextBox.Text = string.Empty;
        CourseTuitionTextBox.Text = string.Empty;

        ShowToast("دوره با موفقیت اضافه شد.");
    }

    private void CreateInvoice_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanManageBilling))
        {
            MessageBox.Show("شما دسترسی صدور صورتحساب ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (InvoiceStudentComboBox.SelectedItem is not StudentRecord student)
        {
            MessageBox.Show("دانشجو را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (InvoiceCourseComboBox.SelectedItem is not CourseRecord course)
        {
            MessageBox.Show("دوره را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!int.TryParse(InvoiceInstallmentCountTextBox.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var installmentCount) ||
            installmentCount < 1 || installmentCount > 24)
        {
            MessageBox.Show("تعداد اقساط باید بین 1 تا 24 باشد.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var discountType = (InvoiceDiscountTypeComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "none";
        var discountValueText = InvoiceDiscountValueTextBox.Text.Trim();

        var discountValue = 0m;
        if (discountType != "none")
        {
            if (!TryParseAmount(discountValueText, out discountValue) || discountValue < 0)
            {
                MessageBox.Show("مقدار تخفیف معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }

        var grossAmount = course.TuitionFee;
        var discountAmount = 0m;
        switch (discountType)
        {
            case "percent":
                if (discountValue > 100)
                {
                    MessageBox.Show("تخفیف درصدی نمی‌تواند بیشتر از 100 باشد.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                discountAmount = Math.Round(grossAmount * discountValue / 100m, 0, MidpointRounding.AwayFromZero);
                break;
            case "fixed":
                if (discountValue > grossAmount)
                {
                    MessageBox.Show("تخفیف مقطوع از مبلغ شهریه بیشتر است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                discountAmount = discountValue;
                break;
            case "none":
                break;
            default:
                MessageBox.Show("نوع تخفیف معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
        }

        var netAmount = grossAmount - discountAmount;
        if (netAmount <= 0)
        {
            MessageBox.Show("مبلغ نهایی صورتحساب باید بیشتر از صفر باشد.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var firstDueDate = InvoiceFirstDueDatePicker.SelectedDate ?? DateTime.Today.AddMonths(1);
        var invoice = new TuitionInvoice
        {
            Id = Guid.NewGuid().ToString("N"),
            InvoiceNumber = NextSequenceNumber("INV", _appData.TuitionInvoices.Select(x => x.InvoiceNumber)),
            StudentId = student.Id,
            StudentName = student.FullName,
            CourseId = course.Id,
            CourseTitle = course.Title,
            GrossAmount = grossAmount,
            DiscountType = discountType,
            DiscountValue = discountValue,
            NetAmount = netAmount,
            IssueDate = DateTime.Today,
            Status = "unpaid",
            Note = InvoiceNoteTextBox.Text.Trim(),
            CreatedAt = DateTime.Now
        };

        var installmentBase = Math.Round(netAmount / installmentCount, 0, MidpointRounding.AwayFromZero);
        var allocated = 0m;
        for (var i = 1; i <= installmentCount; i++)
        {
            var amount = i == installmentCount ? netAmount - allocated : installmentBase;
            allocated += amount;
            var dueDate = firstDueDate.Date.AddMonths(i - 1);

            invoice.Installments.Add(new InstallmentRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                InvoiceId = invoice.Id,
                InstallmentNumber = i,
                Amount = amount,
                PaidAmount = 0,
                DueDate = dueDate,
                Status = dueDate < DateTime.Today ? "overdue" : "pending",
                PaymentMethod = string.Empty,
                AccountName = string.Empty,
                Note = string.Empty
            });
        }

        invoice.Status = ResolveInvoiceStatus(invoice);
        _appData.TuitionInvoices.Add(invoice);

        var receivableAccount = ResolveChartAccount("1103", "حساب‌های دریافتنی دانشجو");
        var revenueAccount = ResolveChartAccount("4101", "درآمد شهریه");

        _appData.JournalEntries.Add(CreateJournalEntry(
            date: invoice.IssueDate,
            referenceType: "invoice",
            referenceId: invoice.Id,
            description: $"صدور صورتحساب {invoice.InvoiceNumber} برای {invoice.StudentName}",
            lines:
            [
                new JournalLine
                {
                    AccountCode = receivableAccount.Code,
                    AccountTitle = receivableAccount.Title,
                    Debit = invoice.NetAmount,
                    Credit = 0,
                    Note = "بدهکار"
                },
                new JournalLine
                {
                    AccountCode = revenueAccount.Code,
                    AccountTitle = revenueAccount.Title,
                    Debit = 0,
                    Credit = invoice.NetAmount,
                    Note = "بستانکار"
                }
            ]));

        AddAudit("Create", "TuitionInvoice", invoice.Id, $"صورتحساب {invoice.InvoiceNumber} ایجاد شد.");
        _dataStore.Save(_appData);

        RefreshCollections();
        PaymentInvoiceComboBox.SelectedItem = _invoices.FirstOrDefault(x => x.Id == invoice.Id);

        InvoiceInstallmentCountTextBox.Text = "2";
        InvoiceDiscountTypeComboBox.SelectedIndex = 0;
        InvoiceDiscountValueTextBox.Text = string.Empty;
        InvoiceNoteTextBox.Text = string.Empty;
        InvoiceFirstDueDatePicker.SelectedDate = DateTime.Today.AddMonths(1);

        ShowToast("صورتحساب و سند اتومات ثبت شد.");
    }

    private void PaymentInvoiceComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        RefreshInstallmentsForSelectedInvoice();
    }

    private void RefreshInstallmentsForSelectedInvoice(string? selectedInstallmentId = null)
    {
        if (string.IsNullOrWhiteSpace(selectedInstallmentId))
        {
            selectedInstallmentId = (PaymentInstallmentComboBox.SelectedItem as InstallmentRecord)?.Id;
        }

        _paymentInstallments.Clear();

        if (PaymentInvoiceComboBox.SelectedItem is not TuitionInvoice invoice)
        {
            PaymentAmountTextBox.Text = string.Empty;
            return;
        }

        foreach (var installment in invoice.Installments
                     .Where(x => x.OutstandingAmount > 0)
                     .OrderBy(x => x.InstallmentNumber))
        {
            _paymentInstallments.Add(installment);
        }

        if (!string.IsNullOrWhiteSpace(selectedInstallmentId))
        {
            PaymentInstallmentComboBox.SelectedItem = _paymentInstallments.FirstOrDefault(x => x.Id == selectedInstallmentId);
        }

        if (PaymentInstallmentComboBox.SelectedItem is null && _paymentInstallments.Count > 0)
        {
            PaymentInstallmentComboBox.SelectedIndex = 0;
        }

        if (PaymentInstallmentComboBox.SelectedItem is InstallmentRecord currentInstallment)
        {
            PaymentAmountTextBox.Text = currentInstallment.OutstandingAmount.ToString(CultureInfo.InvariantCulture);
        }
        else
        {
            PaymentAmountTextBox.Text = string.Empty;
        }
    }

    private void RegisterTuitionPayment_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanRegisterTuitionPayment))
        {
            MessageBox.Show("شما دسترسی ثبت پرداخت شهریه ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (PaymentInvoiceComboBox.SelectedItem is not TuitionInvoice invoice)
        {
            MessageBox.Show("صورتحساب را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (PaymentInstallmentComboBox.SelectedItem is not InstallmentRecord installment)
        {
            MessageBox.Show("قسط را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (PaymentAccountComboBox.SelectedItem is not FinancialAccount account)
        {
            MessageBox.Show("حساب دریافت را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseAmount(PaymentAmountTextBox.Text.Trim(), out var amount) || amount <= 0)
        {
            MessageBox.Show("مبلغ پرداخت معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (amount > installment.OutstandingAmount)
        {
            MessageBox.Show("مبلغ پرداخت از مانده قسط بیشتر است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var paymentDate = PaymentDatePicker.SelectedDate ?? DateTime.Today;
        var paymentMethod = (PaymentMethodComboBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "cash";
        var paymentMethodLabel = GetPaymentMethodLabel(paymentMethod);
        var note = PaymentNoteTextBox.Text.Trim();

        installment.PaidAmount += amount;
        installment.AccountName = account.Name;
        installment.PaymentMethod = paymentMethod;
        installment.LastPaymentDate = paymentDate;
        installment.Note = note;
        installment.Status = ResolveInstallmentStatus(installment);
        invoice.Status = ResolveInvoiceStatus(invoice);

        _appData.Transactions.Add(new TransactionRecord
        {
            Id = Guid.NewGuid().ToString("N"),
            Type = "income",
            Title = $"دریافت شهریه - {invoice.StudentName}",
            Category = "شهریه",
            AccountName = account.Name,
            Amount = amount,
            Date = paymentDate,
            Note = $"صورتحساب {invoice.InvoiceNumber} | قسط {installment.InstallmentNumber} | {paymentMethodLabel}" +
                   (string.IsNullOrWhiteSpace(note) ? string.Empty : $" | {note}"),
            CreatedAt = DateTime.Now
        });

        var debitAccount = ResolveChartAccount(ResolveCashOrBankAccountCode(account), ResolveCashOrBankTitle(account));
        var receivableAccount = ResolveChartAccount("1103", "حساب‌های دریافتنی دانشجو");

        _appData.JournalEntries.Add(CreateJournalEntry(
            date: paymentDate,
            referenceType: "payment",
            referenceId: invoice.Id,
            description: $"دریافت شهریه {invoice.InvoiceNumber} - قسط {installment.InstallmentNumber}",
            lines:
            [
                new JournalLine
                {
                    AccountCode = debitAccount.Code,
                    AccountTitle = debitAccount.Title,
                    Debit = amount,
                    Credit = 0,
                    Note = paymentMethodLabel
                },
                new JournalLine
                {
                    AccountCode = receivableAccount.Code,
                    AccountTitle = receivableAccount.Title,
                    Debit = 0,
                    Credit = amount,
                    Note = "تسویه قسط"
                }
            ]));

        AddAudit("Create", "TuitionPayment", installment.Id, $"پرداخت شهریه برای {invoice.InvoiceNumber} ثبت شد.");
        _dataStore.Save(_appData);

        var selectedInvoiceId = invoice.Id;

        RefreshCollections();
        RefreshDashboard();

        PaymentInvoiceComboBox.SelectedItem = _invoices.FirstOrDefault(x => x.Id == selectedInvoiceId);
        PaymentNoteTextBox.Text = string.Empty;
        PaymentDatePicker.SelectedDate = DateTime.Today;

        ShowToast("پرداخت شهریه و سند اتومات ثبت شد.");
    }

    private void PrevInvoicePage_Click(object sender, RoutedEventArgs e)
    {
        if (_invoicePageIndex <= 0)
        {
            return;
        }

        _invoicePageIndex--;
        ApplyInvoicePagination();
    }

    private void NextInvoicePage_Click(object sender, RoutedEventArgs e)
    {
        var pageCount = Math.Max(1, (int)Math.Ceiling(_invoices.Count / (double)InvoicePageSize));
        if (_invoicePageIndex >= pageCount - 1)
        {
            return;
        }

        _invoicePageIndex++;
        ApplyInvoicePagination();
    }

    private void ApplyInvoicePagination()
    {
        var total = _invoices.Count;
        var pageCount = Math.Max(1, (int)Math.Ceiling(total / (double)InvoicePageSize));
        _invoicePageIndex = Math.Clamp(_invoicePageIndex, 0, pageCount - 1);

        _pagedInvoices.Clear();
        foreach (var invoice in _invoices
                     .Skip(_invoicePageIndex * InvoicePageSize)
                     .Take(InvoicePageSize))
        {
            _pagedInvoices.Add(invoice);
        }

        InvoicePageInfoTextBlock.Text = total == 0
            ? "هیچ صورتحسابی ثبت نشده است."
            : $"صفحه {_invoicePageIndex + 1} از {pageCount} | {total.ToString("N0", PersianCulture)} رکورد";

        PrevInvoicePageButton.IsEnabled = _invoicePageIndex > 0;
        NextInvoicePageButton.IsEnabled = _invoicePageIndex < pageCount - 1;
    }

    private void CreateManualJournal_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanViewAccounting) || !HasPermission(r => r.CanAddTransaction))
        {
            MessageBox.Show("شما دسترسی ثبت سند دستی ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ManualJournalDebitAccountComboBox.SelectedItem is not ChartAccount debitAccount)
        {
            MessageBox.Show("حساب بدهکار را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (ManualJournalCreditAccountComboBox.SelectedItem is not ChartAccount creditAccount)
        {
            MessageBox.Show("حساب بستانکار را انتخاب کنید.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (debitAccount.Code.Equals(creditAccount.Code, StringComparison.OrdinalIgnoreCase))
        {
            MessageBox.Show("حساب بدهکار و بستانکار نمی‌تواند یکسان باشد.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        if (!TryParseAmount(ManualJournalAmountTextBox.Text.Trim(), out var amount) || amount <= 0)
        {
            MessageBox.Show("مبلغ سند معتبر نیست.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var description = ManualJournalDescriptionTextBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(description))
        {
            MessageBox.Show("شرح سند الزامی است.", "خطا", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var entry = CreateJournalEntry(
            date: DateTime.Today,
            referenceType: "manual",
            referenceId: Guid.NewGuid().ToString("N"),
            description: description,
            lines:
            [
                new JournalLine
                {
                    AccountCode = debitAccount.Code,
                    AccountTitle = debitAccount.Title,
                    Debit = amount,
                    Credit = 0,
                    Note = "بدهکار"
                },
                new JournalLine
                {
                    AccountCode = creditAccount.Code,
                    AccountTitle = creditAccount.Title,
                    Debit = 0,
                    Credit = amount,
                    Note = "بستانکار"
                }
            ]);

        _appData.JournalEntries.Add(entry);
        AddAudit("Create", "JournalEntry", entry.Id, $"سند دستی {entry.EntryNumber} ایجاد شد.");
        _dataStore.Save(_appData);

        RefreshCollections();

        ManualJournalDescriptionTextBox.Text = string.Empty;
        ManualJournalAmountTextBox.Text = string.Empty;

        ShowToast("سند دستی ثبت شد.");
    }

    private void RefreshReports_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanViewReports))
        {
            MessageBox.Show("شما دسترسی نمایش گزارش‌ها را ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        RefreshReports();
        ShowToast("گزارش‌ها بروزرسانی شد.");
    }

    private void RefreshReports()
    {
        GetReportRange(out var from, out var to);

        var transactions = _appData.Transactions
            .Where(x => x.Date.Date >= from && x.Date.Date <= to)
            .ToList();

        var revenue = transactions.Where(x => x.Type == "income").Sum(x => x.Amount);
        var expense = transactions.Where(x => x.Type == "expense").Sum(x => x.Amount);
        var profit = revenue - expense;

        var receivable = _appData.TuitionInvoices.Sum(x => x.OutstandingAmount);
        var overdue = _appData.TuitionInvoices
            .SelectMany(x => x.Installments)
            .Where(x => x.DueDate.Date >= from && x.DueDate.Date <= to && x.OutstandingAmount > 0 && x.DueDate.Date < DateTime.Today)
            .Sum(x => x.OutstandingAmount);

        ReportRevenueTextBlock.Text = FormatAmount(revenue);
        ReportExpenseTextBlock.Text = FormatAmount(expense);
        ReportProfitTextBlock.Text = FormatAmount(profit);
        ReportReceivableTextBlock.Text = FormatAmount(receivable);
        ReportOverdueTextBlock.Text = FormatAmount(overdue);

        var max = Math.Max(Math.Max(revenue, expense), Math.Max(receivable, overdue));
        if (max <= 0)
        {
            max = 1;
        }

        ReportRevenueBar.Value = (double)(revenue / max) * 100;
        ReportExpenseBar.Value = (double)(expense / max) * 100;
        ReportReceivableBar.Value = (double)(overdue / max) * 100;

        ShowSkeletonOverlay(ReportsSkeletonOverlay, ReportsRootGrid);
        AnimateElementEntrance(AuditLogsDataGrid, 0.9, 190);
    }

    private void ExportReportExcel_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanViewReports) || !HasPermission(r => r.CanExportExcel))
        {
            MessageBox.Show("شما دسترسی خروجی گزارش اکسل ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        GetReportRange(out var from, out var to);

        var transactions = _appData.Transactions
            .Where(x => x.Date.Date >= from && x.Date.Date <= to)
            .OrderByDescending(x => x.Date)
            .ThenByDescending(x => x.CreatedAt)
            .ToList();

        var invoices = _appData.TuitionInvoices
            .OrderByDescending(x => x.IssueDate)
            .ThenByDescending(x => x.CreatedAt)
            .ToList();

        var revenue = transactions.Where(x => x.Type == "income").Sum(x => x.Amount);
        var expense = transactions.Where(x => x.Type == "expense").Sum(x => x.Amount);
        var profit = revenue - expense;
        var receivable = invoices.Sum(x => x.OutstandingAmount);
        var overdue = invoices.SelectMany(x => x.Installments)
            .Where(x => x.DueDate.Date >= from && x.DueDate.Date <= to && x.OutstandingAmount > 0 && x.DueDate.Date < DateTime.Today)
            .Sum(x => x.OutstandingAmount);

        var dialog = new SaveFileDialog
        {
            Filter = "CSV (Excel) (*.csv)|*.csv",
            DefaultExt = "csv",
            AddExtension = true,
            FileName = $"report-{DateTime.Now:yyyyMMdd-HHmm}.csv"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        File.WriteAllText(
            dialog.FileName,
            BuildReportCsv(from, to, transactions, invoices, revenue, expense, profit, receivable, overdue),
            new UTF8Encoding(true));

        AddAudit("Export", "Report", "csv", $"خروجی گزارش در {Path.GetFileName(dialog.FileName)} ثبت شد.");
        _dataStore.Save(_appData);
        RefreshCollections();

        ShowToast("خروجی گزارش اکسل ذخیره شد.");
    }

    private static string BuildReportCsv(
        DateTime from,
        DateTime to,
        IReadOnlyCollection<TransactionRecord> transactions,
        IReadOnlyCollection<TuitionInvoice> invoices,
        decimal revenue,
        decimal expense,
        decimal profit,
        decimal receivable,
        decimal overdue)
    {
        var sb = new StringBuilder();

        sb.AppendLine("Section,From,To,Revenue,Expense,Profit,Receivable,Overdue");
        sb.AppendLine(string.Join(",", new[]
        {
            EscapeCsv("Summary"),
            EscapeCsv(from.ToString("yyyy-MM-dd")),
            EscapeCsv(to.ToString("yyyy-MM-dd")),
            EscapeCsv(revenue.ToString(CultureInfo.InvariantCulture)),
            EscapeCsv(expense.ToString(CultureInfo.InvariantCulture)),
            EscapeCsv(profit.ToString(CultureInfo.InvariantCulture)),
            EscapeCsv(receivable.ToString(CultureInfo.InvariantCulture)),
            EscapeCsv(overdue.ToString(CultureInfo.InvariantCulture))
        }));

        sb.AppendLine();
        sb.AppendLine("Transactions");
        sb.AppendLine("Date,Type,Title,Category,Account,Amount,Note");
        foreach (var row in transactions)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                EscapeCsv(row.Date.ToString("yyyy-MM-dd")),
                EscapeCsv(row.TypeLabel),
                EscapeCsv(row.Title),
                EscapeCsv(row.Category),
                EscapeCsv(row.AccountName),
                EscapeCsv(row.Amount.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(row.Note)
            }));
        }

        sb.AppendLine();
        sb.AppendLine("TuitionInvoices");
        sb.AppendLine("InvoiceNumber,Student,Course,IssueDate,NetAmount,PaidAmount,OutstandingAmount,Status");
        foreach (var invoice in invoices)
        {
            sb.AppendLine(string.Join(",", new[]
            {
                EscapeCsv(invoice.InvoiceNumber),
                EscapeCsv(invoice.StudentName),
                EscapeCsv(invoice.CourseTitle),
                EscapeCsv(invoice.IssueDate.ToString("yyyy-MM-dd")),
                EscapeCsv(invoice.NetAmount.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(invoice.PaidAmount.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(invoice.OutstandingAmount.ToString(CultureInfo.InvariantCulture)),
                EscapeCsv(invoice.Status)
            }));
        }

        return sb.ToString();
    }

    private void BackupData_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanBackupRestore))
        {
            MessageBox.Show("شما دسترسی پشتیبان‌گیری ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new SaveFileDialog
        {
            Filter = "JSON Backup (*.json)|*.json",
            DefaultExt = "json",
            AddExtension = true,
            FileName = $"accounting-backup-{DateTime.Now:yyyyMMdd-HHmm}.json"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        _dataStore.BackupTo(dialog.FileName);
        AddAudit("Backup", "DataStore", "backup", $"پشتیبان در {Path.GetFileName(dialog.FileName)} ذخیره شد.");
        _dataStore.Save(_appData);
        RefreshCollections();

        ShowToast("پشتیبان‌گیری انجام شد.");
    }

    private void RestoreData_Click(object sender, RoutedEventArgs e)
    {
        if (!HasPermission(r => r.CanBackupRestore))
        {
            MessageBox.Show("شما دسترسی بازیابی ندارید.", "عدم دسترسی", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dialog = new OpenFileDialog
        {
            Filter = "JSON Backup (*.json)|*.json"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        if (!_dataStore.TryRestoreFrom(dialog.FileName, out var error))
        {
            MessageBox.Show(error, "خطا در بازیابی", MessageBoxButton.OK, MessageBoxImage.Error);
            ShowToast("بازیابی انجام نشد.", true);
            return;
        }

        _appData = _dataStore.Load();
        AddAudit("Restore", "DataStore", "restore", $"داده‌ها از {Path.GetFileName(dialog.FileName)} بازیابی شد.");
        _dataStore.Save(_appData);

        if (_currentUser is not null)
        {
            var restoredUser = _appData.Users.FirstOrDefault(x =>
                x.Username.Equals(_currentUser.Username, StringComparison.OrdinalIgnoreCase));

            if (restoredUser is null)
            {
                _currentUser = null;
                _currentRole = null;
                ShowLoginPanel();
                MessageBox.Show("کاربر فعلی در فایل بازیابی وجود ندارد. لطفا مجددا وارد شوید.", "نیاز به ورود", MessageBoxButton.OK,
                    MessageBoxImage.Information);
                return;
            }

            _currentUser = restoredUser;
            _currentRole = ResolveRole(restoredUser.RoleName);
            WelcomeTextBlock.Text = $"سلام، {restoredUser.FullName}";
            SidebarUserTextBlock.Text = restoredUser.FullName;
            SidebarRoleTextBlock.Text = $"نقش: {_currentRole?.Name ?? "-"}";
        }

        RefreshCollections();
        RefreshDashboard();
        RefreshReports();
        ApplyAccessControls();

        ShowToast("بازیابی با موفقیت انجام شد.");
    }

    private void GetReportRange(out DateTime from, out DateTime to)
    {
        from = ReportFromDatePicker.SelectedDate?.Date ?? DateTime.Today.AddMonths(-1);
        to = ReportToDatePicker.SelectedDate?.Date ?? DateTime.Today;

        if (from > to)
        {
            (from, to) = (to, from);
            ReportFromDatePicker.SelectedDate = from;
            ReportToDatePicker.SelectedDate = to;
        }
    }

    private JournalEntry CreateJournalEntry(
        DateTime date,
        string referenceType,
        string referenceId,
        string description,
        IEnumerable<JournalLine> lines)
    {
        return new JournalEntry
        {
            Id = Guid.NewGuid().ToString("N"),
            EntryNumber = NextSequenceNumber("JRN", _appData.JournalEntries.Select(x => x.EntryNumber)),
            Date = date,
            ReferenceType = referenceType,
            ReferenceId = referenceId,
            Description = description,
            CreatedBy = _currentUser?.Username ?? "system",
            CreatedAt = DateTime.Now,
            Lines = lines.ToList()
        };
    }

    private static string NextSequenceNumber(string prefix, IEnumerable<string> existingValues)
    {
        var max = 1000;
        var normalizedPrefix = $"{prefix}-";

        foreach (var value in existingValues)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var text = value.Trim();
            if (!text.StartsWith(normalizedPrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var numberPart = text[normalizedPrefix.Length..];
            if (int.TryParse(numberPart, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            {
                max = Math.Max(max, number);
            }
        }

        return $"{prefix}-{max + 1}";
    }

    private static string ResolveInstallmentStatus(InstallmentRecord installment)
    {
        if (installment.PaidAmount <= 0)
        {
            return installment.DueDate.Date < DateTime.Today ? "overdue" : "pending";
        }

        if (installment.PaidAmount >= installment.Amount)
        {
            return "paid";
        }

        return installment.DueDate.Date < DateTime.Today ? "overdue" : "partial";
    }

    private static string ResolveInvoiceStatus(TuitionInvoice invoice)
    {
        if (invoice.OutstandingAmount <= 0)
        {
            return "paid";
        }

        if (invoice.PaidAmount <= 0)
        {
            return invoice.Installments.Any(x => x.DueDate.Date < DateTime.Today && x.OutstandingAmount > 0)
                ? "overdue"
                : "unpaid";
        }

        return invoice.Installments.Any(x => x.DueDate.Date < DateTime.Today && x.OutstandingAmount > 0)
            ? "overdue"
            : "partial";
    }

    private ChartAccount ResolveChartAccount(string code, string fallbackTitle)
    {
        return _appData.ChartOfAccounts.FirstOrDefault(x => x.Code.Equals(code, StringComparison.OrdinalIgnoreCase))
               ?? _appData.ChartOfAccounts.FirstOrDefault(x => x.Title.Equals(fallbackTitle, StringComparison.OrdinalIgnoreCase))
               ?? new ChartAccount
               {
                   Code = code,
                   Title = fallbackTitle,
                   Level = "تفصیلی",
                   ParentCode = string.Empty
               };
    }

    private string ResolveCashOrBankAccountCode(FinancialAccount account)
    {
        if (account.Name.Contains("بانک", StringComparison.OrdinalIgnoreCase) ||
            account.Name.Contains("bank", StringComparison.OrdinalIgnoreCase))
        {
            return "1102";
        }

        return "1101";
    }

    private string ResolveCashOrBankTitle(FinancialAccount account)
    {
        if (account.Name.Contains("بانک", StringComparison.OrdinalIgnoreCase) ||
            account.Name.Contains("bank", StringComparison.OrdinalIgnoreCase))
        {
            return "بانک";
        }

        return "صندوق";
    }

    private static string GetPaymentMethodLabel(string method)
    {
        return method switch
        {
            "cash" => "نقدی",
            "card" => "کارت",
            "online" => "آنلاین",
            _ => "نامشخص"
        };
    }

    private void AddAudit(string action, string entity, string entityId, string description)
    {
        _appData.AuditLogs.Add(new AuditLogEntry
        {
            Id = Guid.NewGuid().ToString("N"),
            Timestamp = DateTime.Now,
            Username = _currentUser?.Username ?? "system",
            Action = action,
            Entity = entity,
            EntityId = entityId,
            Description = description
        });
    }
}

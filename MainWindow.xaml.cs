using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using CountdownWidget.Models;
using CountdownWidget.Services;
using Brush = System.Windows.Media.Brush;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace CountdownWidget;

public partial class MainWindow : Window
{
    private const int GwlExStyle = -20;
    private const int GwlpHwndParent = -8;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private const int WmMouseActivate = 0x0021;
    private const int MaNoActivate = 3;
    private const int WmWindowPosChanging = 0x0046;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoMove = 0x0002;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private static readonly IntPtr HwndBottom = new(1);
    private const int PillCount = 14;

    [StructLayout(LayoutKind.Sequential)]
    private struct WindowPos
    {
        public IntPtr hwnd;
        public IntPtr hwndInsertAfter;
        public int x;
        public int y;
        public int cx;
        public int cy;
        public uint flags;
    }

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern IntPtr SetWindowLong32(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string? lpClassName, string? lpWindowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindowEx(IntPtr hwndParent, IntPtr hwndChildAfter, string? lpszClass, string? lpszWindow);

    private static IntPtr SetWindowLongPtrCompat(IntPtr hWnd, int nIndex, IntPtr dwNewLong)
        => IntPtr.Size == 8 ? SetWindowLongPtr64(hWnd, nIndex, dwNewLong) : SetWindowLong32(hWnd, nIndex, dwNewLong);

    private static IntPtr GetDesktopHostHandle()
    {
        var progman = FindWindow("Progman", null);
        if (progman != IntPtr.Zero &&
            FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
        {
            return progman;
        }

        var worker = IntPtr.Zero;
        while ((worker = FindWindowEx(IntPtr.Zero, worker, "WorkerW", null)) != IntPtr.Zero)
        {
            if (FindWindowEx(worker, IntPtr.Zero, "SHELLDLL_DefView", null) != IntPtr.Zero)
            {
                return worker;
            }
        }

        return progman;
    }

    private const string SunIconData =
        "M12,7A5,5 0 0,1 17,12A5,5 0 0,1 12,17A5,5 0 0,1 7,12A5,5 0 0,1 12,7M12,9A3,3 0 0,0 9,12A3,3 0 0,0 12,15A3,3 0 0,0 15,12A3,3 0 0,0 12,9M12,2L14.39,4.42C13.65,4.15 12.84,4 12,4C11.16,4 10.35,4.15 9.61,4.42L12,2M3.34,7L7.5,5.29C6.83,5.88 6.26,6.6 5.83,7.41L3.34,7M3.34,17L5.83,16.59C6.26,17.4 6.83,18.12 7.5,18.71L3.34,17M12,22L9.61,19.58C10.35,19.85 11.16,20 12,20C12.84,20 13.65,19.85 14.39,19.58L12,22M20.66,17L16.5,18.71C17.17,18.12 17.74,17.4 18.17,16.59L20.66,17M20.66,7L18.17,7.41C17.74,6.6 17.17,5.88 16.5,5.29L20.66,7Z";

    private const string MoonIconData =
        "M17.75,4.09L15.22,6.03L16.13,9.09L13.5,7.28L10.87,9.09L11.78,6.03L9.25,4.09L12.44,4L13.5,1L14.56,4L17.75,4.09M21.25,11L19.61,12.25L20.2,14.23L18.5,13.06L16.8,14.23L17.39,12.25L15.75,11L17.81,10.95L18.5,9L19.19,10.95L21.25,11M18.97,15.95C19.8,15.87 20.69,17.05 20.16,17.8C19.84,18.25 19.5,18.67 19.08,19.07C15.17,23 8.84,23 4.94,19.07C1.03,15.17 1.03,8.83 4.94,4.93C5.34,4.53 5.76,4.17 6.21,3.85C6.96,3.32 8.14,4.21 8.06,5.04C7.79,7.9 8.75,10.87 10.95,13.06C13.14,15.26 16.1,16.22 18.97,15.95Z";

    private readonly DispatcherTimer _timer;
    private readonly List<Border> _pills = new();
    private WidgetSettings _settings = new();
    private bool _isAddingNew;
    private bool _isExiting;

    private WinForms.NotifyIcon? _trayIcon;
    private Drawing.Icon? _trayIconImage;
    private WinForms.ToolStripMenuItem? _darkThemeMenuItem;
    private WinForms.ToolStripMenuItem? _alwaysOnTopMenuItem;
    private WinForms.ToolStripMenuItem? _startupMenuItem;

    public MainWindow()
    {
        InitializeComponent();

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(30)
        };
        _timer.Tick += Timer_Tick;
        Activated += (_, _) =>
        {
            if (!_settings.AlwaysOnTop && EditorPanel.Visibility != Visibility.Visible)
            {
                SendToDesktopBottom();
            }
        };
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        var hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = GetWindowLong(hwnd, GwlExStyle);
        SetWindowLong(hwnd, GwlExStyle, exStyle | WsExToolWindow | WsExNoActivate);
        HwndSource.FromHwnd(hwnd)?.AddHook(WndProc);
        ApplyWindowZOrderMode();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        bool pinToDesktop = !_settings.AlwaysOnTop && EditorPanel.Visibility != Visibility.Visible;

        if (msg == WmMouseActivate && pinToDesktop)
        {
            handled = true;
            return new IntPtr(MaNoActivate);
        }

        if (msg == WmWindowPosChanging && pinToDesktop)
        {
            var pos = Marshal.PtrToStructure<WindowPos>(lParam);
            pos.hwndInsertAfter = HwndBottom;
            pos.flags &= ~SwpNoZOrder;
            Marshal.StructureToPtr(pos, lParam, false);
        }

        return IntPtr.Zero;
    }

    private void ApplyWindowZOrderMode()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        bool isEditing = EditorPanel.Visibility == Visibility.Visible;
        bool pinToDesktop = !_settings.AlwaysOnTop && !isEditing;

        int exStyle = GetWindowLong(hwnd, GwlExStyle) | WsExToolWindow;
        exStyle = pinToDesktop ? (exStyle | WsExNoActivate) : (exStyle & ~WsExNoActivate);
        SetWindowLong(hwnd, GwlExStyle, exStyle);

        IntPtr owner = _settings.AlwaysOnTop ? IntPtr.Zero : GetDesktopHostHandle();
        SetWindowLongPtrCompat(hwnd, GwlpHwndParent, owner);

        Topmost = _settings.AlwaysOnTop;
        if (pinToDesktop)
        {
            SendToDesktopBottom();
        }
    }

    private void SendToDesktopBottom()
    {
        if (_settings.AlwaysOnTop) return;
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            SetWindowPos(hwnd, HwndBottom, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
        }
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        BuildPills();

        _settings = SettingsService.Load();
        if (_settings.SettingsVersion < 2)
        {
            _settings.AlwaysOnTop = false;
            _settings.SettingsVersion = 2;
            SettingsService.Save(_settings);
        }
        if (_settings.Events.Count == 0)
        {
            _settings.Events.Add(new TargetDateItem
            {
                Title = $"New Year {DateTime.Now.Year + 1}",
                CreatedDate = DateTime.Today,
                TargetDateTime = new DateTime(DateTime.Now.Year + 1, 1, 1)
            });
            _settings.SelectedIndex = 0;
        }

        _settings.SelectedIndex = Math.Clamp(_settings.SelectedIndex, 0, _settings.Events.Count - 1);

        ThemeService.ApplyTheme(_settings.IsDarkTheme);
        RestoreWindowPosition();
        InitializeTrayIcon();
        UpdateThemeVisuals();
        UpdatePinVisuals();
        RefreshCurrentEventHeader();
        RefreshCountdown();
        ApplyWindowZOrderMode();

        _timer.Start();
    }

    private void BuildPills()
    {
        PillGrid.Children.Clear();
        _pills.Clear();
        for (int i = 0; i < PillCount; i++)
        {
            var pill = new Border
            {
                CornerRadius = new CornerRadius(6.5),
                Margin = new Thickness(2.5, 0, 2.5, 0)
            };
            _pills.Add(pill);
            PillGrid.Children.Add(pill);
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        SaveSettings();
        if (!_isExiting)
        {
            e.Cancel = true;
            Hide();
            return;
        }

        _timer.Stop();
        if (_trayIcon is not null)
        {
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _trayIcon = null;
        }
        _trayIconImage?.Dispose();
        _trayIconImage = null;
    }

    private void InitializeTrayIcon()
    {
        _trayIconImage = CreateTrayIcon();

        var menu = new WinForms.ContextMenuStrip();

        var toggleItem = new WinForms.ToolStripMenuItem("Show / Hide Widget");
        toggleItem.Click += (_, _) => ToggleWidgetVisibility();

        var addItem = new WinForms.ToolStripMenuItem("Add Countdown Date...");
        addItem.Click += (_, _) =>
        {
            ShowWidget();
            AddDateButton_Click(this, new RoutedEventArgs());
        };

        var editItem = new WinForms.ToolStripMenuItem("Edit Current Date...");
        editItem.Click += (_, _) =>
        {
            ShowWidget();
            EditDateButton_Click(this, new RoutedEventArgs());
        };

        _darkThemeMenuItem = new WinForms.ToolStripMenuItem("Dark Theme")
        {
            CheckOnClick = false,
            Checked = _settings.IsDarkTheme
        };
        _darkThemeMenuItem.Click += (_, _) => ThemeButton_Click(this, new RoutedEventArgs());

        _alwaysOnTopMenuItem = new WinForms.ToolStripMenuItem("Always on Top")
        {
            CheckOnClick = false,
            Checked = _settings.AlwaysOnTop
        };
        _alwaysOnTopMenuItem.Click += (_, _) => ToggleAlwaysOnTop();

        _startupMenuItem = new WinForms.ToolStripMenuItem("Run at Windows Startup")
        {
            CheckOnClick = false,
            Checked = StartupService.IsStartupEnabled()
        };
        _startupMenuItem.Click += (_, _) => ToggleStartup();

        var exitItem = new WinForms.ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitApplication();

        menu.Items.Add(toggleItem);
        menu.Items.Add(addItem);
        menu.Items.Add(editItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(_darkThemeMenuItem);
        menu.Items.Add(_alwaysOnTopMenuItem);
        menu.Items.Add(_startupMenuItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        menu.Items.Add(exitItem);

        _trayIcon = new WinForms.NotifyIcon
        {
            Icon = _trayIconImage,
            Text = "Countdown Widget",
            ContextMenuStrip = menu,
            Visible = true
        };

        _trayIcon.MouseClick += (_, args) =>
        {
            if (args.Button == WinForms.MouseButtons.Left)
            {
                ToggleWidgetVisibility();
            }
        };
    }

    private static Drawing.Icon CreateTrayIcon()
    {
        using var bmp = new Drawing.Bitmap(32, 32);
        using var g = Drawing.Graphics.FromImage(bmp);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.Clear(Drawing.Color.Transparent);

        using var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(24, 24, 27));
        using var path = new System.Drawing.Drawing2D.GraphicsPath();
        int r = 7;
        path.AddArc(2, 2, r * 2, r * 2, 180, 90);
        path.AddArc(30 - r * 2, 2, r * 2, r * 2, 270, 90);
        path.AddArc(30 - r * 2, 30 - r * 2, r * 2, r * 2, 0, 90);
        path.AddArc(2, 30 - r * 2, r * 2, r * 2, 90, 90);
        path.CloseFigure();
        g.FillPath(bgBrush, path);

        using var pillBrush = new Drawing.SolidBrush(Drawing.Color.White);
        using var dimBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(100, 255, 255, 255));
        g.FillRectangle(pillBrush, 8, 10, 4, 12);
        g.FillRectangle(pillBrush, 14, 10, 4, 12);
        g.FillRectangle(dimBrush, 20, 10, 4, 12);

        IntPtr hIcon = bmp.GetHicon();
        return Drawing.Icon.FromHandle(hIcon);
    }

    private void ToggleWidgetVisibility()
    {
        if (IsVisible)
        {
            Hide();
        }
        else
        {
            ShowWidget();
        }
    }

    private void ShowWidget()
    {
        Show();
        ApplyWindowZOrderMode();
        if (_settings.AlwaysOnTop)
        {
            Activate();
        }
    }

    private void ToggleAlwaysOnTop()
    {
        _settings.AlwaysOnTop = !_settings.AlwaysOnTop;
        ApplyWindowZOrderMode();
        UpdatePinVisuals();
        SaveSettings();
    }

    private void ToggleStartup()
    {
        bool targetState = !StartupService.IsStartupEnabled();
        if (StartupService.SetStartupEnabled(targetState) && _startupMenuItem is not null)
        {
            _startupMenuItem.Checked = targetState;
        }
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Close();
        System.Windows.Application.Current.Shutdown();
    }

    private void RestoreWindowPosition()
    {
        var workArea = SystemParameters.WorkArea;
        if (!double.IsNaN(_settings.WindowLeft) && !double.IsNaN(_settings.WindowTop) &&
            _settings.WindowLeft >= SystemParameters.VirtualScreenLeft - 40 &&
            _settings.WindowTop >= SystemParameters.VirtualScreenTop - 40 &&
            _settings.WindowLeft <= SystemParameters.VirtualScreenWidth - 60 &&
            _settings.WindowTop <= SystemParameters.VirtualScreenHeight - 60)
        {
            Left = _settings.WindowLeft;
            Top = _settings.WindowTop;
        }
        else
        {
            Left = workArea.Right - Width - 20;
            Top = workArea.Top + 20;
        }

        Topmost = _settings.AlwaysOnTop;
    }

    private TargetDateItem CurrentEvent => _settings.Events[_settings.SelectedIndex];

    private void RefreshCurrentEventHeader()
    {
        var ev = CurrentEvent;
        EventTitleText.Text = string.IsNullOrWhiteSpace(ev.Title) ? "Countdown" : ev.Title;

        bool hasMultiple = _settings.Events.Count > 1;
        var vis = hasMultiple ? Visibility.Visible : Visibility.Collapsed;
        PrevHoverButton.Visibility = vis;
        NextHoverButton.Visibility = vis;
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        RefreshCountdown();
    }

    private void RefreshCountdown()
    {
        var ev = CurrentEvent;
        int daysLeft = (ev.TargetDateTime.Date - DateTime.Today).Days;

        DaysRemainingText.Text = daysLeft switch
        {
            > 1 => $"In {daysLeft} days",
            1 => "In 1 day",
            0 => "Today",
            -1 => "1 day ago",
            _ => $"{Math.Abs(daysLeft)} days ago"
        };

        var created = ev.CreatedDate == default ? DateTime.Today : ev.CreatedDate.Date;
        int totalDays = Math.Max(1, (ev.TargetDateTime.Date - created).Days);
        double progress = daysLeft <= 0
            ? 1.0
            : Math.Clamp(1.0 - ((double)daysLeft / totalDays), 0.0, 1.0);
        int filledCount = (int)Math.Round(progress * PillCount);

        var filledBrush = TryFindResource("PillFilledBrush") as Brush;
        var emptyBrush = TryFindResource("PillEmptyBrush") as Brush;

        for (int i = 0; i < _pills.Count; i++)
        {
            _pills[i].Background = i < filledCount ? filledBrush : emptyBrush;
        }

        if (_trayIcon is not null)
        {
            string title = string.IsNullOrWhiteSpace(ev.Title) ? "Countdown" : ev.Title;
            string summary = $"{title}: {DaysRemainingText.Text}";
            _trayIcon.Text = summary.Length > 63 ? summary[..63] : summary;
        }
    }

    private void MainCard_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState == MouseButtonState.Pressed)
        {
            DragMove();
            ApplyWindowZOrderMode();
            SaveSettings();
        }
    }

    private void MainCard_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var pos = WinForms.Cursor.Position;
        _trayIcon?.ContextMenuStrip?.Show(pos);
    }

    private void MainCard_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBar.IsHitTestVisible = true;
        HoverBar.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(120)));
    }

    private void MainCard_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        HoverBar.IsHitTestVisible = false;
        HoverBar.BeginAnimation(OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(180)));
    }

    private void AddDateButton_Click(object sender, RoutedEventArgs e)
    {
        _isAddingNew = true;
        EditorHeadingText.Text = "Add Countdown Date";
        DeleteEventButton.Visibility = Visibility.Collapsed;
        ValidationText.Visibility = Visibility.Collapsed;

        var defaultDate = DateTime.Today.AddDays(5);
        TitleInput.Text = string.Empty;
        DayInput.Text = defaultDate.Day.ToString("D2");
        MonthInput.Text = defaultDate.Month.ToString("D2");
        YearInput.Text = defaultDate.Year.ToString("D4");

        EditorPanel.Visibility = Visibility.Visible;
        ApplyWindowZOrderMode();
        Activate();
        TitleInput.Focus();
    }

    private void EditDateButton_Click(object sender, RoutedEventArgs e)
    {
        _isAddingNew = false;
        EditorHeadingText.Text = "Edit Countdown";
        DeleteEventButton.Visibility = _settings.Events.Count > 1 ? Visibility.Visible : Visibility.Collapsed;
        ValidationText.Visibility = Visibility.Collapsed;

        var ev = CurrentEvent;
        TitleInput.Text = ev.Title;
        DayInput.Text = ev.TargetDateTime.Day.ToString("D2");
        MonthInput.Text = ev.TargetDateTime.Month.ToString("D2");
        YearInput.Text = ev.TargetDateTime.Year.ToString("D4");

        EditorPanel.Visibility = Visibility.Visible;
        ApplyWindowZOrderMode();
        Activate();
        TitleInput.Focus();
    }

    private void SaveEditorButton_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(DayInput.Text.Trim(), out int day) ||
            !int.TryParse(MonthInput.Text.Trim(), out int month) ||
            !int.TryParse(YearInput.Text.Trim(), out int year))
        {
            ShowValidation("Enter a valid numeric day, month, and year.");
            return;
        }

        DateTime targetDate;
        try
        {
            targetDate = new DateTime(year, month, day);
        }
        catch (ArgumentOutOfRangeException)
        {
            ShowValidation("That calendar date does not exist.");
            return;
        }

        string title = string.IsNullOrWhiteSpace(TitleInput.Text) ? "Countdown" : TitleInput.Text.Trim();

        if (_isAddingNew)
        {
            _settings.Events.Add(new TargetDateItem
            {
                Title = title,
                CreatedDate = DateTime.Today,
                TargetDateTime = targetDate
            });
            _settings.SelectedIndex = _settings.Events.Count - 1;
        }
        else
        {
            CurrentEvent.Title = title;
            CurrentEvent.TargetDateTime = targetDate;
        }

        EditorPanel.Visibility = Visibility.Collapsed;
        ValidationText.Visibility = Visibility.Collapsed;
        ApplyWindowZOrderMode();
        SaveSettings();
        RefreshCurrentEventHeader();
        RefreshCountdown();
    }

    private void DeleteEventButton_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.Events.Count <= 1)
        {
            return;
        }

        _settings.Events.RemoveAt(_settings.SelectedIndex);
        _settings.SelectedIndex = Math.Clamp(_settings.SelectedIndex, 0, _settings.Events.Count - 1);
        EditorPanel.Visibility = Visibility.Collapsed;
        ApplyWindowZOrderMode();
        SaveSettings();
        RefreshCurrentEventHeader();
        RefreshCountdown();
    }

    private void CancelEditorButton_Click(object sender, RoutedEventArgs e)
    {
        EditorPanel.Visibility = Visibility.Collapsed;
        ValidationText.Visibility = Visibility.Collapsed;
        ApplyWindowZOrderMode();
    }

    private void ShowValidation(string message)
    {
        ValidationText.Text = message;
        ValidationText.Visibility = Visibility.Visible;
    }

    private void PrevEventButton_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.Events.Count <= 1) return;
        _settings.SelectedIndex = (_settings.SelectedIndex - 1 + _settings.Events.Count) % _settings.Events.Count;
        SaveSettings();
        RefreshCurrentEventHeader();
        RefreshCountdown();
    }

    private void NextEventButton_Click(object sender, RoutedEventArgs e)
    {
        if (_settings.Events.Count <= 1) return;
        _settings.SelectedIndex = (_settings.SelectedIndex + 1) % _settings.Events.Count;
        SaveSettings();
        RefreshCurrentEventHeader();
        RefreshCountdown();
    }

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        _settings.IsDarkTheme = !_settings.IsDarkTheme;
        ThemeService.ApplyTheme(_settings.IsDarkTheme);
        UpdateThemeVisuals();
        RefreshCountdown();
        SaveSettings();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void UpdateThemeVisuals()
    {
        ThemeIcon.Data = Geometry.Parse(_settings.IsDarkTheme ? SunIconData : MoonIconData);
        ThemeButton.ToolTip = _settings.IsDarkTheme ? "Switch to Light Theme" : "Switch to Dark Theme";
        if (_darkThemeMenuItem is not null)
        {
            _darkThemeMenuItem.Checked = _settings.IsDarkTheme;
        }
    }

    private void UpdatePinVisuals()
    {
        if (_alwaysOnTopMenuItem is not null)
        {
            _alwaysOnTopMenuItem.Checked = _settings.AlwaysOnTop;
        }
    }

    private void SaveSettings()
    {
        _settings.WindowLeft = Left;
        _settings.WindowTop = Top;
        SettingsService.Save(_settings);
    }
}

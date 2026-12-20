using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using System.Runtime.InteropServices;

namespace BotW.SavageWind.HybridTR.Setup;

internal static class Program
{
    private static int _fatalDialogShown;

    [STAThread]
    private static void Main(string[] args)
    {
        try
        {
            // Catch failures from form construction and UI events, and write a
            // readable diagnostic instead of exiting silently.
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) =>
            {
                ReportFatal("Windows Forms UI", e.Exception);
                Application.Exit();
            };
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                var exception = e.ExceptionObject as Exception
                    ?? new Exception(Convert.ToString(e.ExceptionObject) ?? "Unknown unhandled exception.");
                ReportFatal("AppDomain", exception);
            };
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                WriteDiagnostic("Unobserved background task", e.Exception);
                e.SetObserved();
            };

            // DPI awareness is configured once through ApplicationHighDpiMode in the project file.
            ApplicationConfiguration.Initialize();
            bool postUpdate = args.Any(x => string.Equals(x, "--post-update", StringComparison.OrdinalIgnoreCase));
            Application.Run(new MainForm(postUpdate));
        }
        catch (Exception ex)
        {
            ReportFatal("Application startup", ex);
            Environment.ExitCode = 1;
        }
    }

    private static string WriteDiagnostic(string source, Exception exception)
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "BotW-SavageWind-HybridTR", "Logs");
        string file = Path.Combine(folder, "startup-errors.log");
        string entry = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source}{Environment.NewLine}" +
                       exception + Environment.NewLine + new string('-', 72) + Environment.NewLine;
        try
        {
            Directory.CreateDirectory(folder);
            File.AppendAllText(file, entry, new UTF8Encoding(false));
        }
        catch
        {
            file = Path.Combine(Path.GetTempPath(), "BotW-SavageWind-HybridTR-startup-errors.log");
            try { File.AppendAllText(file, entry, new UTF8Encoding(false)); } catch { }
        }
        return file;
    }

    private static void ReportFatal(string source, Exception exception)
    {
        string logPath = WriteDiagnostic(source, exception);
        if (Interlocked.Exchange(ref _fatalDialogShown, 1) != 0) return;
        string message = "BotW-SavageWind-HybridTR başlatılamadı veya beklenmeyen bir hata oluştu." +
                         Environment.NewLine + Environment.NewLine +
                         exception.GetType().FullName + Environment.NewLine + exception.Message +
                         Environment.NewLine + Environment.NewLine +
                         "Tanılama kaydı:" + Environment.NewLine + logPath;
        try
        {
            MessageBox.Show(message, "BotW-SavageWind-HybridTR – Başlatma Hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        catch { }
    }
}

internal enum UiLanguage { Turkish, English }
internal sealed class ThemedProgressBar : Control
{
    private int _value;
    [System.ComponentModel.Browsable(false)]
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    [System.ComponentModel.DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            int next = Math.Clamp(value, 0, 100);
            if (_value == next) return;
            _value = next;
            Invalidate();
        }
    }

    public ThemedProgressBar()
    {
        Height = 16;
        MinimumSize = new Size(0, 16);
        BackColor = Color.FromArgb(13, 25, 20);
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                 ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var bounds = ClientRectangle;
        if (bounds.Width <= 1 || bounds.Height <= 1) return;
        using var track = new SolidBrush(Color.FromArgb(20, 36, 28));
        e.Graphics.FillRectangle(track, bounds);
        int fillWidth = (int)Math.Round((bounds.Width - 2) * (_value / 100.0));
        if (fillWidth > 0)
        {
            using var fill = new SolidBrush(Color.FromArgb(137, 164, 91));
            e.Graphics.FillRectangle(fill, 1, 1, fillWidth, bounds.Height - 2);
        }
        using var border = new Pen(Color.FromArgb(63, 91, 70));
        e.Graphics.DrawRectangle(border, 0, 0, bounds.Width - 1, bounds.Height - 1);
    }
}

internal sealed class MainForm : Form
{
    private readonly TextBox _gamePath = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly ComboBox _launcherLanguage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly ComboBox _uiLanguage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly Label _status = new() { AutoSize = true, Text = "SavageWind klasörünü seçin veya otomatik arayın." };
    private readonly Button _logToggleButton = new() { Text = "Ayrıntılı günlüğü göster  ▾", AutoSize = true };
    private readonly Panel _detailsPanel = new() { Dock = DockStyle.Top, Height = 260, MinimumSize = new Size(0, 180), Visible = false };
    private bool _detailsExpanded;
    private readonly ThemedProgressBar _progress = new();
    private readonly Button _installButton = new() { Text = "Kurulumu Başlat", Enabled = false, Width = 160, Height = 42 };
    private readonly Button _restoreButton = new() { Text = "Geri Al / Kaldır", Width = 160, Height = 42 };
    private readonly Button _launchButton = new() { Text = "Oyunu Başlat", Enabled = false, Width = 130, Height = 42 };
    private readonly Button _updateButton = new() { Text = "Güncellemeleri kontrol et", Width = 170, Height = 42 };
    private readonly Button _detectButton = new() { Text = "Oyunu Bul", Width = 120, Height = 34 };
    private readonly Button _browseGameButton = new() { Text = "Gözat", Width = 90, Height = 34 };
    private readonly TextBox _log = new() { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill };
    private readonly Label _launcherDescription = new() { AutoSize = true, ForeColor = Color.FromArgb(181, 196, 185) };
    private readonly Label _gameHint = new() { AutoSize = true, ForeColor = Color.FromArgb(170, 188, 174), Anchor = AnchorStyles.Left };
    private readonly Label _launcherLabel = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label _appLabel = new() { AutoSize = true, Anchor = AnchorStyles.Left };
    private readonly Label _versionLabel = new() { ForeColor = Color.FromArgb(167, 184, 170), TextAlign = ContentAlignment.MiddleRight, Dock = DockStyle.Fill };
    private readonly Dictionary<string, Label> _sectionHeaders = new(StringComparer.Ordinal);
    private string? _selectedExe;
    private bool _busy;
    private UiLanguage _language = UiLanguage.Turkish;
    private bool _loadingPreferences;
    private bool _updateCheckInProgress;
    private readonly bool _postUpdate;
    private UpdateRelease? _availableRelease;

    public MainForm(bool postUpdate = false)
    {
        _postUpdate = postUpdate;
        Text = "BotW-SavageWind-HybridTR";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(1420, 980);
        MinimumSize = new Size(980, 700);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(9, 17, 14);
        ForeColor = Color.FromArgb(240, 244, 237);
        Font = new Font("Segoe UI", 12F, FontStyle.Regular, GraphicsUnit.Point);
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        BuildUi();
        _uiLanguage.Items.AddRange(new object[] { "Türkçe", "English" });
        _uiLanguage.SelectedIndex = 0;
        _uiLanguage.SelectedIndexChanged += (_, _) =>
        {
            _language = _uiLanguage.SelectedIndex == 1 ? UiLanguage.English : UiLanguage.Turkish;
            ApplyUiLanguage();
            SavePreferences();
        };
        _launcherLanguage.Items.AddRange(new object[] { "Türkçe", "İngilizce (varsayılan)" });
        _launcherLanguage.SelectedIndex = 0;
        _launcherLanguage.SelectedIndexChanged += (_, _) => SavePreferences();
        _detectButton.Click += async (_, _) => await DetectGameAsync();
        _browseGameButton.Click += (_, _) => BrowseGame();
        _installButton.Click += async (_, _) => await InstallAsync();
        _restoreButton.Click += async (_, _) => await RestoreAsync();
        _launchButton.Click += (_, _) => LaunchGame();
        _updateButton.Click += async (_, _) => await CheckForUpdatesAsync(interactive: true);
        LoadPreferences();
        UpdateModeControls();
        ApplyUiLanguage();
        FormClosing += (_, _) => SavePreferences();
        Shown += async (_, _) =>
        {
            if (_postUpdate) await CompletePostUpdateAsync();
            else _ = CheckForUpdatesAsync(interactive: false);
        };
    }

    private void BuildUi()
    {
        // A deliberately simple, full-width layout. The root table is docked to
        // the form (not constrained by a centred fixed-width page), and scrolls
        // vertically only when the available height is genuinely too small.
        StyleInput(_gamePath);
        StyleInput(_log);
        StyleCombo(_launcherLanguage);
        StyleCombo(_uiLanguage);

        _status.AutoSize = true;
        _status.ForeColor = Color.FromArgb(222, 231, 222);
        _status.Font = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
        _status.Margin = new Padding(0, 3, 12, 3);

        _log.Font = new Font("Cascadia Mono", 10F, FontStyle.Regular, GraphicsUnit.Point);
        _log.WordWrap = false;
        _log.Dock = DockStyle.Fill;
        _detailsPanel.Padding = new Padding(0, 10, 0, 0);
        _detailsPanel.Controls.Add(_log);
        _detailsPanel.Visible = false;

        _gameHint.AutoSize = true;
        _gameHint.ForeColor = Color.FromArgb(151, 172, 157);
        _gameHint.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        _gameHint.Margin = new Padding(2, 7, 2, 0);
        _launcherDescription.AutoSize = true;
        _launcherDescription.ForeColor = Color.FromArgb(151, 172, 157);
        _launcherDescription.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        _launcherDescription.Margin = new Padding(2, 8, 2, 0);
        _launcherLabel.AutoSize = true;
        _appLabel.AutoSize = true;
        _launcherLabel.ForeColor = Color.FromArgb(205, 216, 205);
        _appLabel.ForeColor = Color.FromArgb(205, 216, 205);
        _versionLabel.AutoSize = true;
        _versionLabel.Dock = DockStyle.None;
        _versionLabel.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        _versionLabel.ForeColor = Color.FromArgb(151, 172, 157);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = BackColor,
            ForeColor = ForeColor,
            Padding = new Padding(24, 20, 24, 18),
            Margin = new Padding(0),
            ColumnCount = 1,
            RowCount = 7,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 5; i++) root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F)); // intentional flexible breathing space
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Clear();
        Controls.Add(root);

        // Compact title area.
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.FromArgb(20, 38, 31),
            Padding = new Padding(20, 16, 20, 14),
            Margin = new Padding(0, 0, 0, 14)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var name = new Label
        {
            Text = "BotW-SavageWind-HybridTR",
            Font = new Font("Segoe UI Semibold", 25F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = Color.FromArgb(239, 220, 164),
            AutoSize = true,
            Margin = new Padding(0, 0, 12, 3)
        };
        var versionBadge = new Label
        {
            Text = "BETA",
            AutoSize = true,
            BackColor = Color.FromArgb(42, 72, 55),
            ForeColor = Color.FromArgb(231, 239, 227),
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point),
            Padding = new Padding(9, 5, 9, 5),
            Margin = new Padding(8, 3, 0, 0)
        };
        var sub = new Label
        {
            Text = "The Legend of Zelda: Breath of the Wild  ·  Savage Wind Türkçe yama",
            ForeColor = Color.FromArgb(178, 197, 183),
            Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point),
            AutoSize = true,
            Margin = new Padding(1, 1, 0, 0)
        };
        header.Controls.Add(name, 0, 0);
        header.Controls.Add(versionBadge, 1, 0);
        header.Controls.Add(sub, 0, 1);
        header.SetColumnSpan(sub, 2);
        root.Controls.Add(header, 0, 0);

        // Game location: path stretches, actions retain their natural widths.
        var game = Card("SAVAGE WIND KLASÖRÜ");
        game.Dock = DockStyle.Fill;
        var gameGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0),
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize
        };
        gameGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        gameGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        gameGrid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        gameGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        gameGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _gamePath.MinimumSize = new Size(0, 42);
        _gamePath.Font = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
        _gamePath.Margin = new Padding(0, 3, 9, 3);
        _gamePath.Dock = DockStyle.Fill;
        ConfigureActionButton(_browseGameButton, minimumWidth: 94, primary: false);
        ConfigureActionButton(_detectButton, minimumWidth: 170, primary: true);
        _gameHint.Text = "Otomatik bulucu RecompLauncher kütüphanelerini, yaygın oyun klasörlerini ve Windows kısayollarını tarar.";
        _gameHint.MaximumSize = new Size(1800, 0);
        gameGrid.Controls.Add(_gamePath, 0, 0);
        gameGrid.Controls.Add(_browseGameButton, 1, 0);
        gameGrid.Controls.Add(_detectButton, 2, 0);
        gameGrid.Controls.Add(_gameHint, 0, 1);
        gameGrid.SetColumnSpan(_gameHint, 3);
        game.Body.Controls.Add(gameGrid, 0, 0);
        root.Controls.Add(game, 0, 1);

        // Language preferences are two compact horizontal pairs on one line.
        var settings = Card("TERCİHLER");
        settings.Dock = DockStyle.Fill;
        var settingsRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Padding = new Padding(0),
            Margin = new Padding(0),
            BackColor = Color.Transparent
        };
        var launcherPref = InlinePreference(_launcherLabel, _launcherLanguage, "SavageWind arayüzü");
        var appPref = InlinePreference(_appLabel, _uiLanguage, "Uygulama dili");
        launcherPref.Margin = new Padding(0, 0, 24, 5);
        appPref.Margin = new Padding(0, 0, 0, 5);
        settingsRow.Controls.Add(launcherPref);
        settingsRow.Controls.Add(appPref);
        settings.Body.Controls.Add(settingsRow, 0, 0);
        settings.Body.Controls.Add(_launcherDescription, 0, 1);
        root.Controls.Add(settings, 0, 2);

        // Main actions: medium rectangular controls, with Install unmistakably primary.
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = false,
            Padding = new Padding(0),
            Margin = new Padding(0, 0, 0, 14),
            BackColor = BackColor
        };
        StyleButton(_installButton, true);
        StyleButton(_restoreButton, false);
        StyleButton(_launchButton, false);
        StyleButton(_updateButton, false);
        actions.Controls.Add(_installButton);
        actions.Controls.Add(_restoreButton);
        actions.Controls.Add(_launchButton);
        actions.Controls.Add(_updateButton);
        root.Controls.Add(actions, 0, 3);

        // Short status is always visible. The technical log is collapsed by default.
        var activity = Card("İŞLEM DURUMU");
        activity.Dock = DockStyle.Fill;
        var activityGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        activityGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        activityGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        activityGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var statusLine = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Color.Transparent
        };
        ConfigureTextButton(_logToggleButton);
        _logToggleButton.Click += (_, _) => ToggleDetails(!_detailsExpanded);
        statusLine.Controls.Add(_status);
        statusLine.Controls.Add(_logToggleButton);
        activityGrid.Controls.Add(statusLine, 0, 0);
        activityGrid.Controls.Add(_detailsPanel, 0, 1);
        activity.Body.Controls.Add(activityGrid, 0, 0);
        root.Controls.Add(activity, 0, 4);

        // A small progress indicator appears only while work is in progress.
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 12, 0, 0),
            Padding = new Padding(0)
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _progress.MinimumSize = new Size(0, 8);
        _progress.Height = 8;
        _progress.Margin = new Padding(0, 7, 14, 3);
        _progress.Dock = DockStyle.Fill;
        _progress.Visible = false;
        footer.Controls.Add(_progress, 0, 0);
        _versionLabel.Text = "Beta v" + AppBuildInfo.CurrentVersion + " · Çevrimdışı kurulum";
        _versionLabel.Margin = new Padding(4, 2, 0, 0);
        footer.Controls.Add(_versionLabel, 1, 0);
        root.Controls.Add(footer, 0, 6);
    }

    private static FlowLayoutPanel InlinePreference(Label label, ComboBox combo, string caption)
    {
        label.Text = caption;
        label.AutoSize = true;
        label.ForeColor = Color.FromArgb(201, 214, 202);
        label.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        label.Margin = new Padding(0, 8, 10, 0);
        combo.Width = 250;
        combo.MinimumSize = new Size(210, 38);
        combo.MaximumSize = new Size(310, 42);
        combo.DropDownWidth = 290;
        combo.Height = 38;
        combo.Margin = new Padding(0);
        var pair = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = Color.Transparent
        };
        pair.Controls.Add(label);
        pair.Controls.Add(combo);
        return pair;
    }

    private static void StyleInput(TextBox input)
    {
        input.BorderStyle = BorderStyle.FixedSingle;
        input.BackColor = Color.FromArgb(13, 23, 19);
        input.ForeColor = Color.FromArgb(239, 244, 237);
        input.Font = new Font("Segoe UI", 11F, FontStyle.Regular, GraphicsUnit.Point);
        input.Margin = new Padding(0);
        input.WordWrap = false;
        input.ShortcutsEnabled = true;
        input.UseSystemPasswordChar = false;
        if (input.Multiline)
        {
            input.ScrollBars = ScrollBars.Vertical;
            input.AcceptsReturn = true;
            input.AcceptsTab = false;
        }
    }

    private static void StyleCombo(ComboBox combo)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDownList;
        combo.FlatStyle = FlatStyle.Flat;
        combo.DrawMode = DrawMode.OwnerDrawFixed;
        combo.ItemHeight = 28;
        combo.BackColor = Color.FromArgb(13, 23, 19);
        combo.ForeColor = Color.FromArgb(239, 244, 237);
        combo.Font = new Font("Segoe UI", 10.5F, FontStyle.Regular, GraphicsUnit.Point);
        combo.Margin = new Padding(0);
        combo.IntegralHeight = false;
        combo.DropDownHeight = 230;
        combo.MaxDropDownItems = 8;
        combo.DrawItem += (_, e) =>
        {
            if (e.Bounds.Width <= 0 || e.Bounds.Height <= 0) return;
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            bool hasItem = e.Index >= 0 && e.Index < combo.Items.Count;
            string text = hasItem ? combo.GetItemText(combo.Items[e.Index]) : combo.Text;
            Color background = selected && hasItem ? Color.FromArgb(43, 75, 55) : Color.FromArgb(13, 23, 19);
            using (var brush = new SolidBrush(background)) e.Graphics.FillRectangle(brush, e.Bounds);
            var textBounds = Rectangle.Inflate(e.Bounds, -9, 0);
            TextRenderer.DrawText(e.Graphics, text, combo.Font, textBounds,
                Color.FromArgb(239, 244, 237), TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus) e.DrawFocusRectangle();
        };
    }

    private static void ConfigureActionButton(Button button, int minimumWidth, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Color.FromArgb(184, 154, 88) : Color.FromArgb(67, 94, 77);
        button.FlatAppearance.MouseOverBackColor = primary ? Color.FromArgb(122, 145, 84) : Color.FromArgb(40, 64, 50);
        button.FlatAppearance.MouseDownBackColor = Color.FromArgb(31, 54, 41);
        button.BackColor = primary ? Color.FromArgb(105, 129, 75) : Color.FromArgb(27, 45, 37);
        button.ForeColor = Color.FromArgb(246, 248, 242);
        button.Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold, GraphicsUnit.Point);
        button.Cursor = Cursors.Hand;
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(minimumWidth, 42);
        button.Margin = new Padding(2, 2, 8, 2);
        button.Padding = new Padding(13, 7, 13, 7);
    }

    private void ConfigureTextButton(Button button)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.UseVisualStyleBackColor = false;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = Color.FromArgb(21, 34, 28);
        button.ForeColor = Color.FromArgb(190, 207, 191);
        button.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
        button.Cursor = Cursors.Hand;
        button.AutoSize = true;
        button.Padding = new Padding(9, 5, 9, 5);
        button.Margin = new Padding(8, 0, 0, 0);
    }

    private void ToggleDetails(bool expanded)
    {
        _detailsExpanded = expanded;
        _detailsPanel.Visible = expanded;
        _logToggleButton.Text = expanded
            ? (_language == UiLanguage.Turkish ? "Ayrıntılı günlüğü gizle  ▴" : "Hide detailed log  ▴")
            : (_language == UiLanguage.Turkish ? "Ayrıntılı günlüğü göster  ▾" : "Show detailed log  ▾");
        PerformLayout();
    }

    private void StyleButton(Button button, bool primary)
    {
        ConfigureActionButton(button, primary ? 190 : 158, primary);
        button.MinimumSize = new Size(primary ? 188 : 150, 44);
        button.Margin = new Padding(0, 2, 8, 2);
        button.Padding = new Padding(14, 8, 14, 8);
        button.EnabledChanged += (_, _) =>
        {
            button.BackColor = !button.Enabled
                ? Color.FromArgb(35, 43, 38)
                : (primary ? Color.FromArgb(105, 129, 75) : Color.FromArgb(27, 45, 37));
            button.ForeColor = button.Enabled
                ? Color.FromArgb(246, 248, 242)
                : Color.FromArgb(154, 164, 155);
        };
    }

    private static string PreferencesFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BotW-SavageWind-HybridTR", "preferences.json");

    private void LoadPreferences()
    {
        _loadingPreferences = true;
        try
        {
            if (File.Exists(PreferencesFile))
            {
                var pref = JsonSerializer.Deserialize<AppPreferences>(File.ReadAllText(PreferencesFile, Encoding.UTF8));
                if (pref is not null)
                {
                    _uiLanguage.SelectedIndex = Math.Clamp(pref.UiLanguage, 0, 1);
                    _launcherLanguage.SelectedIndex = Math.Clamp(pref.LauncherLanguage, 0, 1);
                    if (!string.IsNullOrWhiteSpace(pref.LastGameExe) && GameLocator.Validate(pref.LastGameExe, out _))
                    {
                        _selectedExe = Path.GetFullPath(pref.LastGameExe);
                        _gamePath.Text = _selectedExe;
                        _launchButton.Enabled = true;
                    }
                }
            }
        }
        catch (Exception ex) { _log.AppendText("Tercihler okunamadı; varsayılanlar kullanılacak. " + ex.Message + Environment.NewLine); }
        finally
        {
            _loadingPreferences = false;
            _language = _uiLanguage.SelectedIndex == 1 ? UiLanguage.English : UiLanguage.Turkish;
        }
    }

    private void SavePreferences()
    {
        if (_loadingPreferences || IsDisposed) return;
        try
        {
            string dir = Path.GetDirectoryName(PreferencesFile)!;
            Directory.CreateDirectory(dir);
            var pref = new AppPreferences(_selectedExe, _uiLanguage.SelectedIndex, _launcherLanguage.SelectedIndex);
            string temp = PreferencesFile + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(pref, new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            File.Move(temp, PreferencesFile, true);
        }
        catch (Exception ex) { Log("Tercihler kaydedilemedi: " + ex.Message); }
    }

    private SectionCard Card(string title)
    {
        var card = new SectionCard(title);
        _sectionHeaders[title] = card.Heading;
        return card;
    }

    private sealed class SectionCard : TableLayoutPanel
    {
        public Label Heading { get; }
        public TableLayoutPanel Body { get; }

        public SectionCard(string title)
        {
            Dock = DockStyle.Top;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            ColumnCount = 1;
            RowCount = 2;
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            BackColor = Color.FromArgb(21, 34, 29);
            Padding = new Padding(16, 13, 16, 14);
            Margin = new Padding(0, 0, 0, 12);
            ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            RowStyles.Add(new RowStyle(SizeType.AutoSize));
            BorderStyle = BorderStyle.FixedSingle;

            Heading = new Label
            {
                Text = title,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(235, 205, 129),
                Margin = new Padding(0, 0, 0, 14)
            };
            Body = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                // The Preferences card contains both the language row and its
                // explanatory text. Two explicit rows prevent a startup-time
                // TableLayoutPanel exception when the second control is added.
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0),
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
                BackColor = Color.Transparent
            };
            Body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(Heading, 0, 0);
            Controls.Add(Body, 0, 1);
        }
    }


    private void ApplyUiLanguage()
    {
        bool tr = _language == UiLanguage.Turkish;
        _detectButton.Text = tr ? "Oyunu Otomatik Bul" : "Find Game Automatically";
        _browseGameButton.Text = tr ? "Gözat" : "Browse";
        _installButton.Text = tr ? "Türkçe Yamayı Kur" : "Install Turkish Patch";
        _restoreButton.Text = tr ? "Geri Al / Kaldır" : "Restore / Uninstall";
        _launchButton.Text = tr ? "Oyunu Başlat" : "Launch Game";
        _updateButton.Text = _availableRelease is null
            ? (tr ? "Güncellemeleri Kontrol Et" : "Check for Updates")
            : (tr ? "Güncelle" : "Update");
        _launcherDescription.Text = tr
            ? "SavageWind arayüz dili, bu kurulum aracının dilinden bağımsızdır."
            : "SavageWind's interface language is independent from this installer language.";
        _gameHint.Text = tr
            ? "Otomatik bulucu Recomp Library, Games, Downloads, Documents, Steam kütüphaneleri ve Windows kısayollarını tarar."
            : "Auto-detect searches Recomp Library, Games, Downloads, Documents, Steam libraries and Windows shortcuts.";
        _launcherLabel.Text = tr ? "SavageWind arayüzü" : "SavageWind interface";
        _appLabel.Text = tr ? "Uygulama dili" : "App language";
        _logToggleButton.Text = _detailsExpanded
            ? (tr ? "Ayrıntılı günlüğü gizle  ▴" : "Hide detailed log  ▴")
            : (tr ? "Ayrıntılı günlüğü göster  ▾" : "Show detailed log  ▾");
        int launcherChoice = Math.Clamp(_launcherLanguage.SelectedIndex, 0, 1);
        _launcherLanguage.Items.Clear();
        _launcherLanguage.Items.AddRange(tr ? new object[] { "Türkçe", "İngilizce (varsayılan)" } : new object[] { "Turkish", "English (default)" });
        _launcherLanguage.SelectedIndex = launcherChoice;
        _versionLabel.Text = tr ? "Beta v" + AppBuildInfo.CurrentVersion + " · Çevrimdışı kurulum" : "Beta v" + AppBuildInfo.CurrentVersion + " · Offline installation";
        var headers = tr
            ? new Dictionary<string, string> { ["SAVAGE WIND KLASÖRÜ"] = "SAVAGE WIND KLASÖRÜ", ["TERCİHLER"] = "TERCİHLER", ["İŞLEM DURUMU"] = "İŞLEM DURUMU" }
            : new Dictionary<string, string> { ["SAVAGE WIND KLASÖRÜ"] = "SAVAGE WIND FOLDER", ["TERCİHLER"] = "PREFERENCES", ["İŞLEM DURUMU"] = "ACTIVITY" };
        foreach (var pair in headers) if (_sectionHeaders.TryGetValue(pair.Key, out var label)) label.Text = pair.Value;
        if (!_busy) _status.Text = tr ? "SavageWind klasörünü seçin veya otomatik arayın." : "Select or automatically find your SavageWind folder.";
    }

    private void UpdateModeControls()
    {
        // This build intentionally supports Savage Wind standalone only.
        _launcherLanguage.Enabled = true;
        RefreshInstallAvailability();
    }

    private void RefreshInstallAvailability()
    {
        _installButton.Enabled = !_busy && _selectedExe is not null;
        _restoreButton.Enabled = !_busy && _selectedExe is not null
            && InstallerEngine.HasExistingStandaloneInstall(_selectedExe);
    }

    private async Task DetectGameAsync()
    {
        SetBusy(true, "RecompLauncher kütüphaneleri ve Windows oyun konumları taranıyor...");
        try
        {
            var found = await Task.Run(() => GameLocator.FindCandidates());
            if (found.Count == 0)
            {
                Log("Doğrulanmış kurulum bulunamadı. Recomp Library, Games, kullanıcı klasörleri, Steam kütüphaneleri, Windows kısayolları ve kayıtlı uygulama yolları tarandı.");
                SetStatus("SavageWind bulunamadı. Gözat ile savagewind.exe dosyasını seçebilirsiniz.");
            }
            else if (found.Count == 1)
            {
                SetGame(found[0]);
                Log("Oyun bulundu: " + found[0]);
            }
            else
            {
                using var dialog = new Form { Text = "SavageWind kurulumu seçin", Width = 900, Height = 520, MinimumSize = new Size(760, 420), StartPosition = FormStartPosition.CenterParent, BackColor = BackColor, ForeColor = ForeColor, Font = new Font("Segoe UI", 11F) };
                var list = new ListBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(12, 24, 19), ForeColor = Color.FromArgb(240, 245, 238), Font = new Font("Segoe UI", 11F), IntegralHeight = false, ItemHeight = 32 };
                foreach (var item in found) list.Items.Add(item);
                list.SelectedIndex = 0;
                var ok = new Button { Text = "Bu kurulumu seç", DialogResult = DialogResult.OK, Dock = DockStyle.Right, Width = 180, Height = 44, FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false, BackColor = Color.FromArgb(102, 128, 73), ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 10.5F, FontStyle.Bold), Margin = new Padding(8) };
                var bottom = new Panel { Dock = DockStyle.Bottom, Height = 62, Padding = new Padding(8) }; bottom.Controls.Add(ok);
                dialog.Controls.Add(list); dialog.Controls.Add(bottom); dialog.AcceptButton = ok;
                if (dialog.ShowDialog(this) == DialogResult.OK && list.SelectedItem is string path) SetGame(path);
            }
        }
        catch (Exception ex) { Log("Arama hatası: " + ex.Message); SetStatus("Oyun araması tamamlanamadı."); }
        finally { SetBusy(false); }
    }

    private void BrowseGame()
    {
        using var dialog = new OpenFileDialog { Title = "SavageWind.exe dosyasını seçin", Filter = "SavageWind (savagewind.exe)|savagewind.exe|Tüm dosyalar (*.*)|*.*", CheckFileExists = true, Multiselect = false };
        if (dialog.ShowDialog(this) == DialogResult.OK) SetGame(dialog.FileName);
    }

    private void SetGame(string exePath)
    {
        if (!GameLocator.Validate(exePath, out var reason))
        {
            MessageBox.Show(this, reason, "Geçersiz SavageWind klasörü", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        _selectedExe = Path.GetFullPath(exePath);
        _gamePath.Text = _selectedExe;
        _launchButton.Enabled = true;
        SetStatus("SavageWind kurulumu doğrulandı.");
        RefreshInstallAvailability();
        SavePreferences();
    }

    private async Task InstallAsync()
    {
        if (_busy) return;
        bool tr = _language == UiLanguage.Turkish;
        string? target = _selectedExe;
        if (string.IsNullOrWhiteSpace(target))
        {
            MessageBox.Show(this, tr ? "Önce SavageWind oyun klasörünü seçin." : "Select a SavageWind game folder first.");
            return;
        }
        if (!GameLocator.Validate(target, out var reason))
        {
            MessageBox.Show(this, reason, tr ? "Kurulum doğrulanamadı" : "Installation could not be verified", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string gameRoot = Path.GetDirectoryName(Path.GetFullPath(target))!;
        string summary = tr
            ? "Orijinal Türkçe mod ve Hibrit mod yalnızca seçili Savage Wind klasörüne kurulacak. Mevcut modlar ve mods.txt güvenli biçimde yedeklenecek.\n\nHedef: " + gameRoot
            : "The Original Turkish and Hybrid mods will be installed only to the selected Savage Wind folder. Existing mods and mods.txt will be backed up.\n\nTarget: " + gameRoot;
        if (MessageBox.Show(this, summary + (tr ? "\n\nDevam edilsin mi?" : "\n\nContinue?"),
            tr ? "Kurulum özeti" : "Installation summary", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
            return;

        SetBusy(true, tr ? "Kaynaklar doğrulanıyor ve hibrit paketler hazırlanıyor..." : "Verifying sources and preparing hybrid packs...");
        _progress.Value = 5;
        try
        {
            var result = await Task.Run(() => InstallerEngine.Install(target, _launcherLanguage.SelectedIndex == 0,
                p => BeginInvoke(new Action(() => _progress.Value = Math.Clamp(p, 0, 100))),
                m => BeginInvoke(new Action(() => Log(m)))));
            _progress.Value = 100;
            Log(result.Message);
            if (result.Success)
            {
                try { CreateStartMenuShortcut(); Log(tr ? "Başlat Menüsü kısayolu oluşturuldu." : "Start Menu shortcut created."); }
                catch (Exception shortcutError) { Log((tr ? "Başlat Menüsü kısayolu oluşturulamadı: " : "Could not create Start Menu shortcut: ") + shortcutError.Message); }
            }
            SetStatus(result.Success ? (tr ? "İşlem tamamlandı." : "Operation completed.") : (tr ? "İşlem tamamlanamadı." : "Operation failed."));
            MessageBox.Show(this, result.Message, result.Success ? (tr ? "Tamamlandı" : "Completed") : (tr ? "Hata" : "Error"),
                MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Log(ex.ToString());
            SetStatus(tr ? "Kurulum başarısız." : "Installation failed.");
            MessageBox.Show(this, ex.Message, tr ? "Kurulum hatası" : "Installation error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task RestoreAsync()
    {
        if (_busy) return;
        bool tr = _language == UiLanguage.Turkish;
        string? target = _selectedExe;
        if (string.IsNullOrWhiteSpace(target))
        {
            MessageBox.Show(this,
                tr ? "Önce geri alınacak SavageWind kurulumunu seçin." : "Select the SavageWind installation to restore first.",
                tr ? "Geri alma" : "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (!GameLocator.Validate(target, out string reason))
        {
            MessageBox.Show(this, reason,
                tr ? "SavageWind kurulumu doğrulanamadı" : "SavageWind installation could not be verified",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!InstallerEngine.HasExistingStandaloneInstall(target))
        {
            MessageBox.Show(this,
                tr ? "Seçili SavageWind kurulumu için geri alınabilecek bir yama kaydı bulunamadı." : "No patch installation record was found for the selected SavageWind folder.",
                tr ? "Geri alma" : "Restore", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        string gameRoot = Path.GetDirectoryName(Path.GetFullPath(target))!;
        string summary = tr
            ? "Yalnızca seçili SavageWind kurulumu geri alınacak. Önceki mod klasörleri ve mods.txt geri yüklenecek; mevcut kurulum kopyası yedekte tutulacak.\n\nHedef: " + gameRoot
            : "Only the selected SavageWind installation will be restored. Previous mod folders and mods.txt will be restored; the current installation will be kept in the backup.\n\nTarget: " + gameRoot;
        if (MessageBox.Show(this, summary + (tr ? "\n\nDevam edilsin mi?" : "\n\nContinue?"),
            tr ? "Geri alma özeti" : "Restore summary", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        SetBusy(true, tr ? "Önceki kurulum geri yükleniyor..." : "Restoring the previous installation...");
        try
        {
            var result = await Task.Run(() => InstallerEngine.RestoreLast(target));
            Log(result.Message);
            SetStatus(result.Success ? (tr ? "Geri alma tamamlandı." : "Restore completed.") : (tr ? "Geri alma tamamlanamadı." : "Restore failed."));
            MessageBox.Show(this, result.Message, result.Success ? (tr ? "Geri alma" : "Restore") : (tr ? "Hata" : "Error"),
                MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Log(ex.ToString());
            MessageBox.Show(this, ex.Message, tr ? "Geri alma hatası" : "Restore error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task CheckForUpdatesAsync(bool interactive)
    {
        if (_busy || _updateCheckInProgress) return;
        _updateCheckInProgress = true;
        _updateButton.Enabled = false;
        _updateButton.Text = _language == UiLanguage.Turkish ? "Kontrol ediliyor..." : "Checking...";
        try
        {
            var result = await UpdateService.CheckForBetaAsync();
            _availableRelease = result.Release;
            if (_availableRelease is null)
            {
                _updateButton.Text = _language == UiLanguage.Turkish ? "Güncellemeleri kontrol et" : "Check for updates";
                if (interactive)
                    MessageBox.Show(this, result.Message, _language == UiLanguage.Turkish ? "Güncelleme" : "Updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else
                    Log(result.Message);
                return;
            }

            _updateButton.Text = _language == UiLanguage.Turkish ? "Güncelle" : "Update";
            SetStatus((_language == UiLanguage.Turkish ? "Yeni Beta bulundu: " : "New Beta available: ") + _availableRelease.Tag);
            Log("Yeni Beta bulundu: " + _availableRelease.Tag);
            if (!interactive) return;

            string notes = UpdateService.FormatReleaseNotes(_availableRelease.Body);
            string prompt = (_language == UiLanguage.Turkish
                ? $"Yeni sürüm bulundu: {_availableRelease.Tag}\n\nBu işlem uygulamayı günceller. Daha önce kurulmuş oyun yaması varsa yeni sürüm de yedeklenerek uygulanır.\n\n"
                : $"New version found: {_availableRelease.Tag}\n\nThis updates the app. If a game patch is already installed, it will also be backed up and updated.\n\n") + notes + "\n\n" + (_language == UiLanguage.Turkish ? "Güncelleme indirilsin mi?" : "Download and install the update?");
            if (MessageBox.Show(this, prompt, _language == UiLanguage.Turkish ? "Güncelleme hazır" : "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes)
                return;

            string runningExe = Application.ExecutablePath;
            UpdateService.EnsureTargetDirectoryWritable(runningExe);
            SetBusy(true, _language == UiLanguage.Turkish ? "Güncelleme indiriliyor ve doğrulanıyor..." : "Downloading and verifying update...");
            var staged = await UpdateService.DownloadAndStageAsync(_availableRelease, runningExe, message =>
            {
                if (!IsDisposed) BeginInvoke(new Action(() => SetStatus(message)));
            });
            UpdateService.LaunchApplyHelper(runningExe, staged.Path, staged.Sha256);
            Log("Güncelleme doğrulandı. Uygulama güvenli biçimde yeniden başlatılacak.");
            Close();
        }
        catch (Exception ex)
        {
            Log("Güncelleme hatası: " + ex.Message);
            SetStatus(_language == UiLanguage.Turkish ? "Güncelleme tamamlanamadı." : "Update could not be completed.");
            if (interactive)
                MessageBox.Show(this, ex.Message, _language == UiLanguage.Turkish ? "Güncelleme hatası" : "Update error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _updateCheckInProgress = false;
            if (!IsDisposed && !_busy)
            {
                _updateButton.Enabled = true;
                _updateButton.Text = _availableRelease is null
                    ? (_language == UiLanguage.Turkish ? "Güncellemeleri kontrol et" : "Check for updates")
                    : (_language == UiLanguage.Turkish ? "Güncelle" : "Update");
            }
        }
    }

    private async Task CompletePostUpdateAsync()
    {
        Log("Uygulama güncellendi: v" + AppBuildInfo.CurrentVersion);
        if (_selectedExe is null || !GameLocator.Validate(_selectedExe, out _))
        {
            SetStatus(_language == UiLanguage.Turkish ? "Uygulama güncellendi. Oyun klasörünü seçebilirsiniz." : "App updated. You can now select your game folder.");
            return;
        }

        bool shouldRebuild = InstallerEngine.HasExistingStandaloneInstall(_selectedExe);
        if (!shouldRebuild)
        {
            SetStatus(_language == UiLanguage.Turkish ? "Uygulama güncellendi." : "App updated.");
            Log("Mevcut bir yama kurulumu bulunmadı; oyun dosyalarına dokunulmadı.");
            return;
        }

        SetBusy(true, _language == UiLanguage.Turkish ? "Kurulu Türkçe yama güncelleniyor..." : "Updating installed translation...");
        try
        {
            var result = await Task.Run(() => InstallerEngine.Install(
                _selectedExe, _launcherLanguage.SelectedIndex == 0,
                p => { if (!IsDisposed) BeginInvoke(new Action(() => _progress.Value = Math.Clamp(p, 0, 100))); },
                m => { if (!IsDisposed) BeginInvoke(new Action(() => Log(m))); }));
            Log(result.Message);
            SetStatus(result.Success
                ? (_language == UiLanguage.Turkish ? "Uygulama ve Türkçe yama güncellendi." : "App and translation updated.")
                : (_language == UiLanguage.Turkish ? "Uygulama güncellendi; yama güncellenemedi." : "App updated; translation update failed."));
            MessageBox.Show(this, result.Message, result.Success ? "Güncelleme tamamlandı" : "Yama güncellenemedi", MessageBoxButtons.OK,
                result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            Log("Yama güncellemesi hatası: " + ex.Message);
            MessageBox.Show(this, ex.Message, "Yama güncellemesi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { SetBusy(false); }
    }

    private void LaunchGame()
    {
        if (_selectedExe is null)
        {
            MessageBox.Show(this, "Önce geçerli bir SavageWind kurulumu seçin.", "Oyun başlatılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        if (!GameLocator.Validate(_selectedExe, out var reason))
        {
            MessageBox.Show(this, reason, "Oyun başlatılamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        try
        {
            Process.Start(new ProcessStartInfo { FileName = _selectedExe, WorkingDirectory = Path.GetDirectoryName(_selectedExe)!, UseShellExecute = true });
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Oyun başlatılamadı", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }

    private static void CreateStartMenuShortcut()
    {
        string programs = Environment.GetFolderPath(Environment.SpecialFolder.Programs);
        string folder = Path.Combine(programs, "BotW-SavageWind-HybridTR");
        Directory.CreateDirectory(folder);
        string shortcutPath = Path.Combine(folder, "BotW-SavageWind-HybridTR.lnk");
        Type shellType = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host kısayol bileşeni bulunamadı.");
        object shell = Activator.CreateInstance(shellType) ?? throw new InvalidOperationException("Kısayol oluşturucu başlatılamadı.");
        object? shortcut = null;
        try
        {
            dynamic dispatch = shell;
            shortcut = dispatch.CreateShortcut(shortcutPath);
            dynamic link = shortcut;
            link.TargetPath = Application.ExecutablePath;
            link.WorkingDirectory = Path.GetDirectoryName(Application.ExecutablePath)!;
            link.Description = "BotW-SavageWind-HybridTR kurulum ve yönetim uygulaması";
            link.IconLocation = Application.ExecutablePath + ",0";
            link.Save();
        }
        finally
        {
            if (shortcut is not null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut);
            if (Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell);
        }
    }

    private void SetBusy(bool busy, string? status = null)
    {
        _busy = busy;
        _detectButton.Enabled = !busy; _browseGameButton.Enabled = !busy;
        _restoreButton.Enabled = !busy;
        _launchButton.Enabled = !busy && _selectedExe is not null;
        _updateButton.Enabled = !busy && !_updateCheckInProgress;
        if (status is not null) SetStatus(status);
        _progress.Visible = busy;
        RefreshInstallAvailability();
        if (!busy) _progress.Value = 0;
    }
    private void SetStatus(string text) => _status.Text = text;
    private void Log(string text)
    {
        if (InvokeRequired) { BeginInvoke(new Action(() => Log(text))); return; }
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
        if (text.Contains("hata", StringComparison.OrdinalIgnoreCase) || text.Contains("error", StringComparison.OrdinalIgnoreCase))
            ToggleDetails(true);
    }
}

internal sealed record OperationResult(bool Success, string Message, object? Data = null);
internal sealed record AppPreferences(string? LastGameExe, int UiLanguage, int LauncherLanguage);

internal static class GameLocator
{
    public static bool Validate(string exePath, out string reason)
    {
        reason = string.Empty;
        try
        {
            if (!File.Exists(exePath) || !string.Equals(Path.GetFileName(exePath), "savagewind.exe", StringComparison.OrdinalIgnoreCase))
            { reason = "Seçilen dosya savagewind.exe değil veya bulunamadı."; return false; }
            if ((File.GetAttributes(exePath) & FileAttributes.ReparsePoint) != 0)
            { reason = "savagewind.exe bir bağlantı noktası; güvenlik için kullanılmadı."; return false; }

            string root = Path.GetDirectoryName(Path.GetFullPath(exePath))!;
            string dataRoot = Path.Combine(root, "extracted");
            string main = Path.Combine(dataRoot, "exefs", "main");
            if (!File.Exists(main) || new FileInfo(main).Length < 1024)
            { reason = "extracted\\exefs\\main bulunamadı. Savage Wind için çıkarılmış BOTW 1.9.0 oyun dosyaları gerekli."; return false; }

            string eu = Path.Combine(dataRoot, "romfs", "Pack", "Bootup_EUen.pack");
            if (!File.Exists(eu) || new FileInfo(eu).Length < 100_000)
            { reason = "extracted\\romfs\\Pack\\Bootup_EUen.pack bulunamadı veya eksik. Savage Wind içindeki oyun dosyalarını yeniden hazırlayın."; return false; }

            string rstb = Path.Combine(dataRoot, "romfs", "System", "Resource", "ResourceSizeTable.product.srsizetable");
            if (!File.Exists(rstb) || new FileInfo(rstb).Length < 100)
            { reason = "ResourceSizeTable.product.srsizetable bulunamadı. Oyun verisi tamamlanmamış olabilir."; return false; }
            return true;
        }
        catch (Exception ex) { reason = "Klasör doğrulanamadı: " + ex.Message; return false; }
    }

    public static List<string> FindCandidates(string? preferredExe = null, Action<string>? progressLog = null, Action<int>? progress = null)
    {
        var results = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var visitedDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var recompLibraries = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        int scannedDirectoryCount = 0;
        const int globalDirectoryLimit = 5200;

        List<string> OrderedResults() => results
            .OrderByDescending(x => x.Value)
            .ThenBy(x => x.Key, StringComparer.OrdinalIgnoreCase)
            .Select(x => x.Key)
            .ToList();

        void Stage(string message, int value)
        {
            progressLog?.Invoke(message);
            progress?.Invoke(value);
        }

        // Reuse the user's last verified location before touching any disk.
        if (!string.IsNullOrWhiteSpace(preferredExe) && Validate(preferredExe, out _))
        {
            string remembered = Path.GetFullPath(preferredExe);
            Stage("Önceden seçilen SavageWind kurulumu doğrulandı.", 100);
            return new List<string> { remembered };
        }

        void AddExe(string? exePath, int sourceScore = 0)
        {
            if (string.IsNullOrWhiteSpace(exePath)) return;
            try
            {
                exePath = Environment.ExpandEnvironmentVariables(exePath.Trim().Trim('"'));
                if (!Path.IsPathRooted(exePath) || !Validate(exePath, out _)) return;
                string full = Path.GetFullPath(exePath);
                int score = sourceScore + ScorePath(full);
                if (!results.TryGetValue(full, out int old) || score > old) results[full] = score;
            }
            catch { }
        }

        void AddFolder(string? folder, int score = 0)
        {
            if (string.IsNullOrWhiteSpace(folder)) return;
            try
            {
                string full = Environment.ExpandEnvironmentVariables(folder.Trim().Trim('"'));
                if (!Path.IsPathRooted(full)) return;
                recompLibraries.Add(full);
                AddExe(Path.Combine(full, "savagewind.exe"), score);
            }
            catch { }
        }

        bool ShouldSkip(string name)
        {
            string n = name.Trim().ToLowerInvariant();
            return n is "$recycle.bin" or "system volume information" or "windows" or "winsxs" or "windowsapps"
                or "programdata" or "node_modules" or ".git" or ".svn" or "packages" or "cache" or "caches"
                or "temp" or "tmp" or "installer" or "recycle.bin" or "appdata";
        }

        void SearchTree(string? root, int maxDepth, int maxDirectories, int score)
        {
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root) || scannedDirectoryCount >= globalDirectoryLimit || results.Count > 0) return;
            progressLog?.Invoke("Klasör taranıyor: " + root);
            var queue = new Queue<(string Path, int Depth)>();
            queue.Enqueue((root, 0));
            int localCount = 0;
            while (queue.Count > 0 && localCount < maxDirectories && scannedDirectoryCount < globalDirectoryLimit && results.Count == 0)
            {
                var item = queue.Dequeue();
                string path;
                try { path = Path.GetFullPath(item.Path); } catch { continue; }
                if (!visitedDirectories.Add(path)) continue;
                try { if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) continue; } catch { continue; }
                localCount++;
                scannedDirectoryCount++;
                AddExe(Path.Combine(path, "savagewind.exe"), score - item.Depth * 2);
                if (scannedDirectoryCount % 24 == 0)
                    progress?.Invoke(Math.Clamp(24 + scannedDirectoryCount * 56 / globalDirectoryLimit, 24, 80));
                if (results.Count > 0 || item.Depth >= maxDepth) continue;
                try
                {
                    foreach (string child in Directory.EnumerateDirectories(path, "*", SearchOption.TopDirectoryOnly))
                    {
                        string name = Path.GetFileName(child);
                        if (ShouldSkip(name)) continue;
                        try { if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) continue; } catch { continue; }
                        queue.Enqueue((child, item.Depth + 1));
                    }
                }
                catch (UnauthorizedAccessException) { }
                catch (IOException) { }
                catch (System.Security.SecurityException) { }
            }
        }

        Stage("Kayıtlı Windows oyun konumları kontrol ediliyor.", 6);
        // 1. Windows App Paths registration, if the portable build has been registered.
        foreach (RegistryHive hive in new[] { RegistryHive.CurrentUser, RegistryHive.LocalMachine })
        foreach (RegistryView view in new[] { RegistryView.Registry64, RegistryView.Registry32 })
        {
            try
            {
                using var baseKey = RegistryKey.OpenBaseKey(hive, view);
                using var appKey = baseKey.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\savagewind.exe");
                AddExe(appKey?.GetValue(null)?.ToString(), 240);
            }
            catch { }
        }

        if (results.Count > 0)
        {
            Stage("Kayıtlı SavageWind yolu bulundu.", 100);
            return OrderedResults();
        }

        Stage("RecompLauncher kitaplığı kontrol ediliyor.", 13);
        // 2. The user's RecompLauncher library.json is the authoritative location list.
        // RecompLauncher stores library_dir, library_dirs and installed-game paths here.
        string recompData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "com.recomplauncher.app");
        string libraryJson = Path.Combine(recompData, "library.json");
        if (File.Exists(libraryJson))
        {
            try
            {
                var info = new FileInfo(libraryJson);
                if (info.Length <= 8 * 1024 * 1024)
                {
                    using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(libraryJson, Encoding.UTF8));
                    JsonElement root = doc.RootElement;
                    if (root.TryGetProperty("settings", out JsonElement settings) && settings.ValueKind == JsonValueKind.Object)
                    {
                        if (settings.TryGetProperty("library_dir", out JsonElement defaultLibrary) && defaultLibrary.ValueKind == JsonValueKind.String)
                            AddFolder(defaultLibrary.GetString(), 230);
                        if (settings.TryGetProperty("library_dirs", out JsonElement extraLibraries) && extraLibraries.ValueKind == JsonValueKind.Array)
                            foreach (JsonElement folder in extraLibraries.EnumerateArray())
                                if (folder.ValueKind == JsonValueKind.String) AddFolder(folder.GetString(), 220);
                    }
                    if (root.TryGetProperty("installed", out JsonElement installed) && installed.ValueKind == JsonValueKind.Object)
                    {
                        foreach (JsonProperty entry in installed.EnumerateObject())
                        {
                            JsonElement game = entry.Value;
                            string name = JsonString(game, "name");
                            string gameName = JsonString(game, "game");
                            string repo = JsonString(game, "repo");
                            string gameId = entry.Name;
                            string marker = (name + " " + gameName + " " + repo + " " + gameId).ToLowerInvariant();
                            if (!marker.Contains("savagewind") && !marker.Contains("savage wind")) continue;
                            string installPath = JsonString(game, "path");
                            string executable = JsonString(game, "exe");
                            if (!string.IsNullOrWhiteSpace(installPath))
                            {
                                AddFolder(installPath, 300);
                                if (!string.IsNullOrWhiteSpace(executable))
                                {
                                    string target = Path.IsPathRooted(executable) ? executable : Path.Combine(installPath, executable);
                                    AddExe(target, 320);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or System.Security.SecurityException) { }
        }

        if (results.Count > 0)
        {
            Stage("RecompLauncher içinde SavageWind bulundu.", 100);
            return OrderedResults();
        }

        // 3. Windows shortcuts made by Savage Wind or RecompLauncher.
        Stage("Masaüstü ve Başlat menüsü kısayolları kontrol ediliyor.", 20);
        foreach (string shortcutRoot in new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
        }.Where(x => !string.IsNullOrWhiteSpace(x)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ScanShortcuts(shortcutRoot, AddExe);
            if (results.Count > 0) break;
        }

        if (results.Count > 0)
        {
            Stage("Kısayoldaki SavageWind kurulumu doğrulandı.", 100);
            return OrderedResults();
        }

        // 4. Default RecompLauncher library and common portable extraction folders.
        string profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string downloads = Path.Combine(profile, "Downloads");
        string documents = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string oneDrive = Environment.GetEnvironmentVariable("OneDrive") ?? string.Empty;
        string[] searchRoots =
        {
            @"C:\Recomp Library", @"D:\Recomp Library", @"E:\Recomp Library",
            Path.Combine(profile, "Recomp Library"), Path.Combine(profile, "RecompLibrary"),
            Path.Combine(profile, "Games", "Recomp Library"), Path.Combine(profile, "Games"), Path.Combine(profile, "Game"),
            Path.Combine(profile, "Emulation"), Path.Combine(profile, "Emulators"),
            Path.Combine(profile, "Portable"), Path.Combine(profile, "Tools"), Path.Combine(profile, "Game Installs"),
            Path.Combine(profile, "Downloads"), Path.Combine(profile, "Documents"), Path.Combine(profile, "Desktop"),
            Path.Combine(local, "Programs"), Path.Combine(roaming, "Programs"),
            Path.Combine(documents, "My Games"), Path.Combine(documents, "Games"), desktop, downloads,
            string.IsNullOrWhiteSpace(oneDrive) ? string.Empty : Path.Combine(oneDrive, "Games"),
            string.IsNullOrWhiteSpace(oneDrive) ? string.Empty : Path.Combine(oneDrive, "Recomp Library"),
            string.IsNullOrWhiteSpace(oneDrive) ? string.Empty : Path.Combine(oneDrive, "Downloads"),
            @"C:\Games", @"C:\Game", @"C:\Emulation", @"C:\Emulators", @"C:\Portable", @"C:\Tools", @"C:\XboxGames", @"C:\SavageWind", @"C:\SavageWindRecomp",
            @"D:\Games", @"D:\Game", @"D:\Emulation", @"D:\Emulators", @"D:\Portable", @"D:\Tools", @"D:\SavageWind", @"D:\SavageWindRecomp",
            @"E:\Games", @"E:\Game", @"E:\Emulation", @"E:\Emulators", @"E:\Portable", @"E:\Tools", @"E:\SavageWind", @"E:\SavageWindRecomp"
        };
        Stage("Bilinen Recomp oyun klasörleri taranıyor.", 27);
        foreach (string library in recompLibraries.ToArray())
        {
            SearchTree(library, 6, 1000, 190);
            if (results.Count > 0) break;
        }
        if (results.Count > 0)
        {
            Stage("SavageWind, Recomp kitaplığında bulundu.", 100);
            return OrderedResults();
        }

        Stage("Yaygın oyun klasörleri kontrol ediliyor.", 38);
        foreach (string searchRoot in searchRoots.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            int depth = searchRoot.Contains("Recomp", StringComparison.OrdinalIgnoreCase) ? 5 : 3;
            SearchTree(searchRoot, depth, depth >= 5 ? 700 : 420, 100);
            if (results.Count > 0) break;
        }
        if (results.Count > 0)
        {
            Stage("SavageWind, bilinen oyun klasörlerinde bulundu.", 100);
            return OrderedResults();
        }

        // 5. Other fixed disks: scan only named game/library folders, never an entire drive.
        Stage("Diğer yerel disklerde bilinen klasörler kontrol ediliyor.", 64);
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                // Avoid removable drives: they can be slow, sleeping or disconnected.
                if (!drive.IsReady || drive.DriveType != DriveType.Fixed) continue;
                string root = drive.RootDirectory.FullName;
                foreach (string folderName in new[] { "Recomp Library", "RecompLibrary", "Recomp", "Games", "Game", "Emulation", "Emulators", "Portable", "Game Installs", "Downloads", "Tools", "XboxGames", "SavageWind", "SavageWindRecomp", "Savage Wind" })
                {
                    string searchRoot = Path.Combine(root, folderName);
                    if (!Directory.Exists(searchRoot)) continue;
                    SearchTree(searchRoot, folderName.Contains("Recomp", StringComparison.OrdinalIgnoreCase) ? 6 : 3, 420, 85);
                    if (results.Count > 0) break;
                }
                if (results.Count > 0) break;
            }
            catch { }
        }
        if (results.Count > 0)
        {
            Stage("SavageWind diğer yerel disklerde bulundu.", 100);
            return OrderedResults();
        }

        // 6. Steam libraries listed in libraryfolders.vdf.
        Stage("Steam oyun kitaplıkları kontrol ediliyor.", 82);
        var steamRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        foreach (string steam in new[] { Path.Combine(pf86, "Steam"), Path.Combine(pf, "Steam"), Path.Combine(profile, ".steam", "steam") })
            if (Directory.Exists(steam)) steamRoots.Add(steam);
        try
        {
            using var steamKey = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            foreach (string valueName in new[] { "SteamPath", "InstallPath" })
            {
                string? configured = steamKey?.GetValue(valueName)?.ToString();
                if (!string.IsNullOrWhiteSpace(configured))
                {
                    configured = configured.Replace('/', Path.DirectorySeparatorChar);
                    if (Directory.Exists(configured)) steamRoots.Add(configured);
                }
            }
        }
        catch { }
        foreach (DriveInfo drive in DriveInfo.GetDrives())
        {
            try
            {
                if (drive.IsReady && drive.DriveType == DriveType.Fixed)
                {
                    string steam = Path.Combine(drive.RootDirectory.FullName, "SteamLibrary");
                    if (Directory.Exists(steam)) steamRoots.Add(steam);
                }
            }
            catch { }
        }
        foreach (string steamRoot in steamRoots.ToArray())
        {
            SearchTree(Path.Combine(steamRoot, "steamapps", "common"), 3, 500, 70);
            if (results.Count > 0) break;
            string vdf = Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf");
            try
            {
                if (!File.Exists(vdf) || new FileInfo(vdf).Length > 2 * 1024 * 1024) continue;
                string text = File.ReadAllText(vdf);
                foreach (Match match in Regex.Matches(text, "\\\"path\\\"\\s*\\\"(?<path>(?:\\\\\\\\.|[^\\\"])*?)\\\"", RegexOptions.IgnoreCase))
                {
                    string library = match.Groups["path"].Value.Replace("\\\\", "\\");
                    SearchTree(Path.Combine(library, "steamapps", "common"), 3, 500, 70);
                    if (results.Count > 0) break;
                }
            }
            catch { }
        }

        progressLog?.Invoke("Tarama tamamlandı. " + results.Count + " geçerli SavageWind kurulumu bulundu.");
        progress?.Invoke(100);
        return OrderedResults();
    }

    private static string JsonString(JsonElement element, string property)
    {
        return element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString() ?? string.Empty : string.Empty;
    }

    private static int ScorePath(string path)
    {
        string p = path.ToLowerInvariant();
        int score = 0;
        if (p.Contains("recomp library")) score += 100;
        if (p.Contains("recomplauncher")) score += 35;
        if (p.Contains("savagewindrecomp") || p.Contains("savage wind recomp")) score += 100;
        if (p.Contains("savagewind") || p.Contains("savage wind")) score += 65;
        if (p.Contains("\\games\\") || p.Contains("\\game\\")) score += 25;
        if (p.Contains("\\steamapps\\common\\")) score += 15;
        return score;
    }

    private static void ScanShortcuts(string root, Action<string?, int> addExe)
    {
        if (!Directory.Exists(root)) return;
        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null) return;
        object? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            if (shell is null) return;
            dynamic dispatch = shell;
            var queue = new Queue<(string Path, int Depth)>();
            queue.Enqueue((root, 0));
            int count = 0;
            while (queue.Count > 0 && count < 240)
            {
                var item = queue.Dequeue();
                count++;
                try
                {
                    foreach (string shortcutPath in Directory.EnumerateFiles(item.Path, "*.lnk", SearchOption.TopDirectoryOnly))
                    {
                        object? shortcut = null;
                        try
                        {
                            shortcut = dispatch.CreateShortcut(shortcutPath);
                            dynamic link = shortcut!;
                            string target = Convert.ToString(link.TargetPath) ?? string.Empty;
                            if (string.Equals(Path.GetFileName(target), "savagewind.exe", StringComparison.OrdinalIgnoreCase)) addExe(target, 260);
                        }
                        catch { }
                        finally { if (shortcut is not null && Marshal.IsComObject(shortcut)) Marshal.FinalReleaseComObject(shortcut); }
                    }
                    if (item.Depth >= 3) continue;
                    foreach (string child in Directory.EnumerateDirectories(item.Path, "*", SearchOption.TopDirectoryOnly))
                    {
                        string name = Path.GetFileName(child);
                        if (ShouldSkipShortcutFolder(name)) continue;
                        try { if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) != 0) continue; } catch { continue; }
                        queue.Enqueue((child, item.Depth + 1));
                    }
                }
                catch { }
            }
        }
        catch { }
        finally { if (shell is not null && Marshal.IsComObject(shell)) Marshal.FinalReleaseComObject(shell); }
    }

    private static bool ShouldSkipShortcutFolder(string name)
    {
        string n = name.ToLowerInvariant();
        return n is "windows" or "system volume information" or "$recycle.bin" or "node_modules";
    }
}

internal static class InstallerEngine
{
    private const string Product = "BotW-SavageWind-HybridTR";
    private const string OriginalMod = "BotW-Turkce-Yama";
    private const string HybridMod = "BotW-Hybrid-Localization";
    private const string PayloadResource = "BotW.SavageWind.HybridTR.Payload.zip";
    private const string CompilerResource = "BotW.SavageWind.HybridTR.BotwTr.dll";
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static Assembly? _compilerAssembly;

    public static bool HasExistingStandaloneInstall(string gameExe)
    {
        try
        {
            if (!GameLocator.Validate(gameExe, out _)) return false;
            string root = Path.GetDirectoryName(Path.GetFullPath(gameExe))!;
            string statePath = ResolveStatePathForGame(root, migrateLegacy: false);
            if (!File.Exists(statePath)) return false;
            AssertNoReparseIfExists(statePath);
            var state = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(statePath), JsonOptions);
            return state is not null
                && string.Equals(Path.GetFullPath(state.GameRoot), root, StringComparison.OrdinalIgnoreCase)
                && IsSafeBackupRoot(root, state.BackupRoot);
        }
        catch { return false; }
    }

    internal static bool IsSafeBackupRoot(string gameRoot, string backupRoot)
    {
        try
        {
            string root = Path.GetFullPath(gameRoot);
            string expectedBase = Path.GetFullPath(Path.Combine(root, "backups", Product)) + Path.DirectorySeparatorChar;
            string backup = Path.GetFullPath(backupRoot);
            if (!backup.StartsWith(expectedBase, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(backup))
                return false;

            AssertNoReparse(backup, root);
            string manifest = Path.Combine(backup, "backup-manifest.json");
            AssertNoReparseIfExists(manifest);
            return File.Exists(manifest);
        }
        catch { return false; }
    }

    public static OperationResult Install(string target, bool launcherTurkish, Action<int> progress, Action<string> log)
    {
        string? work = null;
        string? sameVolumeStage = null;
        try
        {
            if (!GameLocator.Validate(target, out string validationMessage)) throw new InvalidDataException(validationMessage);
            work = Path.Combine(Path.GetTempPath(), Product + "-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            string payloadRoot = ExtractAndVerifyPayload(work, log);
            string licenseFile = Path.Combine(payloadRoot, "Payload", "Licenses", "ORIGINAL-UPSTREAM-LICENSE.txt");
            if (!File.Exists(licenseFile)) throw new FileNotFoundException("Orijinal kaynak lisans/atıf dosyası payload içinde bulunamadı.");
            log("Orijinal çeviri ve araç lisans/atıf dosyası hazır.");
            progress(18);
            string originalSource = Path.Combine(payloadRoot, "Payload", "Mods", OriginalMod);
            string hybridSource = Path.Combine(payloadRoot, "Payload", "Mods", HybridMod);
            string originalTextSource = Path.Combine(payloadRoot, "Payload", "OriginalSource", "metin", "tr");
            string originalMetadata = Path.Combine(payloadRoot, "Payload", "OriginalSource", "Metadata");
            string textSource = Path.Combine(payloadRoot, "Payload", "HybridSource", "metin", "tr");
            string metadata = Path.Combine(payloadRoot, "Payload", "HybridSource", "Metadata");
            string targetRoot = Path.GetDirectoryName(Path.GetFullPath(target))!;
            string regionSource = Path.Combine(targetRoot, "extracted", "romfs", "Pack");
            string euPack = Path.Combine(regionSource, "Bootup_EUen.pack");
            string usPack = Path.Combine(regionSource, "Bootup_USen.pack");
            if (!File.Exists(euPack)) throw new InvalidDataException("Bootup_EUen.pack bulunamadı. Her iki kurulum türünde de yerel oyun paketleri gerekir.");
            string gameRstb = Path.Combine(targetRoot, "extracted", "romfs", "System", "Resource", "ResourceSizeTable.product.srsizetable");
            if (!File.Exists(gameRstb)) throw new InvalidDataException("ResourceSizeTable.product.srsizetable bulunamadı. Güvenli paket derlemesi için oyun dosyalarını SavageWind içinden yeniden çıkartın.");

            progress(25);
            ValidateOriginalSource(originalTextSource, originalMetadata, log);
            ValidateSource(textSource, metadata, log);
            string filtered = Path.Combine(work, "HybridTexts");
            FilterHybridProfile(textSource, filtered, log);
            progress(45);

            string stageRoot = Path.Combine(work, "Stage");
            string stageOriginal = Path.Combine(stageRoot, OriginalMod);
            string stageHybrid = Path.Combine(stageRoot, HybridMod);
            CopyDirectory(originalSource, stageOriginal);
            CopyDirectory(hybridSource, stageHybrid);
            string originalRomfs = Path.Combine(stageOriginal, "romfs");
            Directory.CreateDirectory(Path.Combine(originalRomfs, "Pack"));

            // Build the complete original Turkish layer first. Keep its generated RSTB,
            // then use the resulting translated Bootup packs as the hybrid layer's base.
            // This makes Hybrid=ON + Original=OFF retain every untranslated original-TR entry.
            CompilePack(euPack, originalTextSource, originalRomfs, gameRstb, log, false);
            RequireOutput(Path.Combine(originalRomfs, "Pack", "Bootup_EUen.pack"));
            string originalRstb = RequireGeneratedRstb(originalRomfs);
            if (File.Exists(usPack))
            {
                CompilePack(usPack, originalTextSource, originalRomfs, originalRstb, log, false);
                RequireOutput(Path.Combine(originalRomfs, "Pack", "Bootup_USen.pack"));
                originalRstb = RequireGeneratedRstb(originalRomfs);
            }

            string buildMarker = Path.Combine(stageHybrid, "BUILD-REQUIRED.txt");
            if (File.Exists(buildMarker)) File.Delete(buildMarker);
            string hybridRomfs = Path.Combine(stageHybrid, "romfs");
            Directory.CreateDirectory(Path.Combine(hybridRomfs, "Pack"));
            string originalEuOutput = Path.Combine(originalRomfs, "Pack", "Bootup_EUen.pack");
            CompilePack(originalEuOutput, filtered, hybridRomfs, originalRstb, log, true);
            RequireOutput(Path.Combine(hybridRomfs, "Pack", "Bootup_EUen.pack"));
            string hybridRstb = RequireGeneratedRstb(hybridRomfs);
            if (File.Exists(usPack))
            {
                string originalUsOutput = Path.Combine(originalRomfs, "Pack", "Bootup_USen.pack");
                CompilePack(originalUsOutput, filtered, hybridRomfs, hybridRstb, log, true);
                RequireOutput(Path.Combine(hybridRomfs, "Pack", "Bootup_USen.pack"));
                hybridRstb = RequireGeneratedRstb(hybridRomfs);
            }
            log("Hibrit paketler orijinal Türkçe paketlerin üzerine uygulandı; Türkçe temel metinler korunuyor.");
            WriteModMetadata(stageHybrid, AppBuildInfo.CurrentVersion, "Hibrit Türkçe hikâye ve diyaloglar; onaylı İngilizce oyun terimleri. Türkçe fontlar dahildir.");
            WriteModMetadata(stageOriginal, "1.3.0", "Orijinal tam Türkçe PC yaması. Kaynak: Yusuf Talha Alişan.");
            progress(70);

            progress(82);
            string deployRoot = targetRoot;
            sameVolumeStage = Path.Combine(deployRoot, "." + Product + "-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sameVolumeStage);
            string deployOriginal = Path.Combine(sameVolumeStage, OriginalMod);
            string deployHybrid = Path.Combine(sameVolumeStage, HybridMod);
            CopyDirectory(stageOriginal, deployOriginal);
            CopyDirectory(stageHybrid, deployHybrid);

            {
                string modsDir = Path.Combine(targetRoot, "mods");
                AssertNoReparse(modsDir, targetRoot);
                Directory.CreateDirectory(modsDir);
                string modsTxt = Path.Combine(targetRoot, "mods.txt");
                AssertNoReparseIfExists(modsTxt);
                string backupRoot = CreateBackup(targetRoot, modsTxt, launcherTurkish, log);
                string statePath = ResolveStatePathForGame(targetRoot, migrateLegacy: true);
                string previousStateBackup = Path.Combine(backupRoot, "install-state.previous.json");
                bool previousStateExisted = File.Exists(statePath);
                if (previousStateExisted)
                {
                    File.Copy(statePath, previousStateBackup, true);
                    string oldStateHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(statePath))).ToLowerInvariant();
                    string savedStateHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(previousStateBackup))).ToLowerInvariant();
                    if (!oldStateHash.Equals(savedStateHash, StringComparison.Ordinal)) throw new IOException("Önceki kurulum kaydı yedeklenemedi.");
                }
                SaveInstallState(targetRoot, backupRoot);
                try
                {
                    ApplyStandaloneTransaction(targetRoot, deployOriginal, deployHybrid, modsTxt, backupRoot, launcherTurkish, log);
                }
                catch
                {
                    if (previousStateExisted && File.Exists(previousStateBackup)) RestoreInstallStateSnapshot(statePath, previousStateBackup);
                    else if (File.Exists(statePath)) File.Delete(statePath);
                    throw;
                }
                progress(100);
                return new OperationResult(true, "İki Türkçe mod kuruldu. Hibrit mod öncelikli, orijinal Türkçe mod yedek katman olarak hazır.\n\nYedek: " + backupRoot);
            }
        }
        catch (Exception ex)
        {
            log("HATA: " + ex.Message);
            return new OperationResult(false, "Kurulum tamamlanamadı. Mevcut kurulum korunmaya çalışıldı.\n\n" + ex.Message);
        }
        finally
        {
            if (sameVolumeStage is not null) TryDeleteDirectory(sameVolumeStage);
            if (work is not null) TryDeleteDirectory(work);
        }
    }

    public static OperationResult RestoreLast(string gameExe)
    {
        if (!GameLocator.Validate(gameExe, out string validationMessage))
            return new OperationResult(false, "Seçili SavageWind kurulumu doğrulanamadı; hiçbir dosya değiştirilmedi. " + validationMessage);
        string selectedGameRoot = Path.GetDirectoryName(Path.GetFullPath(gameExe))!;
        string statePath = ResolveStatePathForGame(selectedGameRoot, migrateLegacy: true);
        if (!File.Exists(statePath)) return new OperationResult(false, "Seçili SavageWind kurulumu için geri alınacak bir kurulum kaydı bulunamadı.");
        AssertNoReparseIfExists(statePath);
        var state = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(statePath), JsonOptions) ?? throw new InvalidDataException("Kurulum kaydı okunamadı.");
        if (!string.Equals(Path.GetFullPath(state.GameRoot), selectedGameRoot, StringComparison.OrdinalIgnoreCase))
            return new OperationResult(false, "Kurulum kaydı seçili SavageWind klasörüyle eşleşmiyor; hiçbir dosya değiştirilmedi.");
        string expectedBackupBase = Path.GetFullPath(Path.Combine(state.GameRoot, "backups", Product)) + Path.DirectorySeparatorChar;
        string backupFullPath = Path.GetFullPath(state.BackupRoot);
        if (!backupFullPath.StartsWith(expectedBackupBase, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(backupFullPath)) return new OperationResult(false, "Yedek yolu güvenli değil veya bulunamadı; hiçbir dosya değiştirilmedi.");
        // Check every existing parent between the game root and backup folder.
        // Checking only the final directory would miss a junction in an ancestor.
        AssertNoReparse(backupFullPath, state.GameRoot);
        string backupManifestPath = Path.Combine(backupFullPath, "backup-manifest.json");
        AssertNoReparseIfExists(backupManifestPath);
        var manifest = JsonSerializer.Deserialize<BackupManifest>(File.ReadAllText(backupManifestPath), JsonOptions) ?? throw new InvalidDataException("Yedek manifesti okunamadı.");
        string previousStateBackupPath = Path.Combine(state.BackupRoot, "install-state.previous.json");
        AssertNoReparseIfExists(previousStateBackupPath);
        InstallState? previousInstallState = null;
        if (File.Exists(previousStateBackupPath))
        {
            previousInstallState = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(previousStateBackupPath), JsonOptions)
                ?? throw new InvalidDataException("Önceki kurulum kaydı okunamadı; hiçbir dosya değiştirilmedi.");
            string previousBackupRoot = Path.GetFullPath(previousInstallState.BackupRoot);
            string previousManifestPath = Path.Combine(previousBackupRoot, "backup-manifest.json");
            if (!string.Equals(Path.GetFullPath(previousInstallState.GameRoot), Path.GetFullPath(state.GameRoot), StringComparison.OrdinalIgnoreCase)
                || !previousBackupRoot.StartsWith(expectedBackupBase, StringComparison.OrdinalIgnoreCase)
                || !Directory.Exists(previousBackupRoot)
                || !File.Exists(previousManifestPath))
                throw new InvalidDataException("Önceki kurulum kaydı güvenli biçimde doğrulanamadı; hiçbir dosya değiştirilmedi.");
            AssertNoReparse(previousBackupRoot, state.GameRoot);
            AssertNoReparseIfExists(previousManifestPath);
        }
        string modsDir = Path.Combine(state.GameRoot, "mods");
        if (Directory.Exists(modsDir) && (File.GetAttributes(modsDir) & FileAttributes.ReparsePoint) != 0) return new OperationResult(false, "mods klasörü bağlantı noktası; hiçbir dosya değiştirilmedi.");
        if (manifest.OriginalExisted && !Directory.Exists(Path.Combine(state.BackupRoot, OriginalMod))) return new OperationResult(false, "Orijinal mod yedeği eksik; hiçbir dosya değiştirilmedi.");
        if (manifest.HybridExisted && !Directory.Exists(Path.Combine(state.BackupRoot, HybridMod))) return new OperationResult(false, "Hibrit mod yedeği eksik; hiçbir dosya değiştirilmedi.");
        if (manifest.OriginalExisted && !DirectoryTreeHash(Path.Combine(state.BackupRoot, OriginalMod)).Equals(manifest.OriginalHash, StringComparison.Ordinal)) return new OperationResult(false, "Orijinal mod yedeği değişmiş; hiçbir dosya değiştirilmedi.");
        if (manifest.HybridExisted && !DirectoryTreeHash(Path.Combine(state.BackupRoot, HybridMod)).Equals(manifest.HybridHash, StringComparison.Ordinal)) return new OperationResult(false, "Hibrit mod yedeği değişmiş; hiçbir dosya değiştirilmedi.");
        string backupModsTxtPath = Path.Combine(state.BackupRoot, "mods.txt");
        if (manifest.ModsTxtExisted && (!File.Exists(backupModsTxtPath) || !Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(backupModsTxtPath))).Equals(manifest.ModsTxtHash, StringComparison.OrdinalIgnoreCase)))
            return new OperationResult(false, "mods.txt yedeği eksik veya değişmiş; hiçbir dosya değiştirilmedi.");

        Directory.CreateDirectory(modsDir);
        string? modsTxtRollback = null;
        string modsTxtPath = Path.Combine(state.GameRoot, "mods.txt");
        AssertNoReparseIfExists(modsTxtPath);
        AssertNoReparseIfExists(Path.Combine(state.BackupRoot, "mods.txt"));
        bool hadModsTxtBeforeRestore = File.Exists(modsTxtPath);
        if (hadModsTxtBeforeRestore)
        {
            modsTxtRollback = Path.Combine(state.BackupRoot, "mods.txt-before-restore-" + Guid.NewGuid().ToString("N"));
            File.Copy(modsTxtPath, modsTxtRollback, true);
        }
        string preservedRoot = Path.Combine(state.BackupRoot, "Current-Before-Restore-" + Guid.NewGuid().ToString("N"));
        string failedRoot = Path.Combine(state.BackupRoot, "Failed-Restore-" + Guid.NewGuid().ToString("N"));
        object? launcherEnvBeforeRestore = null;
        bool launcherEnvExistedBeforeRestore = false;
        using (var environmentKey = Registry.CurrentUser.OpenSubKey("Environment", writable: false))
        {
            launcherEnvBeforeRestore = environmentKey?.GetValue("SAVAGEWIND_MENU_LANG", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            launcherEnvExistedBeforeRestore = launcherEnvBeforeRestore is not null;
        }
        try
        {
            foreach (string name in new[] { OriginalMod, HybridMod })
            {
                string live = Path.Combine(modsDir, name);
                string preserved = Path.Combine(preservedRoot, name);
                bool existed = name == OriginalMod ? manifest.OriginalExisted : manifest.HybridExisted;
                string? restoreTemp = null;
                if (existed)
                {
                    string backup = Path.Combine(state.BackupRoot, name);
                    _ = DirectoryTreeHash(backup);
                    restoreTemp = Path.Combine(modsDir, "." + name + ".restore-" + Guid.NewGuid().ToString("N"));
                    CopyDirectory(backup, restoreTemp);
                    if (!DirectoryTreeHash(restoreTemp).Equals(DirectoryTreeHash(backup), StringComparison.Ordinal)) throw new IOException("Yedek geri yükleme kopyası doğrulanamadı: " + name);
                }
                if (Directory.Exists(live))
                {
                    if ((File.GetAttributes(live) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Mod klasörü bağlantı noktası; geri alma durduruldu: " + name);
                    Directory.CreateDirectory(Path.GetDirectoryName(preserved)!);
                    if (Directory.Exists(preserved)) throw new IOException("Geri alma geçici klasörü zaten mevcut: " + preserved);
                    Directory.Move(live, preserved);
                }
                if (restoreTemp is not null) Directory.Move(restoreTemp, live);
            }
            RestorePreviousModLines(modsTxtPath, manifest, state.BackupRoot);
            RestoreLauncherLanguage(manifest);
            // Keep the previous install record when this was an update/reinstall,
            // so the user can roll back one installation generation at a time.
            if (previousInstallState is not null)
                RestoreInstallStateSnapshot(statePath, previousStateBackupPath);
            else
                File.Delete(statePath);
            return new OperationResult(true, "Önceki mod klasörleri geri yüklendi. Güncel kurulum kopyası yedekte Current-Before-Restore altında saklandı.\n\nYedek: " + state.BackupRoot);
        }
        catch
        {
            foreach (string name in new[] { OriginalMod, HybridMod }.Reverse())
            {
                string live = Path.Combine(modsDir, name);
                string preserved = Path.Combine(preservedRoot, name);
                if (Directory.Exists(live))
                {
                    string failed = Path.Combine(failedRoot, name);
                    Directory.CreateDirectory(Path.GetDirectoryName(failed)!);
                    if (!Directory.Exists(failed)) Directory.Move(live, failed);
                }
                if (Directory.Exists(preserved) && !Directory.Exists(live)) Directory.Move(preserved, live);
            }
            if (modsTxtRollback is not null && File.Exists(modsTxtRollback))
                RestoreFileSnapshotAtomically(modsTxtPath, modsTxtRollback, "mods.txt");
            else if (!hadModsTxtBeforeRestore && File.Exists(modsTxtPath))
                File.Delete(modsTxtPath);
            try { RestoreLauncherLanguage(launcherEnvExistedBeforeRestore, launcherEnvBeforeRestore?.ToString()); } catch { }
            throw;
        }
    }

    private static string ExtractAndVerifyPayload(string work, Action<string> log)
    {
        using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(PayloadResource);
        if (stream is null) throw new FileNotFoundException("Gömülü kurulum payload'ı bulunamadı.");
        string zipPath = Path.Combine(work, "payload.zip");
        using (var file = File.Create(zipPath)) stream.CopyTo(file);
        string extract = Path.Combine(work, "PayloadRoot"); Directory.CreateDirectory(extract);
        using (var archive = ZipFile.OpenRead(zipPath))
        {
            foreach (var entry in archive.Entries)
            {
                string safeEntryName = entry.FullName.Replace('\\', '/').Replace('/', Path.DirectorySeparatorChar);
                if (Path.IsPathRooted(safeEntryName)) throw new InvalidDataException("Payload içinde köklü dosya yolu kullanılamaz: " + entry.FullName);
                string full = Path.GetFullPath(Path.Combine(extract, safeEntryName));
                string prefix = Path.GetFullPath(extract) + Path.DirectorySeparatorChar;
                if (!full.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Güvensiz payload yolu: " + entry.FullName);
                if (string.IsNullOrEmpty(entry.Name)) { Directory.CreateDirectory(full); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(full)!);
                entry.ExtractToFile(full, true);
            }
        }
        string[] roots = Directory.GetDirectories(extract);
        if (roots.Length != 1) throw new InvalidDataException("Payload tek bir kök klasör içermelidir.");
        string root = roots[0];
        string manifest = Path.Combine(root, "PAYLOAD-MANIFEST.csv");
        if (!File.Exists(manifest)) throw new FileNotFoundException("Payload manifesti bulunamadı.");
        var rows = ReadCsv(File.ReadAllText(manifest, Encoding.UTF8)).Skip(1).Where(x => x.Count >= 3).ToArray();
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            string relative = row[0].Replace('/', Path.DirectorySeparatorChar);
            string file = Path.GetFullPath(Path.Combine(root, relative));
            if (!file.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Manifest yolu güvenli değil: " + relative);
            if (!listed.Add(Path.GetFullPath(file))) throw new InvalidDataException("Manifestte yinelenen dosya: " + relative);
            if (!File.Exists(file)) throw new FileNotFoundException("Payload dosyası eksik: " + relative);
            var info = new FileInfo(file);
            if (info.Length != long.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture)) throw new InvalidDataException("Payload boyutu uyuşmuyor: " + relative);
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant();
            if (!hash.Equals(row[2], StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Payload SHA-256 uyuşmuyor: " + relative);
        }
        int actualCount = Directory.GetFiles(root, "*", SearchOption.AllDirectories).Count(x => !string.Equals(x, manifest, StringComparison.OrdinalIgnoreCase));
        if (actualCount != rows.Length) throw new InvalidDataException($"Payload manifest dosya sayısı uyuşmuyor: {rows.Length}/{actualCount}.");
        log($"Gömülü kaynak paketi ve {rows.Length} dosyanın SHA-256 değerleri doğrulandı.");
        return root;
    }

    internal static void ValidateManifestPathSet(IEnumerable<string> manifestPaths, IEnumerable<string> actualPaths, string label)
    {
        static string Normalize(string path) => path.Replace('\\', '/');
        var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string rawPath in manifestPaths)
        {
            string path = Normalize(rawPath);
            if (string.IsNullOrWhiteSpace(path))
                throw new InvalidDataException($"{label} manifestinde boş dosya yolu var.");
            if (!listed.Add(path))
                throw new InvalidDataException($"{label} manifestinde yinelenen dosya yolu var: {path}");
        }

        string[] actualList = actualPaths.Select(Normalize).ToArray();
        var actual = new HashSet<string>(actualList, StringComparer.OrdinalIgnoreCase);
        if (actual.Count != actualList.Length || !listed.SetEquals(actual))
            throw new InvalidDataException($"{label} manifestindeki dosya listesi gerçek JSON dosyalarıyla birebir eşleşmiyor.");
    }

    private static string NormalizeAndValidateRelativePath(string relative, string label)
    {
        string normalized = relative.Replace('\\', '/');
        if (string.IsNullOrWhiteSpace(normalized)
            || normalized.StartsWith("/", StringComparison.Ordinal)
            || normalized.Contains(':')
            || Path.IsPathRooted(normalized)
            || normalized.Split('/').Any(segment => segment.Length == 0 || segment is "." or ".."))
            throw new InvalidDataException($"{label} içinde güvenli olmayan göreli yol: {relative}");
        return normalized;
    }

    private static void ValidateOriginalSource(string sourceText, string metadata, Action<string> log)
    {
        string contextPath = Path.Combine(metadata, "SOURCE-INFO.json");
        string treePath = Path.Combine(metadata, "TREE-SHA256.csv");
        using var context = JsonDocument.Parse(File.ReadAllText(contextPath, Encoding.UTF8));
        string commit = context.RootElement.GetProperty("source_commit").GetString() ?? "";
        int count = context.RootElement.GetProperty("source_file_count").GetInt32();
        if (commit != "06654862829f7b9947f6dcbea3aed3cd5b1b75f9" || count != 1060)
            throw new InvalidDataException("Orijinal Türkçe kaynak sürümü beklenen v1.3.0 kaynağı değil.");

        int verified = 0;
        var manifestPaths = new List<string>();
        foreach (var row in ReadCsv(File.ReadAllText(treePath, Encoding.UTF8)).Skip(1))
        {
            if (row.Count < 4) continue;
            string relative = NormalizeAndValidateRelativePath(row[0], "Orijinal kaynak manifesti");
            string file = Path.GetFullPath(Path.Combine(sourceText, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!file.StartsWith(Path.GetFullPath(sourceText) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Orijinal kaynak yolu kök dışına çıkıyor.");
            if (!File.Exists(file)) throw new FileNotFoundException("Orijinal Türkçe kaynak dosyası eksik: " + relative);
            var info = new FileInfo(file);
            if (info.Length != long.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture)) throw new InvalidDataException("Orijinal kaynak boyutu uyuşmuyor: " + relative);
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant();
            if (!hash.Equals(row[2], StringComparison.OrdinalIgnoreCase) || row[3] != commit) throw new InvalidDataException("Orijinal kaynak hash/commit uyuşmuyor: " + relative);
            using var json = JsonDocument.Parse(File.ReadAllText(file, Encoding.UTF8));
            if (!json.RootElement.TryGetProperty("entries", out var entries) || entries.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Orijinal JSON entries yapısı geçersiz: " + relative);
            manifestPaths.Add(relative);
            verified++;
        }

        string[] actualPaths = Directory.GetFiles(sourceText, "*.json", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(sourceText, path).Replace('\\', '/')).ToArray();
        ValidateManifestPathSet(manifestPaths, actualPaths, "Orijinal Türkçe kaynak");
        if (verified != 1060 || actualPaths.Length != 1060)
            throw new InvalidDataException($"Orijinal Türkçe kaynak doğrulaması eksik: {verified}/1060.");
        log("Orijinal Türkçe kaynakları doğrulandı: 1.060/1.060.");
    }

    private static void ValidateSource(string sourceText, string metadata, Action<string> log)
    {
        string contextPath = Path.Combine(metadata, "V6.2-CONTEXT-MANIFEST.json");
        string treePath = Path.Combine(metadata, "V6.2-TREE-SHA256.csv");
        using var context = JsonDocument.Parse(File.ReadAllText(contextPath, Encoding.UTF8));
        var root = context.RootElement;
        string commit = root.GetProperty("source_commit").GetString() ?? "";
        int count = root.GetProperty("source_file_count").GetInt32();
        string manifestHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(treePath))).ToLowerInvariant();
        string expectedManifestHash = root.GetProperty("integrity").GetProperty("candidate_tree_manifest_sha256").GetString() ?? "";
        if (commit != "06654862829f7b9947f6dcbea3aed3cd5b1b75f9" || count != 1060 || manifestHash != expectedManifestHash)
            throw new InvalidDataException("Hibrit kaynak manifesti beklenen sürümle uyuşmuyor.");

        int verified = 0;
        var manifestPaths = new List<string>();
        foreach (var row in ReadCsv(File.ReadAllText(treePath, Encoding.UTF8)).Skip(1))
        {
            if (row.Count < 4) continue;
            string relative = NormalizeAndValidateRelativePath(row[0], "Hibrit kaynak manifesti");
            string path = Path.GetFullPath(Path.Combine(sourceText, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!path.StartsWith(Path.GetFullPath(sourceText) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Kaynak yolu kök dışına çıkıyor.");
            if (!File.Exists(path)) throw new FileNotFoundException("Hibrit kaynak dosyası eksik: " + relative);
            var fi = new FileInfo(path);
            if (fi.Length != long.Parse(row[1], System.Globalization.CultureInfo.InvariantCulture)) throw new InvalidDataException("Kaynak boyutu uyuşmuyor: " + relative);
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
            if (!hash.Equals(row[2], StringComparison.OrdinalIgnoreCase) || row[3] != commit) throw new InvalidDataException("Kaynak hash/commit uyuşmuyor: " + relative);
            manifestPaths.Add(relative);
            verified++;
        }

        string[] actualPaths = Directory.GetFiles(sourceText, "*.json", SearchOption.AllDirectories)
            .Select(path => Path.GetRelativePath(sourceText, path).Replace('\\', '/')).ToArray();
        ValidateManifestPathSet(manifestPaths, actualPaths, "Hibrit kaynak");
        if (verified != 1060 || actualPaths.Length != 1060)
            throw new InvalidDataException($"Hibrit kaynak doğrulaması eksik: {verified}/1060.");

        VerifyTask07Patches(sourceText, Path.Combine(metadata, "TASK07-RECORD-PATCH.csv"));
        log("Hibrit çeviri kaynakları doğrulandı: 1.060/1.060.");
    }

    private static void VerifyTask07Patches(string sourceText, string csvPath)
    {
        var rows = ReadCsv(File.ReadAllText(csvPath, Encoding.UTF8)).Skip(1).ToList();
        if (rows.Count != 168) throw new InvalidDataException("Task07 onaylı terim listesi 168 satır değil.");
        string sourceRoot = Path.GetFullPath(sourceText) + Path.DirectorySeparatorChar;
        var seenRecords = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows)
        {
            if (row.Count < 7) throw new InvalidDataException("Task07 CSV kaydı bozuk.");
            string relative = NormalizeAndValidateRelativePath(row[2], "Task07 onaylı terim listesi");
            string label = row[3]; string sourceEn = row[4]; string approvedTr = row[6];
            if (string.IsNullOrWhiteSpace(label) || !seenRecords.Add(relative + "\0" + label))
                throw new InvalidDataException("Task07 onaylı terim listesinde boş veya yinelenen kayıt var.");
            string file = Path.GetFullPath(Path.Combine(sourceText, relative.Replace('/', Path.DirectorySeparatorChar)));
            if (!file.StartsWith(sourceRoot, StringComparison.OrdinalIgnoreCase) || !File.Exists(file))
                throw new InvalidDataException("Task07 kaynak yolu bulunamadı veya kaynak kökünün dışında: " + relative);
            using var doc = JsonDocument.Parse(File.ReadAllText(file, Encoding.UTF8));
            var match = doc.RootElement.GetProperty("entries").EnumerateArray().Where(e => e.GetProperty("label").GetString() == label).ToArray();
            if (match.Length != 1 || match[0].GetProperty("en").GetString() != sourceEn || match[0].GetProperty("tr").GetString() != approvedTr)
                throw new InvalidDataException("Onaylı terim kaydı kaynak JSON ile uyuşmuyor: " + relative + " / " + label);
        }
    }

    private static void FilterHybridProfile(string source, string destination, Action<string> log)
    {
        string[] categories = { "ActorType", "DemoMsg", "EventFlowMsg", "LayoutMsg", "QuestMsg", "ShoutMsg", "StaticMsg", "Tips" };
        string[] staticExpected = { "ChannelSelect", "CookEffect", "DemoActorSubText", "Dungeon", "ErrorMessage", "GetDemoOther", "HardMode", "LocationMarker", "Reference", "SpecialStatus", "StaffRoll" };
        var staticFiles = Directory.GetFiles(Path.Combine(source, "StaticMsg"), "*.json").Select(Path.GetFileNameWithoutExtension).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        if (!staticFiles.SequenceEqual(staticExpected.OrderBy(x => x, StringComparer.Ordinal))) throw new InvalidDataException("StaticMsg kaynak dosya listesi değişmiş; kurulum durduruldu.");
        var turkishExact = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal)
        {
            ["LayoutMsg/DLCWindow_00"] = new(new[] { "0021", "0024", "0027", "0028", "0002", "0005", "0008", "0011", "0014", "0017", "0020", "0023", "0026", "0029" }, StringComparer.Ordinal),
            ["LayoutMsg/PauseMenu_00"] = new(new[] { "0063" }.Concat(Enumerable.Range(100, 23).Select(i => i.ToString("D4"))), StringComparer.Ordinal),
            ["QuestMsg/QL_DarkWoods"] = new(new[] { "QL_DarkWoods_Name" }, StringComparer.Ordinal),
            ["QuestMsg/QL_BalladOfHeroes"] = new(new[] { "QL_BalladOfHeroes_Name" }, StringComparer.Ordinal),
            ["StaticMsg/SpecialStatus"] = new(new[] { "Cb_MasterSwordPowUp_Name" }, StringComparer.Ordinal)
        };
        var englishWholeFiles = new HashSet<string>(new[] { "StaticMsg/ChannelSelect", "StaticMsg/DemoActorSubText", "StaticMsg/Dungeon", "StaticMsg/ErrorMessage", "StaticMsg/GetDemoOther", "StaticMsg/HardMode", "StaticMsg/LocationMarker", "StaticMsg/Reference" }, StringComparer.Ordinal);
        var turkishWholeFiles = new HashSet<string>(new[] { "StaticMsg/StaffRoll" }, StringComparer.Ordinal);
        var englishWholeCategories = new HashSet<string>(new[] { "LayoutMsg" }, StringComparer.Ordinal);
        var englishSuffix = new Dictionary<string, string[]>(StringComparer.Ordinal) { ["ActorType"] = new[] { "_Name", "_Spec", "_BaseName" }, ["QuestMsg"] = new[] { "_Name", "_Title", "_ShortName" } };
        var englishFileSuffix = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["StaticMsg/CookEffect"] = new[] { "_Name", "_Name_Masculine", "_Name_Feminine", "_Name_Neuter", "_Name_Plural" },
            ["StaticMsg/SpecialStatus"] = new[] { "_Name" }
        };
        int fileCount = 0, retained = 0, english = 0;
        foreach (string category in categories)
        {
            string dir = Path.Combine(source, category);
            foreach (string file in Directory.GetFiles(dir, "*.json", SearchOption.TopDirectoryOnly))
            {
                string key = category + "/" + Path.GetFileNameWithoutExtension(file);
                JsonNode node = JsonNode.Parse(File.ReadAllText(file, Encoding.UTF8)) ?? throw new InvalidDataException("JSON okunamadı: " + file);
                var entries = node["entries"]?.AsArray() ?? throw new InvalidDataException("entries alanı yok: " + file);
                foreach (var entry in entries)
                {
                    if (entry is not JsonObject obj || obj["tr"] is null || obj["tr"]!.GetValueKind() != System.Text.Json.JsonValueKind.String) continue;
                    string label = obj["label"]?.GetValue<string>() ?? "";
                    bool keepTr = false;
                    if (turkishExact.TryGetValue(key, out var exact) && exact.Contains(label)) keepTr = true;
                    else if (key == "StaticMsg/Dungeon" && label.EndsWith("_sub", StringComparison.Ordinal)) keepTr = true;
                    else if (turkishWholeFiles.Contains(key)) keepTr = true;
                    bool englishRule = false;
                    if (!keepTr)
                    {
                        if (englishFileSuffix.TryGetValue(key, out var fileSuffix) && fileSuffix.Any(s => label.EndsWith(s, StringComparison.Ordinal))) englishRule = true;
                        else if (englishSuffix.TryGetValue(category, out var suffix) && suffix.Any(s => label.EndsWith(s, StringComparison.Ordinal))) englishRule = true;
                        else if (englishWholeFiles.Contains(key)) englishRule = true;
                        else if (englishWholeCategories.Contains(category)) englishRule = true;
                    }
                    if (englishRule)
                    {
                        // Hybrid is applied on top of the fully translated original-TR pack.
                        // Therefore an English-profile entry must explicitly write its English source text;
                        // null would leave the original Turkish base text untouched.
                        JsonNode? englishSource = obj["en"]?.DeepClone();
                        if (englishSource is null || englishSource.GetValueKind() != System.Text.Json.JsonValueKind.String)
                            throw new InvalidDataException($"İngilizce kaynak metni bulunamadı: {key} / {label}");
                        obj["tr"] = englishSource;
                        english++;
                    }
                    else retained++;
                }
                string outFile = Path.Combine(destination, category, Path.GetFileName(file));
                Directory.CreateDirectory(Path.GetDirectoryName(outFile)!);
                File.WriteAllText(outFile, node.ToJsonString(new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
                fileCount++;
            }
        }
        if (fileCount != 1060) throw new InvalidDataException($"Hibrit profil dosya sayısı beklenenden farklı: {fileCount}/1060.");
        if (turkishExact.Values.Sum(x => x.Count) != 41) throw new InvalidDataException("Hibrit profilin onaylı Türkçe istisna sayısı 41 değil.");
        ValidateCookingProfile(Path.Combine(source, "ActorType", "CookResult.json"), Path.Combine(source, "StaticMsg", "CookEffect.json"));
        log($"Dil profili hazır: {fileCount} JSON; {retained} Türkçe kayıt korundu, {english} kayıt İngilizce kaynak metnine döndürüldü.");
    }

    private static void ValidateCookingProfile(string cookResultPath, string cookEffectPath)
    {
        using var result = JsonDocument.Parse(File.ReadAllText(cookResultPath, Encoding.UTF8));
        var rows = result.RootElement.GetProperty("entries").EnumerateArray().ToArray();
        int baseCount = rows.Count(x => x.GetProperty("label").GetString()!.EndsWith("_BaseName", StringComparison.Ordinal));
        int nameCount = rows.Count(x => x.GetProperty("label").GetString()!.EndsWith("_Name", StringComparison.Ordinal));
        int descCount = rows.Count(x => x.GetProperty("label").GetString()!.EndsWith("_Desc", StringComparison.Ordinal));
        if (baseCount != 119 || nameCount != 119 || descCount != 119) throw new InvalidDataException("CookResult profili 119/119/119 değil.");
        using var effect = JsonDocument.Parse(File.ReadAllText(cookEffectPath, Encoding.UTF8));
        string[] suffixes = { "_Name", "_Name_Masculine", "_Name_Feminine", "_Name_Neuter", "_Name_Plural" };
        foreach (string suffix in suffixes)
        {
            var matching = effect.RootElement.GetProperty("entries").EnumerateArray().Where(x => x.GetProperty("label").GetString()!.EndsWith(suffix, StringComparison.Ordinal)).ToArray();
            if (matching.Length != 11 || matching.Any(x => string.IsNullOrWhiteSpace(x.GetProperty("en").GetString()) || string.IsNullOrWhiteSpace(x.GetProperty("tr").GetString())))
                throw new InvalidDataException("CookEffect alanı doğrulanamadı: " + suffix);
        }
    }

    private static string RequireGeneratedRstb(string romfsRoot)
    {
        string path = Path.Combine(romfsRoot, "System", "Resource", "ResourceSizeTable.product.srsizetable");
        if (!File.Exists(path) || new FileInfo(path).Length < 100)
            throw new InvalidDataException("Derlenen mod için güncel ResourceSizeTable üretilemedi: " + path);
        return path;
    }

    private static void CompilePack(string sourcePack, string textDir, string outputRomfs, string rstbPath, Action<string> log, bool ignoreMissing)
    {
        using Stream? resource = Assembly.GetExecutingAssembly().GetManifestResourceStream(CompilerResource);
        if (resource is null) throw new FileNotFoundException("Gömülü BotwTr derleyicisi bulunamadı.");
        _compilerAssembly ??= AssemblyLoadContext.Default.LoadFromStream(resource);
        MethodInfo? entry = _compilerAssembly.EntryPoint ?? _compilerAssembly.GetType("BotwTr.Program", throwOnError: false)?.GetMethod("Main", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
        if (entry is null) throw new MissingMethodException("BotwTr derleyicisinin giriş noktası bulunamadı.");
        var args = new List<string> { "build", sourcePack, textDir, outputRomfs };
        if (ignoreMissing) args.Add("--ignore-missing");
        if (File.Exists(rstbPath)) { args.Add("--rstb"); args.Add(rstbPath); }
        var oldOut = Console.Out; var oldErr = Console.Error; using var captured = new StringWriter();
        try
        {
            Console.SetOut(captured); Console.SetError(captured);
            object? result;
            try { result = entry.Invoke(null, new object?[] { args.ToArray() }); }
            catch (TargetInvocationException ex)
            {
                throw new InvalidOperationException("BotwTr derleyicisi hata verdi: " + (ex.InnerException?.Message ?? ex.Message) + "\n" + captured, ex.InnerException ?? ex);
            }
            if (result is int code && code != 0) throw new InvalidOperationException("BotwTr derlemesi hata kodu döndürdü: " + code + "\n" + captured);
        }
        finally { Console.SetOut(oldOut); Console.SetError(oldErr); }
        string output = Path.Combine(outputRomfs, "Pack", Path.GetFileName(sourcePack));
        RequireOutput(output);
        log(Path.GetFileName(sourcePack) + " başarıyla derlendi.");
    }

    private static void RequireOutput(string path)
    {
        if (!File.Exists(path) || new FileInfo(path).Length < 100_000) throw new InvalidDataException("Hibrit oyun paketi oluşturulamadı veya beklenenden küçük: " + path);
    }

    private static void ValidateModFolder(string modRoot, bool hybrid)
    {
        if (!Directory.Exists(modRoot)) throw new InvalidDataException("Mod klasörü bulunamadı: " + modRoot);
        foreach (string font in new[] { "Font_EU.sbfarc", "Font_US.sbfarc" })
            if (!File.Exists(Path.Combine(modRoot, "romfs", "Font", font))) throw new InvalidDataException("Türkçe font eksik: " + font);
        if (!File.Exists(Path.Combine(modRoot, "info.json"))) throw new InvalidDataException("Mod bilgisi eksik: " + modRoot);
        if (!File.Exists(Path.Combine(modRoot, "romfs", "Pack", "Bootup_EUen.pack")))
            throw new InvalidDataException((hybrid ? "Hibrit" : "Orijinal Türkçe") + " EU oyun paketi eksik.");
        if (!File.Exists(Path.Combine(modRoot, "romfs", "System", "Resource", "ResourceSizeTable.product.srsizetable")))
            throw new InvalidDataException((hybrid ? "Hibrit" : "Orijinal Türkçe") + " modunun güncel ResourceSizeTable dosyası eksik.");
    }

    private static void ValidateInstalledMods(string gameRoot)
    {
        string mods = Path.Combine(gameRoot, "mods");
        ValidateModFolder(Path.Combine(mods, OriginalMod), false);
        ValidateModFolder(Path.Combine(mods, HybridMod), true);
        string[] lines = File.ReadAllLines(Path.Combine(gameRoot, "mods.txt"), Encoding.UTF8)
            .Where(x => !string.IsNullOrWhiteSpace(x)).Take(2).ToArray();
        if (lines.Length != 2 || lines[0].Trim() != "1 " + HybridMod || lines[1].Trim() != "1 " + OriginalMod)
            throw new InvalidDataException("SavageWind mod önceliği doğrulanamadı.");
    }

    private static string CreateBackup(string gameRoot, string modsTxt, bool launcherTurkish, Action<string> log)
    {
        string baseRoot = Path.Combine(gameRoot, "backups", Product);
        AssertNoReparse(baseRoot, gameRoot);
        Directory.CreateDirectory(baseRoot);
        string backup = Path.Combine(baseRoot, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(backup);
        try
        {
        string mods = Path.Combine(gameRoot, "mods");
        bool originalExists = Directory.Exists(Path.Combine(mods, OriginalMod));
        bool hybridExists = Directory.Exists(Path.Combine(mods, HybridMod));
        string? originalHash = null, hybridHash = null, modsTxtHash = null;
        if (originalExists)
        {
            string source = Path.Combine(mods, OriginalMod);
            string destination = Path.Combine(backup, OriginalMod);
            string before = DirectoryTreeHash(source);
            CopyDirectory(source, destination);
            if (!DirectoryTreeHash(destination).Equals(before, StringComparison.Ordinal)) throw new IOException("Orijinal Türkçe mod yedeği doğrulanamadı.");
            originalHash = before;
        }
        if (hybridExists)
        {
            string source = Path.Combine(mods, HybridMod);
            string destination = Path.Combine(backup, HybridMod);
            string before = DirectoryTreeHash(source);
            CopyDirectory(source, destination);
            if (!DirectoryTreeHash(destination).Equals(before, StringComparison.Ordinal)) throw new IOException("Hibrit mod yedeği doğrulanamadı.");
            hybridHash = before;
        }
        bool modsTxtExists = File.Exists(modsTxt);
        if (modsTxtExists)
        {
            string backupModsTxt = Path.Combine(backup, "mods.txt");
            File.Copy(modsTxt, backupModsTxt, true);
            modsTxtHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(modsTxt))).ToLowerInvariant();
            if (!SHA256.HashData(File.ReadAllBytes(modsTxt)).SequenceEqual(SHA256.HashData(File.ReadAllBytes(backupModsTxt))))
                throw new IOException("mods.txt yedeği doğrulanamadı.");
        }
        object? oldEnv = null; bool envExisted = false;
        using (var key = Registry.CurrentUser.OpenSubKey("Environment", writable: false)) { oldEnv = key?.GetValue("SAVAGEWIND_MENU_LANG", null, RegistryValueOptions.DoNotExpandEnvironmentNames); envExisted = oldEnv is not null; }
        var manifest = new BackupManifest(originalExists, hybridExists, modsTxtExists, oldEnv?.ToString(), envExisted, launcherTurkish, originalHash, hybridHash, modsTxtHash);
        File.WriteAllText(Path.Combine(backup, "backup-manifest.json"), JsonSerializer.Serialize(manifest, JsonOptions), new UTF8Encoding(false));
        log("Mevcut iki modun tam kopyası ve mods.txt yedeklendi; hash doğrulaması tamamlandı.");
        return backup;
        }
        catch
        {
            // A failed snapshot is never a usable rollback point. Remove its
            // partial contents so the next attempt starts from a clean backup.
            TryDeleteDirectory(backup);
            throw;
        }
    }

    private static void ApplyStandaloneTransaction(string gameRoot, string stageOriginal, string stageHybrid, string modsTxt, string backupRoot, bool launcherTurkish, Action<string> log)
    {
        string mods = Path.Combine(gameRoot, "mods");
        string[] names = { OriginalMod, HybridMod };
        string liveSnapshot = Path.Combine(backupRoot, "Current-Before-Install");
        try
        {
            foreach (string name in names)
            {
                string target = Path.Combine(mods, name);
                string source = name == OriginalMod ? stageOriginal : stageHybrid;
                if (Directory.Exists(target))
                {
                    _ = DirectoryTreeHash(target);
                    string snapshot = Path.Combine(liveSnapshot, name);
                    Directory.CreateDirectory(Path.GetDirectoryName(snapshot)!);
                    Directory.Move(target, snapshot);
                }
                Directory.Move(source, target);
            }
            var existingLines = File.Exists(modsTxt) ? File.ReadAllLines(modsTxt, Encoding.UTF8).ToList() : new List<string>();
            var output = new List<string> { "1 " + HybridMod, "1 " + OriginalMod };
            foreach (string line in existingLines)
            {
                if (Regex.IsMatch(line, @"^\s*[01]\s+(BotW-Hybrid-Localization|BotW-Turkce-Yama)\s*$", RegexOptions.IgnoreCase)) continue;
                output.Add(line);
            }
            string temp = modsTxt + ".new." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(temp, string.Join(Environment.NewLine, output) + Environment.NewLine, new UTF8Encoding(false));
                if (File.Exists(modsTxt)) File.Replace(temp, modsTxt, null); else File.Move(temp, modsTxt);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
            SetLauncherLanguage(launcherTurkish);
            ValidateInstalledMods(gameRoot);
            log("mods.txt ve kurulu modlar doğrulandı; Hibrit mod birinci öncelikte.");
        }
        catch (Exception installationError)
        {
            var rollbackErrors = new List<Exception>();
            string failedRoot = Path.Combine(backupRoot, "Failed-Install");
            foreach (string name in names.Reverse())
            {
                string live = Path.Combine(mods, name);
                string previous = Path.Combine(liveSnapshot, name);
                try
                {
                    if (Directory.Exists(live))
                    {
                        string failed = Path.Combine(failedRoot, name);
                        Directory.CreateDirectory(Path.GetDirectoryName(failed)!);
                        if (!Directory.Exists(failed)) Directory.Move(live, failed);
                    }
                    if (Directory.Exists(previous) && !Directory.Exists(live)) Directory.Move(previous, live);
                }
                catch (Exception ex)
                {
                    rollbackErrors.Add(new IOException("Kurulum geri alınırken mod klasörü kurtarılamadı: " + name, ex));
                }
            }

            try
            {
                var manifest = JsonSerializer.Deserialize<BackupManifest>(File.ReadAllText(Path.Combine(backupRoot, "backup-manifest.json")), JsonOptions)
                    ?? throw new InvalidDataException("Yedek manifesti okunamadı.");
                RestorePreviousModLines(modsTxt, manifest, backupRoot);
            }
            catch (Exception ex)
            {
                rollbackErrors.Add(new IOException("Önceki mods.txt geri yüklenemedi.", ex));
            }

            try
            {
                var manifest = JsonSerializer.Deserialize<BackupManifest>(File.ReadAllText(Path.Combine(backupRoot, "backup-manifest.json")), JsonOptions)
                    ?? throw new InvalidDataException("Yedek manifesti okunamadı.");
                RestoreLauncherLanguage(manifest);
            }
            catch (Exception ex)
            {
                rollbackErrors.Add(new IOException("SavageWind menü dili önceki değerine döndürülemedi.", ex));
            }

            if (rollbackErrors.Count > 0)
            {
                rollbackErrors.Insert(0, installationError);
                throw new AggregateException(
                    "Kurulum başarısız oldu; geri alma sırasında da hata oluştu. Oyun klasörünü ve yedekleri kontrol edin.",
                    rollbackErrors);
            }
            throw;
        }
    }

    private static void RestorePreviousModLines(string modsTxt, BackupManifest manifest, string backupRoot)
    {
        RestorePreviousModList(modsTxt, backupRoot, manifest.ModsTxtExisted);
    }

    // Restore the complete snapshot, not just the project's two entries. This
    // preserves the user's exact mod order, comments, blank lines, encoding and
    // line endings from before installation.
    internal static void RestorePreviousModList(string modsTxt, string backupRoot, bool modsTxtExisted)
    {
        AssertNoReparseIfExists(modsTxt);
        string backupModsTxt = Path.Combine(backupRoot, "mods.txt");
        if (modsTxtExisted)
        {
            AssertNoReparseIfExists(backupModsTxt);
            if (!File.Exists(backupModsTxt))
                throw new FileNotFoundException("Önceki mods.txt yedeği bulunamadı; mevcut dosya değiştirilmedi.", backupModsTxt);

            string parent = Path.GetDirectoryName(Path.GetFullPath(modsTxt))!;
            Directory.CreateDirectory(parent);
            string temp = Path.Combine(parent, "." + Path.GetFileName(modsTxt) + ".restore-" + Guid.NewGuid().ToString("N"));
            try
            {
                File.Copy(backupModsTxt, temp, overwrite: false);
                if (File.Exists(modsTxt)) File.Replace(temp, modsTxt, null);
                else File.Move(temp, modsTxt);
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
        else if (File.Exists(modsTxt))
        {
            File.Delete(modsTxt);
        }
    }

    private static void SetLauncherLanguage(bool turkish)
    {
        using var key = Registry.CurrentUser.CreateSubKey("Environment", writable: true);
        if (turkish) key.SetValue("SAVAGEWIND_MENU_LANG", "tr", RegistryValueKind.String);
        else key.DeleteValue("SAVAGEWIND_MENU_LANG", false);
        BroadcastEnvironmentChange();
    }

    private static void RestoreLauncherLanguage(BackupManifest manifest) =>
        RestoreLauncherLanguage(manifest.LauncherEnvExisted, manifest.LauncherEnvValue);

    private static void RestoreLauncherLanguage(bool existed, string? value)
    {
        using var key = Registry.CurrentUser.CreateSubKey("Environment", writable: true);
        if (existed) key.SetValue("SAVAGEWIND_MENU_LANG", value ?? "", RegistryValueKind.String);
        else key.DeleteValue("SAVAGEWIND_MENU_LANG", false);
        BroadcastEnvironmentChange();
    }

    private static void BroadcastEnvironmentChange()
    {
        IntPtr result;
        SendMessageTimeout(new IntPtr(0xffff), 0x001A, IntPtr.Zero, "Environment", 0x0002, 5000, out result);
    }
    [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = false)] private static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint msg, IntPtr wParam, string lParam, uint flags, uint timeout, out IntPtr result);

    private static void SaveInstallState(string gameRoot, string backupRoot)
    {
        string statePath = StatePath(gameRoot);
        string dir = Path.GetDirectoryName(statePath)!;
        Directory.CreateDirectory(dir);
        string temp = statePath + ".tmp-" + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(new InstallState(gameRoot, backupRoot), JsonOptions), new UTF8Encoding(false));
            if (File.Exists(statePath)) File.Replace(temp, statePath, null);
            else File.Move(temp, statePath);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    internal static void RestoreInstallStateSnapshot(string statePath, string backupStatePath) =>
        RestoreFileSnapshotAtomically(statePath, backupStatePath, "kurulum kaydı");

    private static void RestoreFileSnapshotAtomically(string targetPath, string snapshotPath, string label)
    {
        AssertNoReparseIfExists(targetPath);
        AssertNoReparseIfExists(snapshotPath);
        if (!File.Exists(snapshotPath))
            throw new FileNotFoundException($"Önceki {label} yedeği bulunamadı; mevcut dosya değiştirilmedi.", snapshotPath);

        string parent = Path.GetDirectoryName(Path.GetFullPath(targetPath))!;
        Directory.CreateDirectory(parent);
        string temp = Path.Combine(parent, "." + Path.GetFileName(targetPath) + ".restore-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.Copy(snapshotPath, temp, overwrite: false);
            string snapshotHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(snapshotPath))).ToLowerInvariant();
            string tempHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(temp))).ToLowerInvariant();
            if (!snapshotHash.Equals(tempHash, StringComparison.Ordinal))
                throw new IOException($"Önceki {label} kopyası doğrulanamadı; mevcut dosya değiştirilmedi.");

            if (File.Exists(targetPath)) File.Replace(temp, targetPath, null);
            else File.Move(temp, targetPath);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    internal static string StatePath(string gameRoot)
    {
        string normalizedRoot = Path.GetFullPath(gameRoot)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .ToUpperInvariant();
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalizedRoot))).ToLowerInvariant();
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Product, "Installs", key + ".json");
    }

    private static string LegacyStatePath() =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Product, "install-state.json");

    private static string ResolveStatePathForGame(string gameRoot, bool migrateLegacy)
    {
        string statePath = StatePath(gameRoot);
        if (File.Exists(statePath))
        {
            AssertNoReparseIfExists(statePath);
            return statePath;
        }

        string legacyPath = LegacyStatePath();
        if (!File.Exists(legacyPath)) return statePath;
        AssertNoReparseIfExists(legacyPath);
        var legacyState = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(legacyPath), JsonOptions);
        if (legacyState is null
            || !string.Equals(Path.GetFullPath(legacyState.GameRoot), Path.GetFullPath(gameRoot), StringComparison.OrdinalIgnoreCase))
            return statePath;

        // Beta 6 stored one global state file. Migrate it only when its recorded
        // game root matches the selected installation; never attach it to another game.
        if (!migrateLegacy) return legacyPath;

        string directory = Path.GetDirectoryName(statePath)!;
        Directory.CreateDirectory(directory);
        string temp = statePath + ".migration-" + Guid.NewGuid().ToString("N");
        try
        {
            File.Copy(legacyPath, temp, overwrite: false);
            string sourceHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(legacyPath))).ToLowerInvariant();
            string copyHash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(temp))).ToLowerInvariant();
            if (!sourceHash.Equals(copyHash, StringComparison.Ordinal))
                throw new IOException("Önceki Beta 6 kurulum kaydı taşınırken doğrulanamadı.");
            File.Move(temp, statePath);
            try { File.Delete(legacyPath); } catch { }
            return statePath;
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static void WriteModMetadata(string modRoot, string version, string description)
    {
        bool hybrid = modRoot.Contains(HybridMod, StringComparison.OrdinalIgnoreCase);
        var info = new Dictionary<string, object?>
        {
            ["name"] = hybrid ? "BOTW Hybrid Localization" : "BOTW Türkçe Yama",
            ["version"] = version,
            ["author"] = hybrid ? "BotW-SavageWind-HybridTR" : "Yusuf Talha Alişan",
            ["description"] = description
        };
        if (!hybrid) info["source"] = "https://github.com/YusufAlisan53/BotW-SavageWind-Turkce";
        File.WriteAllText(Path.Combine(modRoot, "info.json"), JsonSerializer.Serialize(info, JsonOptions), new UTF8Encoding(false));
    }

    internal static string DirectoryTreeHash(string root)
    {
        if (!Directory.Exists(root) || (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidDataException("Klasör normal bir dizin değil: " + root);

        // Walk one directory at a time. Recursive SearchOption enumeration can
        // descend into a junction before the caller gets a chance to reject it.
        var pending = new Stack<DirectoryInfo>();
        var files = new List<FileInfo>();
        pending.Push(new DirectoryInfo(root));
        while (pending.Count > 0)
        {
            DirectoryInfo current = pending.Pop();
            if (!current.Exists || (current.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new InvalidDataException("Klasörde junction/symlink var: " + current.FullName);

            foreach (FileInfo file in current.GetFiles())
            {
                if ((file.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Dosya reparse point: " + file.FullName);
                files.Add(file);
            }

            foreach (DirectoryInfo directory in current.GetDirectories())
            {
                if ((directory.Attributes & FileAttributes.ReparsePoint) != 0)
                    throw new InvalidDataException("Klasörde junction/symlink var: " + directory.FullName);
                pending.Push(directory);
            }
        }

        // Keep the existing hash format for compatibility with Beta 6 backups.
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (FileInfo file in files.OrderBy(x => Path.GetRelativePath(root, x.FullName), StringComparer.OrdinalIgnoreCase))
        {
            string relative = Path.GetRelativePath(root, file.FullName).Replace('\\', '/');
            byte[] name = Encoding.UTF8.GetBytes(relative + "\0");
            sha.AppendData(name);
            using var stream = file.OpenRead();
            byte[] buffer = new byte[1024 * 128]; int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0) sha.AppendData(buffer, 0, read);
        }
        return Convert.ToHexString(sha.GetHashAndReset()).ToLowerInvariant();
    }

    private static void CopyDirectory(string source, string destination)
    {
        var info = new DirectoryInfo(source);
        if (!info.Exists || (info.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Kaynak klasör bulunamadı veya bağlantı noktası: " + source);
        Directory.CreateDirectory(destination);
        foreach (var file in info.GetFiles())
        {
            if ((file.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Kaynakta reparse point bulundu: " + file.FullName);
            file.CopyTo(Path.Combine(destination, file.Name), true);
        }
        foreach (var dir in info.GetDirectories())
        {
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Kaynakta reparse point bulundu: " + dir.FullName);
            CopyDirectory(dir.FullName, Path.Combine(destination, dir.Name));
        }
    }

    private static void AssertNoReparse(string path, string boundary)
    {
        string full = Path.GetFullPath(path); string root = Path.GetFullPath(boundary).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!full.StartsWith(root, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Hedef yol oyun klasörü dışında.");
        string cursor = full;
        while (cursor.StartsWith(Path.GetFullPath(boundary), StringComparison.OrdinalIgnoreCase))
        {
            if (Directory.Exists(cursor) && (File.GetAttributes(cursor) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Yol üzerinde junction/symlink var: " + cursor);
            string? parent = Path.GetDirectoryName(cursor); if (parent is null || parent == cursor) break; cursor = parent;
        }
    }
    private static void AssertNoReparseIfExists(string path) { if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Dosya reparse point: " + path); }
    private static void TryDeleteDirectory(string path) { try { if (Directory.Exists(path)) Directory.Delete(path, true); } catch { } }

    private static List<List<string>> ReadCsv(string content)
    {
        var rows = new List<List<string>>(); var row = new List<string>(); var cell = new StringBuilder(); bool quoted = false;
        for (int i = 0; i < content.Length; i++)
        {
            char c = content[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < content.Length && content[i + 1] == '"') { cell.Append('"'); i++; }
                else if (c == '"') quoted = false; else cell.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n') { row.Add(cell.ToString().TrimEnd('\r')); cell.Clear(); rows.Add(row); row = new List<string>(); }
            else cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString().TrimEnd('\r')); rows.Add(row); }
        if (rows.Count > 0 && rows[0].Count > 0) rows[0][0] = rows[0][0].TrimStart('\uFEFF');
        return rows;
    }

    private sealed record BackupManifest(bool OriginalExisted, bool HybridExisted, bool ModsTxtExisted, string? LauncherEnvValue, bool LauncherEnvExisted, bool LauncherTurkishApplied, string? OriginalHash, string? HybridHash, string? ModsTxtHash);
    private sealed record InstallState(string GameRoot, string BackupRoot);
}

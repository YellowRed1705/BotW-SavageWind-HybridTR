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
    [STAThread]
    private static void Main(string[] args)
    {
        // DPI awareness is configured once through ApplicationHighDpiMode in the project file.
        ApplicationConfiguration.Initialize();
        bool postUpdate = args.Any(x => string.Equals(x, "--post-update", StringComparison.OrdinalIgnoreCase));
        Application.Run(new MainForm(postUpdate));
    }
}

internal enum UiLanguage { Turkish, English }
internal enum InstallMode { Standalone, SwmmExport }

internal sealed class MainForm : Form
{
    private readonly TextBox _gamePath = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly TextBox _exportPath = new() { ReadOnly = true, Dock = DockStyle.Fill };
    private readonly RadioButton _standalone = new() { Text = "SavageWind'e kur", Checked = true, AutoSize = true };
    private readonly RadioButton _swmm = new() { Text = "SWMM+ / UKMM için dışa aktar", AutoSize = true };
    private readonly ComboBox _launcherLanguage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 180 };
    private readonly ComboBox _uiLanguage = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
    private readonly Label _status = new() { AutoSize = true, Text = "SavageWind klasörünü seçin veya otomatik arayın." };
    private readonly ProgressBar _progress = new() { Dock = DockStyle.Fill, Height = 8, Style = ProgressBarStyle.Continuous };
    private readonly Button _installButton = new() { Text = "Kurulumu Başlat", Enabled = false, Width = 160, Height = 42 };
    private readonly Button _restoreButton = new() { Text = "Geri Al / Kaldır", Width = 160, Height = 42 };
    private readonly Button _launchButton = new() { Text = "Oyunu Başlat", Enabled = false, Width = 130, Height = 42 };
    private readonly Button _updateButton = new() { Text = "Güncellemeleri kontrol et", Width = 170, Height = 42 };
    private readonly Button _detectButton = new() { Text = "Oyunu Bul", Width = 120, Height = 34 };
    private readonly Button _browseGameButton = new() { Text = "Gözat", Width = 90, Height = 34 };
    private readonly Button _browseExportButton = new() { Text = "Klasör Seç", Width = 105, Height = 34 };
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
        ClientSize = new Size(1120, 820);
        MinimumSize = new Size(640, 480);
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.FromArgb(10, 17, 15);
        ForeColor = Color.FromArgb(235, 241, 235);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        BuildUi();
        _uiLanguage.Items.AddRange(new object[] { "Türkçe", "English" });
        _uiLanguage.SelectedIndex = 0;
        _uiLanguage.SelectedIndexChanged += (_, _) =>
        {
            _language = _uiLanguage.SelectedIndex == 1 ? UiLanguage.English : UiLanguage.Turkish;
            ApplyUiLanguage();
            SavePreferences();
        };
        _launcherLanguage.Items.AddRange(new object[] { "Türkçe", "English (varsayılan)" });
        _launcherLanguage.SelectedIndex = 0;
        _launcherLanguage.SelectedIndexChanged += (_, _) => SavePreferences();
        _standalone.CheckedChanged += (_, _) => { UpdateModeControls(); SavePreferences(); };
        _detectButton.Click += async (_, _) => await DetectGameAsync();
        _browseGameButton.Click += (_, _) => BrowseGame();
        _browseExportButton.Click += (_, _) => BrowseExport();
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
        // Modern, content-first layout. No fixed-height page rows: the content
        // determines each section's height, and the page scrolls vertically
        // when Windows text/DPI scaling or a smaller window needs more room.
        StyleInput(_gamePath);
        StyleInput(_exportPath);
        StyleInput(_log);
        StyleCombo(_launcherLanguage);
        StyleCombo(_uiLanguage);

        _standalone.AutoSize = true;
        _swmm.AutoSize = true;
        _standalone.ForeColor = ForeColor;
        _swmm.ForeColor = ForeColor;
        _standalone.Font = Font;
        _swmm.Font = Font;
        _status.AutoSize = true;
        _status.ForeColor = Color.FromArgb(196, 211, 201);
        _status.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        _log.Font = new Font("Cascadia Mono", 9.5F, FontStyle.Regular, GraphicsUnit.Point);
        _log.WordWrap = true;
        _log.Height = 230;
        _log.MinimumSize = new Size(0, 180);
        _log.Dock = DockStyle.Top;
        _log.Margin = new Padding(0, 6, 0, 0);

        _gameHint.AutoSize = true;
        _gameHint.ForeColor = Color.FromArgb(157, 178, 164);
        _gameHint.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        _gameHint.Margin = new Padding(2, 6, 2, 0);
        _launcherDescription.AutoSize = true;
        _launcherDescription.ForeColor = Color.FromArgb(157, 178, 164);
        _launcherDescription.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        _launcherDescription.Margin = new Padding(2, 6, 2, 0);
        _launcherLabel.AutoSize = true;
        _appLabel.AutoSize = true;
        _launcherLabel.ForeColor = Color.FromArgb(211, 222, 214);
        _appLabel.ForeColor = Color.FromArgb(211, 222, 214);
        _versionLabel.AutoSize = true;
        _versionLabel.Dock = DockStyle.None;
        _versionLabel.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        _versionLabel.ForeColor = Color.FromArgb(174, 191, 179);

        var viewport = new Panel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            BackColor = BackColor,
            Padding = new Padding(18, 16, 18, 16),
            Margin = new Padding(0)
        };
        Controls.Add(viewport);

        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 7,
            BackColor = BackColor,
            Padding = new Padding(0),
            Margin = new Padding(0),
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize
        };
        page.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 7; i++) page.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        viewport.Controls.Add(page);

        // Header / brand area
        var header = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 2,
            BackColor = Color.FromArgb(20, 39, 31),
            Padding = new Padding(18, 14, 18, 14),
            Margin = new Padding(0, 0, 0, 12)
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var name = new Label
        {
            Text = "BotW-SavageWind-HybridTR",
            Font = new Font("Segoe UI Semibold", 21F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = Color.FromArgb(238, 220, 164),
            AutoSize = true,
            Margin = new Padding(0, 0, 12, 3)
        };
        var versionBadge = new Label
        {
            Text = "BETA",
            AutoSize = true,
            BackColor = Color.FromArgb(45, 75, 57),
            ForeColor = Color.FromArgb(225, 235, 221),
            Font = new Font("Segoe UI Semibold", 8.5F, FontStyle.Bold, GraphicsUnit.Point),
            Padding = new Padding(10, 5, 10, 5),
            Margin = new Padding(8, 4, 0, 0),
            Anchor = AnchorStyles.Top | AnchorStyles.Right
        };
        var sub = new Label
        {
            Text = "The Legend of Zelda: Breath of the Wild – Savage Wind Hybrid Türkçe Yama",
            ForeColor = Color.FromArgb(183, 201, 188),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point),
            AutoSize = true,
            Margin = new Padding(1, 1, 0, 0)
        };
        header.Controls.Add(name, 0, 0);
        header.Controls.Add(versionBadge, 1, 0);
        header.Controls.Add(sub, 0, 1);
        header.SetColumnSpan(sub, 2);
        page.Controls.Add(header, 0, 0);

        // Game folder
        var game = Card("OYUN KLASÖRÜ");
        var gameGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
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
        _gamePath.MinimumSize = new Size(0, 36);
        _gamePath.Margin = new Padding(0, 3, 8, 3);
        _gamePath.Dock = DockStyle.Fill;
        ConfigureActionButton(_browseGameButton, minimumWidth: 92);
        ConfigureActionButton(_detectButton, minimumWidth: 116);
        _gameHint.Text = "savagewind.exe ve extracted\\romfs\\Pack\\Bootup_EUen.pack aranır.";
        _gameHint.MaximumSize = new Size(1050, 0);
        gameGrid.Controls.Add(_gamePath, 0, 0);
        gameGrid.Controls.Add(_browseGameButton, 1, 0);
        gameGrid.Controls.Add(_detectButton, 2, 0);
        gameGrid.Controls.Add(_gameHint, 0, 1);
        gameGrid.SetColumnSpan(_gameHint, 3);
        game.Body.Controls.Add(gameGrid, 0, 0);
        page.Controls.Add(game, 0, 1);

        // Installation mode and export target
        var mode = Card("KURULUM TÜRÜ");
        var modeGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            Margin = new Padding(0),
            Padding = new Padding(0),
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize
        };
        modeGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (int i = 0; i < 4; i++) modeGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _standalone.Margin = new Padding(0, 2, 0, 5);
        _swmm.Margin = new Padding(0, 2, 0, 8);
        var exportRow = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        exportRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        exportRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        exportRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _exportPath.MinimumSize = new Size(0, 36);
        _exportPath.Margin = new Padding(0, 3, 8, 3);
        _exportPath.Dock = DockStyle.Fill;
        ConfigureActionButton(_browseExportButton, minimumWidth: 116);
        exportRow.Controls.Add(_exportPath, 0, 0);
        exportRow.Controls.Add(_browseExportButton, 1, 0);
        _launcherDescription.MaximumSize = new Size(1050, 0);
        modeGrid.Controls.Add(_standalone, 0, 0);
        modeGrid.Controls.Add(_swmm, 0, 1);
        modeGrid.Controls.Add(exportRow, 0, 2);
        modeGrid.Controls.Add(_launcherDescription, 0, 3);
        mode.Body.Controls.Add(modeGrid, 0, 0);
        page.Controls.Add(mode, 0, 2);

        // Preferences: two equal responsive columns, labels above their inputs
        var settings = Card("TERCİHLER");
        var settingsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        settingsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
        settingsGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        var launcherPref = PreferenceItem(_launcherLabel, _launcherLanguage, "SavageWind arayüzü");
        var appPref = PreferenceItem(_appLabel, _uiLanguage, "Uygulama dili");
        launcherPref.Margin = new Padding(0, 0, 12, 0);
        appPref.Margin = new Padding(12, 0, 0, 0);
        settingsGrid.Controls.Add(launcherPref, 0, 0);
        settingsGrid.Controls.Add(appPref, 1, 0);
        settings.Body.Controls.Add(settingsGrid, 0, 0);
        page.Controls.Add(settings, 0, 3);

        // Main actions wrap naturally rather than being clipped horizontally.
        var actions = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            AutoScroll = false,
            Padding = new Padding(0),
            Margin = new Padding(0, 0, 0, 12),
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
        page.Controls.Add(actions, 0, 4);

        // Activity panel stays readable and gets a stable, content-driven height.
        var logCard = Card("İŞLEM DURUMU");
        var logGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        logGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        logGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        logGrid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        logGrid.Controls.Add(_status, 0, 0);
        logGrid.Controls.Add(_log, 0, 1);
        logCard.Body.Controls.Add(logGrid, 0, 0);
        page.Controls.Add(logCard, 0, 5);

        // Footer
        var footer = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 10, 0, 0),
            Padding = new Padding(0)
        };
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        footer.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        footer.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _progress.MinimumSize = new Size(0, 12);
        _progress.Margin = new Padding(0, 6, 12, 4);
        _progress.Dock = DockStyle.Fill;
        footer.Controls.Add(_progress, 0, 0);
        _versionLabel.Text = "Beta v" + AppBuildInfo.CurrentVersion + " · Çevrimdışı kurulum";
        _versionLabel.Margin = new Padding(4, 2, 0, 0);
        footer.Controls.Add(_versionLabel, 1, 0);
        page.Controls.Add(footer, 0, 6);

        // Keep wrapped helper text within the visible page width. Only the
        // vertical scrollbar is used; this avoids the previous bottom bar.
        void UpdateResponsiveWidths(object? sender, EventArgs e)
        {
            int available = Math.Max(320, viewport.ClientSize.Width - viewport.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 8);
            page.Width = available;
            int textWidth = Math.Max(280, available - page.Padding.Horizontal - 40);
            _gameHint.MaximumSize = new Size(textWidth, 0);
            _launcherDescription.MaximumSize = new Size(textWidth, 0);
            name.MaximumSize = new Size(Math.Max(260, textWidth - 74), 0);
            sub.MaximumSize = new Size(Math.Max(260, textWidth - 8), 0);
            page.PerformLayout();
        }
        viewport.ClientSizeChanged += UpdateResponsiveWidths;
        Shown += (_, _) => UpdateResponsiveWidths(this, EventArgs.Empty);
        UpdateResponsiveWidths(this, EventArgs.Empty);
    }

    private static TableLayoutPanel PreferenceItem(Label label, ComboBox combo, string caption)
    {
        label.Text = caption;
        label.AutoSize = true;
        label.ForeColor = Color.FromArgb(196, 212, 201);
        label.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        label.Margin = new Padding(0, 0, 0, 6);
        combo.Dock = DockStyle.Fill;
        combo.MinimumSize = new Size(0, 36);
        combo.Margin = new Padding(0);
        var item = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 2,
            Margin = new Padding(0),
            Padding = new Padding(0)
        };
        item.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        item.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        item.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        item.Controls.Add(label, 0, 0);
        item.Controls.Add(combo, 0, 1);
        return item;
    }

    private static void StyleInput(TextBox input)
    {
        input.BorderStyle = BorderStyle.FixedSingle;
        input.BackColor = Color.FromArgb(11, 22, 19);
        input.ForeColor = Color.FromArgb(232, 239, 232);
        input.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        input.Margin = new Padding(0);
        input.WordWrap = true;
        input.ShortcutsEnabled = true;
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
        combo.BackColor = Color.FromArgb(11, 22, 19);
        combo.ForeColor = Color.FromArgb(232, 239, 232);
        combo.Font = new Font("Segoe UI", 10F, FontStyle.Regular, GraphicsUnit.Point);
        combo.Margin = new Padding(0);
        combo.IntegralHeight = true;
        combo.MaxDropDownItems = 12;
    }

    private static void ConfigureActionButton(Button button, int minimumWidth)
    {
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(minimumWidth, 40);
        button.Padding = new Padding(12, 7, 12, 7);
        button.Margin = new Padding(3, 2, 3, 2);
        button.Anchor = AnchorStyles.Left;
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
                    _standalone.Checked = pref.Standalone;
                    if (!string.IsNullOrWhiteSpace(pref.LastExportPath)) _exportPath.Text = pref.LastExportPath;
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
            var pref = new AppPreferences(_selectedExe, _exportPath.Text, _uiLanguage.SelectedIndex, _launcherLanguage.SelectedIndex, _standalone.Checked);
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
                Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point),
                ForeColor = Color.FromArgb(222, 194, 119),
                Margin = new Padding(0, 0, 0, 11)
            };
            Body = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 1,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0),
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
                BackColor = Color.Transparent
            };
            Body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            Body.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            Controls.Add(Heading, 0, 0);
            Controls.Add(Body, 0, 1);
        }
    }

    private void StyleButton(Button button, bool primary)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = primary ? Color.FromArgb(191, 162, 92) : Color.FromArgb(66, 96, 77);
        button.BackColor = primary ? Color.FromArgb(108, 132, 78) : Color.FromArgb(31, 52, 43);
        button.ForeColor = Color.FromArgb(245, 247, 241);
        button.Font = new Font("Segoe UI Semibold", 9.5F, FontStyle.Bold, GraphicsUnit.Point);
        button.Cursor = Cursors.Hand;
        button.AutoSize = true;
        button.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        button.MinimumSize = new Size(126, 42);
        button.Margin = new Padding(0, 2, 8, 2);
        button.Padding = new Padding(14, 8, 14, 8);
    }

    private void ApplyUiLanguage()
    {
        bool tr = _language == UiLanguage.Turkish;
        _standalone.Text = tr ? "SavageWind'e kur" : "Install into SavageWind";
        _swmm.Text = tr ? "SWMM+ / UKMM için dışa aktar" : "Export for SWMM+ / UKMM";
        _detectButton.Text = tr ? "Oyunu Bul" : "Find Game";
        _browseGameButton.Text = tr ? "Gözat" : "Browse";
        _browseExportButton.Text = tr ? "Klasör Seç" : "Choose Folder";
        _installButton.Text = tr ? "Kurulumu Başlat" : "Install";
        _restoreButton.Text = tr ? "Geri Al / Kaldır" : "Restore / Uninstall";
        _launchButton.Text = tr ? "Oyunu Başlat" : "Launch Game";
        _updateButton.Text = _availableRelease is null
            ? (tr ? "Güncellemeleri kontrol et" : "Check for updates")
            : (tr ? "Güncelle" : "Update");
        _launcherDescription.Text = tr ? "Bu seçim SavageWind menü dilini değiştirir; BOTW mod dilinden bağımsızdır." : "This changes the SavageWind UI language, separately from BOTW mod language.";
        _gameHint.Text = tr ? "savagewind.exe ve extracted\\romfs\\Pack\\Bootup_EUen.pack aranır." : "Looks for savagewind.exe and extracted\\romfs\\Pack\\Bootup_EUen.pack.";
        _launcherLabel.Text = tr ? "SavageWind arayüzü" : "SavageWind UI";
        _appLabel.Text = tr ? "Uygulama" : "App";
        int launcherChoice = Math.Clamp(_launcherLanguage.SelectedIndex, 0, 1);
        _launcherLanguage.Items.Clear(); _launcherLanguage.Items.AddRange(tr ? new object[] { "Türkçe", "İngilizce (varsayılan)" } : new object[] { "Turkish", "English (default)" });
        _launcherLanguage.SelectedIndex = launcherChoice;
        _versionLabel.Text = tr ? "Beta v" + AppBuildInfo.CurrentVersion + " · Çevrimdışı kurulum" : "Beta v" + AppBuildInfo.CurrentVersion + " · Offline installation";
        var headers = tr
            ? new Dictionary<string, string> { ["OYUN KLASÖRÜ"] = "OYUN KLASÖRÜ", ["KURULUM TÜRÜ"] = "KURULUM TÜRÜ", ["TERCİHLER"] = "TERCİHLER", ["İŞLEM DURUMU"] = "İŞLEM DURUMU" }
            : new Dictionary<string, string> { ["OYUN KLASÖRÜ"] = "GAME FOLDER", ["KURULUM TÜRÜ"] = "INSTALL MODE", ["TERCİHLER"] = "PREFERENCES", ["İŞLEM DURUMU"] = "STATUS" };
        foreach (var pair in headers) if (_sectionHeaders.TryGetValue(pair.Key, out var label)) label.Text = pair.Value;
        if (!_busy) _status.Text = tr ? "SavageWind klasörünü seçin veya otomatik arayın." : "Select or detect your SavageWind folder.";
    }

    private void UpdateModeControls()
    {
        bool standalone = _standalone.Checked;
        _exportPath.Enabled = !standalone; _browseExportButton.Enabled = !standalone;
        // Both deployment modes need the user's local game packs to build the hybrid overlay.
        _gamePath.Enabled = true; _browseGameButton.Enabled = true; _detectButton.Enabled = true;
        _launcherLanguage.Enabled = standalone;
        if (!standalone && string.IsNullOrWhiteSpace(_exportPath.Text)) _exportPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "SWMMPlus-Import");
        RefreshInstallAvailability();
    }

    private void RefreshInstallAvailability()
    {
        _installButton.Enabled = !_busy && _selectedExe is not null && (_standalone.Checked || !string.IsNullOrWhiteSpace(_exportPath.Text));
    }

    private async Task DetectGameAsync()
    {
        SetBusy(true, "Bilinen SavageWind konumları aranıyor...");
        try
        {
            var found = await Task.Run(GameLocator.FindCandidates);
            if (found.Count == 0)
            {
                Log("Otomatik tespit bulunamadı. savagewind.exe dosyasını Gözat ile seçebilirsiniz.");
                SetStatus("Oyun bulunamadı; manuel seçim yapabilirsiniz.");
            }
            else if (found.Count == 1)
            {
                SetGame(found[0]);
                Log("Oyun bulundu: " + found[0]);
            }
            else
            {
                using var dialog = new Form { Text = "SavageWind kurulumu seçin", Width = 650, Height = 360, StartPosition = FormStartPosition.CenterParent, BackColor = BackColor, ForeColor = ForeColor };
                var list = new ListBox { Dock = DockStyle.Fill, BackColor = Color.FromArgb(24, 37, 32), ForeColor = ForeColor };
                foreach (var item in found) list.Items.Add(item);
                list.SelectedIndex = 0;
                var ok = new Button { Text = "Seç", DialogResult = DialogResult.OK, Dock = DockStyle.Right, Width = 110 };
                var bottom = new Panel { Dock = DockStyle.Bottom, Height = 45 }; bottom.Controls.Add(ok);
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

    private void BrowseExport()
    {
        using var dialog = new FolderBrowserDialog { Description = "SWMM+ / UKMM dışa aktarım klasörünü seçin", UseDescriptionForTitle = true, ShowNewFolderButton = true };
        if (Directory.Exists(_exportPath.Text)) dialog.SelectedPath = _exportPath.Text;
        if (dialog.ShowDialog(this) == DialogResult.OK) { _exportPath.Text = Path.Combine(dialog.SelectedPath, "SWMMPlus-Import"); SavePreferences(); }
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
        InstallMode mode = _standalone.Checked ? InstallMode.Standalone : InstallMode.SwmmExport;
        string? target = _selectedExe;
        if (string.IsNullOrWhiteSpace(target)) { MessageBox.Show(this, "Önce SavageWind oyun klasörünü seçin."); return; }
        if (!GameLocator.Validate(target, out var reason))
        {
            MessageBox.Show(this, reason, "Kurulum doğrulanamadı", MessageBoxButtons.OK, MessageBoxIcon.Warning); return;
        }
        if (mode == InstallMode.SwmmExport && string.IsNullOrWhiteSpace(_exportPath.Text)) return;
        string summary = mode == InstallMode.Standalone
            ? "Orijinal Türkçe mod ve Hibrit mod kurulacak. Mevcut iki mod klasörü ve mods.txt yedeklenecek."
            : "İki bağımsız mod klasörü SWMM+ / UKMM için dışa aktarılacak. Oyun klasörüne ve SavageWind ayarlarına dokunulmayacak.";
        if (MessageBox.Show(this, summary + "\n\nDevam edilsin mi?", "Kurulum özeti", MessageBoxButtons.YesNo, MessageBoxIcon.Information) != DialogResult.Yes) return;
        SetBusy(true, "Kaynaklar doğrulanıyor ve hibrit paketler hazırlanıyor...");
        _progress.Value = 5;
        try
        {
            var result = await Task.Run(() => InstallerEngine.Install(target, mode, _launcherLanguage.SelectedIndex == 0, _exportPath.Text, p => BeginInvoke(new Action(() => _progress.Value = Math.Clamp(p, 0, 100))), m => BeginInvoke(new Action(() => Log(m)))));
            _progress.Value = 100;
            Log(result.Message);
            if (result.Success && mode == InstallMode.Standalone)
            {
                try { CreateStartMenuShortcut(); Log("Başlat Menüsü kısayolu oluşturuldu."); }
                catch (Exception shortcutError) { Log("Başlat Menüsü kısayolu oluşturulamadı: " + shortcutError.Message); }
            }
            SetStatus(result.Success ? "İşlem tamamlandı." : "İşlem tamamlanamadı.");
            MessageBox.Show(this, result.Message, result.Success ? "Tamamlandı" : "Hata", MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
        catch (Exception ex)
        {
            Log(ex.ToString()); SetStatus("Kurulum başarısız.");
            MessageBox.Show(this, ex.Message, "Kurulum hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally { SetBusy(false); }
    }

    private async Task RestoreAsync()
    {
        if (_busy) return;
        if (MessageBox.Show(this, "Son kurulum geri alınacak. Önceki mod klasörleri geri yüklenecek; mevcut kurulum kopyası yedekte tutulacak. Devam edilsin mi?", "Geri alma", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        SetBusy(true, "Önceki kurulum geri yükleniyor...");
        try
        {
            var result = await Task.Run(InstallerEngine.RestoreLast);
            Log(result.Message); SetStatus(result.Success ? "Geri alma tamamlandı." : "Geri alma tamamlanamadı.");
            MessageBox.Show(this, result.Message, result.Success ? "Geri alma" : "Hata", MessageBoxButtons.OK, result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
        }
        catch (Exception ex) { Log(ex.ToString()); MessageBox.Show(this, ex.Message, "Geri alma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error); }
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

        bool shouldRebuild = _standalone.Checked
            ? InstallerEngine.HasExistingStandaloneInstall(_selectedExe)
            : InstallerEngine.HasExistingSwmmExport(_exportPath.Text);
        if (!shouldRebuild)
        {
            SetStatus(_language == UiLanguage.Turkish ? "Uygulama güncellendi." : "App updated.");
            Log("Mevcut bir yama kurulumu bulunmadı; oyun dosyalarına dokunulmadı.");
            return;
        }

        SetBusy(true, _language == UiLanguage.Turkish ? "Kurulu Türkçe yama güncelleniyor..." : "Updating installed translation...");
        try
        {
            var mode = _standalone.Checked ? InstallMode.Standalone : InstallMode.SwmmExport;
            var result = await Task.Run(() => InstallerEngine.Install(
                _selectedExe, mode, _launcherLanguage.SelectedIndex == 0, _exportPath.Text,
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
        _detectButton.Enabled = !busy; _browseGameButton.Enabled = !busy; _browseExportButton.Enabled = !busy;
        _restoreButton.Enabled = !busy;
        _launchButton.Enabled = !busy && _selectedExe is not null;
        _updateButton.Enabled = !busy && !_updateCheckInProgress;
        if (status is not null) SetStatus(status);
        RefreshInstallAvailability();
        if (!busy) _progress.Value = 0;
    }
    private void SetStatus(string text) => _status.Text = text;
    private void Log(string text)
    {
        if (InvokeRequired) { BeginInvoke(new Action(() => Log(text))); return; }
        _log.AppendText($"[{DateTime.Now:HH:mm:ss}] {text}{Environment.NewLine}");
    }
}

internal sealed record OperationResult(bool Success, string Message);
internal sealed record AppPreferences(string? LastGameExe, string? LastExportPath, int UiLanguage, int LauncherLanguage, bool Standalone);

internal static class GameLocator
{
    public static bool Validate(string exePath, out string reason)
    {
        reason = string.Empty;
        try
        {
            if (!File.Exists(exePath) || !string.Equals(Path.GetFileName(exePath), "savagewind.exe", StringComparison.OrdinalIgnoreCase))
            { reason = "Seçilen dosya savagewind.exe değil veya bulunamadı."; return false; }
            if ((File.GetAttributes(exePath) & FileAttributes.ReparsePoint) != 0) { reason = "savagewind.exe bir bağlantı noktası; güvenlik için kullanılmadı."; return false; }
            string root = Path.GetDirectoryName(Path.GetFullPath(exePath))!;
            string eu = Path.Combine(root, "extracted", "romfs", "Pack", "Bootup_EUen.pack");
            if (!File.Exists(eu)) { reason = "Bu SavageWind klasöründe extracted\\romfs\\Pack\\Bootup_EUen.pack bulunamadı. Önce SavageWind içinden oyun dosyalarını çıkartın."; return false; }
            var fi = new FileInfo(eu);
            if (fi.Length < 100_000) { reason = "Bootup_EUen.pack dosyası beklenenden küçük; oyun dosyası doğrulanamadı."; return false; }
            string rstb = Path.Combine(root, "extracted", "romfs", "System", "Resource", "ResourceSizeTable.product.srsizetable");
            if (!File.Exists(rstb) || new FileInfo(rstb).Length < 100) { reason = "ResourceSizeTable.product.srsizetable bulunamadı. SavageWind içinden oyun dosyalarını yeniden çıkartın."; return false; }
            return true;
        }
        catch (Exception ex) { reason = "Klasör doğrulanamadı: " + ex.Message; return false; }
    }

    public static List<string> FindCandidates()
    {
        var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        void Add(string path)
        {
            string exe = Path.Combine(path, "savagewind.exe");
            if (Validate(exe, out _)) candidates.Add(Path.GetFullPath(exe));
        }
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
        var likely = new[]
        {
            Path.Combine(local, "Programs", "Savage Wind Recomp"), Path.Combine(local, "SavageWind"),
            Path.Combine(roaming, "SavageWind"), Path.Combine(pf, "Savage Wind Recomp"),
            Path.Combine(pf86, "Savage Wind Recomp"), Path.Combine(pf86, "Steam", "steamapps", "common", "Savage Wind Recomp"),
            Path.Combine(pf, "Steam", "steamapps", "common", "Savage Wind Recomp")
        };
        foreach (string p in likely) if (Directory.Exists(p)) Add(p);
        foreach (string drive in Environment.GetLogicalDrives())
        {
            foreach (string library in new[] { Path.Combine(drive, "SteamLibrary", "steamapps", "common", "Savage Wind Recomp"), Path.Combine(drive, "Games", "Savage Wind Recomp"), Path.Combine(drive, "Savage Wind Recomp") })
                if (Directory.Exists(library)) Add(library);
        }
        return candidates.OrderBy(x => x, StringComparer.OrdinalIgnoreCase).ToList();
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
            string statePath = StatePath();
            if (!File.Exists(statePath)) return false;
            var state = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(statePath), JsonOptions);
            string root = Path.GetDirectoryName(Path.GetFullPath(gameExe))!;
            return state is not null && string.Equals(Path.GetFullPath(state.GameRoot), root, StringComparison.OrdinalIgnoreCase)
                && Directory.Exists(state.BackupRoot)
                && Directory.Exists(Path.Combine(root, "mods", OriginalMod))
                && Directory.Exists(Path.Combine(root, "mods", HybridMod));
        }
        catch { return false; }
    }

    public static bool HasExistingSwmmExport(string exportPath)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(exportPath)) return false;
            return File.Exists(Path.Combine(Path.GetFullPath(exportPath), Product, "EXPORT-INFO.json"));
        }
        catch { return false; }
    }

    public static OperationResult Install(string target, InstallMode mode, bool launcherTurkish, string exportPath, Action<int> progress, Action<string> log)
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
            string deployRoot;
            if (mode == InstallMode.Standalone)
            {
                deployRoot = targetRoot;
            }
            else
            {
                string exportRoot = Path.GetFullPath(exportPath);
                if (exportRoot.StartsWith(targetRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || string.Equals(exportRoot, targetRoot, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("SWMM+ dışa aktarım klasörü oyun klasörünün dışında olmalı.");
                Directory.CreateDirectory(exportRoot);
                deployRoot = exportRoot;
            }
            sameVolumeStage = Path.Combine(deployRoot, "." + Product + "-stage-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(sameVolumeStage);
            string deployOriginal = Path.Combine(sameVolumeStage, OriginalMod);
            string deployHybrid = Path.Combine(sameVolumeStage, HybridMod);
            CopyDirectory(stageOriginal, deployOriginal);
            CopyDirectory(stageHybrid, deployHybrid);

            if (mode == InstallMode.Standalone)
            {
                string modsDir = Path.Combine(targetRoot, "mods");
                AssertNoReparse(modsDir, targetRoot);
                Directory.CreateDirectory(modsDir);
                string modsTxt = Path.Combine(targetRoot, "mods.txt");
                AssertNoReparseIfExists(modsTxt);
                string backupRoot = CreateBackup(targetRoot, modsTxt, launcherTurkish, log);
                string statePath = StatePath();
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
                    if (previousStateExisted && File.Exists(previousStateBackup)) File.Copy(previousStateBackup, statePath, true);
                    else if (File.Exists(statePath)) File.Delete(statePath);
                    throw;
                }
                progress(100);
                return new OperationResult(true, "İki Türkçe mod kuruldu. Hibrit mod öncelikli, orijinal Türkçe mod yedek katman olarak hazır.\n\nYedek: " + backupRoot);
            }
            else
            {
                string exportRoot = Path.GetFullPath(exportPath);
                ExportSwmmMods(exportRoot, deployOriginal, deployHybrid, log);
                progress(100);
                return new OperationResult(true, "İki bağımsız mod SWMM+ / UKMM için dışa aktarıldı. İki mod klasörünü mod yöneticisine ayrı ayrı içe aktarın; Hybrid modun Bootup dosyalarında daha yüksek öncelikte olduğundan emin olun.\n\nDışa aktarım: " + exportRoot);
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

    public static OperationResult RestoreLast()
    {
        string statePath = StatePath();
        if (!File.Exists(statePath)) return new OperationResult(false, "Geri alınacak bir kurulum kaydı bulunamadı.");
        var state = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(statePath), JsonOptions) ?? throw new InvalidDataException("Kurulum kaydı okunamadı.");
        if (!GameLocator.Validate(Path.Combine(state.GameRoot, "savagewind.exe"), out _)) return new OperationResult(false, "Kayıtlı SavageWind kurulumu doğrulanamadı; hiçbir dosya değiştirilmedi.");
        string expectedBackupBase = Path.GetFullPath(Path.Combine(state.GameRoot, "backups", Product)) + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(state.BackupRoot).StartsWith(expectedBackupBase, StringComparison.OrdinalIgnoreCase) || !Directory.Exists(state.BackupRoot)) return new OperationResult(false, "Yedek yolu güvenli değil veya bulunamadı; hiçbir dosya değiştirilmedi.");
        if ((File.GetAttributes(state.BackupRoot) & FileAttributes.ReparsePoint) != 0) return new OperationResult(false, "Yedek klasörü bağlantı noktası; hiçbir dosya değiştirilmedi.");
        var manifest = JsonSerializer.Deserialize<BackupManifest>(File.ReadAllText(Path.Combine(state.BackupRoot, "backup-manifest.json")), JsonOptions) ?? throw new InvalidDataException("Yedek manifesti okunamadı.");
        string previousStateBackupPath = Path.Combine(state.BackupRoot, "install-state.previous.json");
        InstallState? previousInstallState = null;
        if (File.Exists(previousStateBackupPath))
        {
            previousInstallState = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(previousStateBackupPath), JsonOptions)
                ?? throw new InvalidDataException("Önceki kurulum kaydı okunamadı; hiçbir dosya değiştirilmedi.");
            string previousBackupRoot = Path.GetFullPath(previousInstallState.BackupRoot);
            if (!string.Equals(Path.GetFullPath(previousInstallState.GameRoot), Path.GetFullPath(state.GameRoot), StringComparison.OrdinalIgnoreCase)
                || !previousBackupRoot.StartsWith(expectedBackupBase, StringComparison.OrdinalIgnoreCase)
                || !Directory.Exists(previousBackupRoot)
                || !File.Exists(Path.Combine(previousBackupRoot, "backup-manifest.json")))
                throw new InvalidDataException("Önceki kurulum kaydı güvenli biçimde doğrulanamadı; hiçbir dosya değiştirilmedi.");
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
        bool hadModsTxtBeforeRestore = File.Exists(modsTxtPath);
        if (hadModsTxtBeforeRestore)
        {
            modsTxtRollback = Path.Combine(state.BackupRoot, "mods.txt-before-restore-" + Guid.NewGuid().ToString("N"));
            File.Copy(modsTxtPath, modsTxtRollback, true);
        }
        string preservedRoot = Path.Combine(state.BackupRoot, "Current-Before-Restore-" + Guid.NewGuid().ToString("N"));
        string failedRoot = Path.Combine(state.BackupRoot, "Failed-Restore-" + Guid.NewGuid().ToString("N"));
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
            RestorePreviousModLines(modsTxtPath, manifest);
            RestoreLauncherLanguage(manifest);
            // Keep the previous install record when this was an update/reinstall,
            // so the user can roll back one installation generation at a time.
            if (previousInstallState is not null)
                File.Copy(previousStateBackupPath, statePath, true);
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
            if (modsTxtRollback is not null && File.Exists(modsTxtRollback)) File.Copy(modsTxtRollback, modsTxtPath, true);
            else if (!hadModsTxtBeforeRestore && File.Exists(modsTxtPath)) File.Delete(modsTxtPath);
            try { RestoreLauncherLanguage(manifest); } catch { }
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
        foreach (var row in ReadCsv(File.ReadAllText(treePath, Encoding.UTF8)).Skip(1))
        {
            if (row.Count < 4) continue;
            string relative = row[0].Replace('/', Path.DirectorySeparatorChar);
            if (relative.Contains("..") || Path.IsPathRooted(relative)) throw new InvalidDataException("Orijinal kaynak manifestinde geçersiz yol.");
            string file = Path.GetFullPath(Path.Combine(sourceText, relative));
            if (!file.StartsWith(Path.GetFullPath(sourceText) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Orijinal kaynak yolu kök dışına çıkıyor.");
            if (!File.Exists(file)) throw new FileNotFoundException("Orijinal Türkçe kaynak dosyası eksik: " + relative);
            var info = new FileInfo(file);
            if (info.Length != long.Parse(row[1])) throw new InvalidDataException("Orijinal kaynak boyutu uyuşmuyor: " + relative);
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))).ToLowerInvariant();
            if (!hash.Equals(row[2], StringComparison.OrdinalIgnoreCase) || row[3] != commit) throw new InvalidDataException("Orijinal kaynak hash/commit uyuşmuyor: " + relative);
            using var json = JsonDocument.Parse(File.ReadAllText(file, Encoding.UTF8));
            if (!json.RootElement.TryGetProperty("entries", out var entries) || entries.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Orijinal JSON entries yapısı geçersiz: " + relative);
            verified++;
        }
        if (verified != 1060 || Directory.GetFiles(sourceText, "*.json", SearchOption.AllDirectories).Length != 1060)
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
        foreach (var row in ReadCsv(File.ReadAllText(treePath, Encoding.UTF8)).Skip(1))
        {
            if (row.Count < 4) continue;
            string relative = row[0].Replace('/', Path.DirectorySeparatorChar);
            if (relative.Contains("..") || Path.IsPathRooted(relative)) throw new InvalidDataException("Kaynak manifestinde geçersiz yol.");
            string path = Path.GetFullPath(Path.Combine(sourceText, relative));
            if (!path.StartsWith(Path.GetFullPath(sourceText) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("Kaynak yolu kök dışına çıkıyor.");
            if (!File.Exists(path)) throw new FileNotFoundException("Hibrit kaynak dosyası eksik: " + relative);
            var fi = new FileInfo(path);
            if (fi.Length != long.Parse(row[1])) throw new InvalidDataException("Kaynak boyutu uyuşmuyor: " + relative);
            string hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();
            if (!hash.Equals(row[2], StringComparison.OrdinalIgnoreCase) || row[3] != commit) throw new InvalidDataException("Kaynak hash/commit uyuşmuyor: " + relative);
            verified++;
        }
        if (verified != 1060) throw new InvalidDataException($"Hibrit kaynak doğrulaması eksik: {verified}/1060.");
        int actualJson = Directory.GetFiles(sourceText, "*.json", SearchOption.AllDirectories).Length;
        if (actualJson != 1060) throw new InvalidDataException("Kaynak klasöründe manifest dışı veya eksik JSON bulundu.");
        VerifyTask07Patches(sourceText, Path.Combine(metadata, "TASK07-RECORD-PATCH.csv"));
        log("Hibrit çeviri kaynakları doğrulandı: 1.060/1.060.");
    }

    private static void VerifyTask07Patches(string sourceText, string csvPath)
    {
        var rows = ReadCsv(File.ReadAllText(csvPath, Encoding.UTF8)).Skip(1).ToList();
        if (rows.Count != 168) throw new InvalidDataException("Task07 onaylı terim listesi 168 satır değil.");
        foreach (var row in rows)
        {
            if (row.Count < 7) throw new InvalidDataException("Task07 CSV kaydı bozuk.");
            string relative = row[2].Replace('/', Path.DirectorySeparatorChar);
            string label = row[3]; string sourceEn = row[4]; string approvedTr = row[6];
            string file = Path.Combine(sourceText, relative);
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

    private static void ValidateExportedMods(string exportRoot)
    {
        string mods = Path.Combine(exportRoot, Product, "Mods");
        ValidateModFolder(Path.Combine(mods, OriginalMod), false);
        ValidateModFolder(Path.Combine(mods, HybridMod), true);
    }

    private static string CreateBackup(string gameRoot, string modsTxt, bool launcherTurkish, Action<string> log)
    {
        string baseRoot = Path.Combine(gameRoot, "backups", Product);
        AssertNoReparse(baseRoot, gameRoot);
        Directory.CreateDirectory(baseRoot);
        string backup = Path.Combine(baseRoot, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(backup);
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
            File.WriteAllText(temp, string.Join(Environment.NewLine, output) + Environment.NewLine, new UTF8Encoding(false));
            if (File.Exists(modsTxt)) File.Replace(temp, modsTxt, null); else File.Move(temp, modsTxt);
            SetLauncherLanguage(launcherTurkish);
            ValidateInstalledMods(gameRoot);
            log("mods.txt ve kurulu modlar doğrulandı; Hibrit mod birinci öncelikte.");
        }
        catch
        {
            string failedRoot = Path.Combine(backupRoot, "Failed-Install");
            foreach (string name in names.Reverse())
            {
                string live = Path.Combine(mods, name);
                string previous = Path.Combine(liveSnapshot, name);
                if (Directory.Exists(live))
                {
                    string failed = Path.Combine(failedRoot, name);
                    Directory.CreateDirectory(Path.GetDirectoryName(failed)!);
                    if (!Directory.Exists(failed)) Directory.Move(live, failed);
                }
                if (Directory.Exists(previous) && !Directory.Exists(live)) Directory.Move(previous, live);
            }
            string backupModsTxt = Path.Combine(backupRoot, "mods.txt");
            var manifest = JsonSerializer.Deserialize<BackupManifest>(File.ReadAllText(Path.Combine(backupRoot, "backup-manifest.json")), JsonOptions)!;
            if (manifest.ModsTxtExisted && File.Exists(backupModsTxt)) File.Copy(backupModsTxt, modsTxt, true);
            else if (!manifest.ModsTxtExisted && File.Exists(modsTxt)) File.Delete(modsTxt);
            RestoreLauncherLanguage(manifest);
            throw;
        }
    }

    private static void ExportSwmmMods(string exportRoot, string stageOriginal, string stageHybrid, Action<string> log)
    {
        Directory.CreateDirectory(exportRoot);
        AssertNoReparse(exportRoot, Path.GetPathRoot(exportRoot)!);
        string bundleRoot = Path.Combine(exportRoot, Product);
        string mods = Path.Combine(bundleRoot, "Mods");
        string backupRoot = Path.Combine(bundleRoot, "backups", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N"));
        AssertNoReparse(bundleRoot, exportRoot);
        Directory.CreateDirectory(mods);
        AssertNoReparse(mods, bundleRoot);
        var hadOriginal = Directory.Exists(Path.Combine(mods, OriginalMod));
        var hadHybrid = Directory.Exists(Path.Combine(mods, HybridMod));
        string readmePath = Path.Combine(bundleRoot, "README_SWMMPLUS.md");
        string exportInfoPath = Path.Combine(bundleRoot, "EXPORT-INFO.json");
        bool hadReadme = File.Exists(readmePath), hadExportInfo = File.Exists(exportInfoPath);
        if (hadOriginal && (File.GetAttributes(Path.Combine(mods, OriginalMod)) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("SWMM+ önceki orijinal mod klasörü bağlantı noktası.");
        if (hadHybrid && (File.GetAttributes(Path.Combine(mods, HybridMod)) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("SWMM+ önceki hibrit mod klasörü bağlantı noktası.");
        try
        {
            if (hadOriginal || hadHybrid || hadReadme || hadExportInfo) Directory.CreateDirectory(backupRoot);
            if (hadOriginal) Directory.Move(Path.Combine(mods, OriginalMod), Path.Combine(backupRoot, OriginalMod));
            if (hadHybrid) Directory.Move(Path.Combine(mods, HybridMod), Path.Combine(backupRoot, HybridMod));
            if (hadReadme) File.Move(readmePath, Path.Combine(backupRoot, "README_SWMMPLUS.md"));
            if (hadExportInfo) File.Move(exportInfoPath, Path.Combine(backupRoot, "EXPORT-INFO.json"));
            CopyDirectory(stageOriginal, Path.Combine(mods, OriginalMod));
            CopyDirectory(stageHybrid, Path.Combine(mods, HybridMod));
            string readme = "# SWMM+ / UKMM içe aktarma\n\nBu pakette iki ayrı mod klasörü bulunur: `BotW-Turkce-Yama` ve `BotW-Hybrid-Localization`. İkisini de mod yöneticisine ayrı ayrı içe aktarın.\n\nHer iki mod Türkçe fontları kendi içinde taşır. Hibrit modun `romfs/Pack/Bootup_*` dosyaları çakışma durumunda orijinal Türkçe modun üzerinde önceliğe sahip olmalıdır. Diğer modlarınızın sırasını değiştirmeyin. Değişikliklerden sonra mod yöneticisinden Deploy uygulayın.\n";
            File.WriteAllText(Path.Combine(bundleRoot, "README_SWMMPLUS.md"), readme, new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(bundleRoot, "EXPORT-INFO.json"), JsonSerializer.Serialize(new { product = Product, version = AppBuildInfo.CurrentVersion, exportedUtc = DateTime.UtcNow, mods = new[] { OriginalMod, HybridMod }, fontIndependent = true }, JsonOptions), new UTF8Encoding(false));
            ValidateExportedMods(exportRoot);
            log("SWMM+ / UKMM paketi üretildi ve mod dosyaları doğrulandı; oyun klasörüne dokunulmadı.");
        }
        catch
        {
            foreach (string name in new[] { OriginalMod, HybridMod })
            {
                string live = Path.Combine(mods, name); if (Directory.Exists(live)) Directory.Delete(live, true);
                string previous = Path.Combine(backupRoot, name); if (Directory.Exists(previous)) Directory.Move(previous, live);
            }
            if (hadReadme && File.Exists(Path.Combine(backupRoot, "README_SWMMPLUS.md"))) File.Move(Path.Combine(backupRoot, "README_SWMMPLUS.md"), readmePath);
            else if (!hadReadme && File.Exists(readmePath)) File.Delete(readmePath);
            if (hadExportInfo && File.Exists(Path.Combine(backupRoot, "EXPORT-INFO.json"))) File.Move(Path.Combine(backupRoot, "EXPORT-INFO.json"), exportInfoPath);
            else if (!hadExportInfo && File.Exists(exportInfoPath)) File.Delete(exportInfoPath);
            throw;
        }
    }

    private static void RestorePreviousModLines(string modsTxt, BackupManifest manifest)
    {
        var current = File.Exists(modsTxt) ? File.ReadAllLines(modsTxt, Encoding.UTF8).ToList() : new List<string>();
        current.RemoveAll(line => Regex.IsMatch(line, @"^\s*[01]\s+(BotW-Hybrid-Localization|BotW-Turkce-Yama)\s*$", RegexOptions.IgnoreCase));
        // The most reliable source is the full backup kept in the active install record.
        string? backupRoot = JsonSerializer.Deserialize<InstallState>(File.ReadAllText(StatePath()), JsonOptions)?.BackupRoot;
        if (backupRoot is not null && File.Exists(Path.Combine(backupRoot, "mods.txt")))
        {
            var oldLines = File.ReadAllLines(Path.Combine(backupRoot, "mods.txt"), Encoding.UTF8);
            var oldOwned = oldLines.Where(line => Regex.IsMatch(line, @"^\s*[01]\s+(BotW-Hybrid-Localization|BotW-Turkce-Yama)\s*$", RegexOptions.IgnoreCase)).ToList();
            current.InsertRange(0, oldOwned);
        }
        if (current.Count == 0 && !manifest.ModsTxtExisted) { if (File.Exists(modsTxt)) File.Delete(modsTxt); }
        else File.WriteAllText(modsTxt, string.Join(Environment.NewLine, current) + Environment.NewLine, new UTF8Encoding(false));
    }

    private static void SetLauncherLanguage(bool turkish)
    {
        using var key = Registry.CurrentUser.CreateSubKey("Environment", writable: true);
        if (turkish) key.SetValue("SAVAGEWIND_MENU_LANG", "tr", RegistryValueKind.String);
        else key.DeleteValue("SAVAGEWIND_MENU_LANG", false);
        BroadcastEnvironmentChange();
    }

    private static void RestoreLauncherLanguage(BackupManifest manifest)
    {
        using var key = Registry.CurrentUser.CreateSubKey("Environment", writable: true);
        if (manifest.LauncherEnvExisted) key.SetValue("SAVAGEWIND_MENU_LANG", manifest.LauncherEnvValue ?? "", RegistryValueKind.String);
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
        string dir = Path.GetDirectoryName(StatePath())!; Directory.CreateDirectory(dir);
        File.WriteAllText(StatePath(), JsonSerializer.Serialize(new InstallState(gameRoot, backupRoot), JsonOptions), new UTF8Encoding(false));
    }
    private static string StatePath() => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Product, "install-state.json");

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

    private static string DirectoryTreeHash(string root)
    {
        if (!Directory.Exists(root) || (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Klasör normal bir dizin değil: " + root);
        foreach (string dir in Directory.GetDirectories(root, "*", SearchOption.AllDirectories))
            if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Klasörde junction/symlink var: " + dir);
        using var sha = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (string file in Directory.GetFiles(root, "*", SearchOption.AllDirectories).OrderBy(x => Path.GetRelativePath(root, x), StringComparer.OrdinalIgnoreCase))
        {
            if ((File.GetAttributes(file) & FileAttributes.ReparsePoint) != 0) throw new InvalidDataException("Dosya reparse point: " + file);
            string relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            byte[] name = Encoding.UTF8.GetBytes(relative + "\0");
            sha.AppendData(name);
            using var stream = File.OpenRead(file);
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

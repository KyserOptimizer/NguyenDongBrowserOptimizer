using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using NguyenDongBrowserOptimizer.Models;
using NguyenDongBrowserOptimizer.Services;

namespace NguyenDongBrowserOptimizer.ViewModels;

public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly BrowserOptimizerService _service = new();
    private readonly DispatcherTimer _autoTimer;
    private readonly HashSet<string> _wasRunningKeys = new();
    private readonly Dictionary<string, DateTime> _ramGuardCooldowns = new();

    private bool _isBusy;
    private bool _isRefreshingMetrics;
    private bool _isScanningCache;
    private bool _autoRefreshEnabled = true;
    private bool _ramGuardEnabled;
    private int _selectedRamGuardThreshold = 1500;
    private bool _autoCleanOnExitEnabled;
    private bool _hasManualBaseline;
    private MetricSnapshot? _baseline;
    private double _lastFreedCacheBytes;
    private bool _isTaskEnabled;

    private string _statusMessage = "Sẵn sàng. Chọn trình duyệt mục tiêu hoặc Preset rồi bấm tối ưu.";
    private string _selectAllButtonText = "Bỏ chọn tất cả";
    private string _totalProcText = "0";
    private string _totalRamText = "0 MB";
    private string _totalCacheText = "Đang quét...";
    private string _compareBadgeText = "CHƯA CÓ MỐC";
    private string _compareRamText = "Bấm 'Lưu mốc' hoặc tối ưu để đo";
    private string _compareDetailText = "Theo dõi RAM / Tiến trình / Cache đã dọn";
    private string _taskStatusText = "Chưa bật";
    private string _taskButtonText = "Bật lịch dọn hàng tuần";
    private string _backupStatusText = "Chưa có bản lưu";

    private ExtensionReportItem? _selectedExtension;
    private ProfileStorageItem? _selectedStorageItem;
    private OptimizationPreset? _selectedPreset;
    private DohOption? _selectedDohProvider;

    public event Action<string, string>? TrayNotificationRequested;

    public ObservableCollection<BrowserStatus> Browsers { get; } = new();
    public ObservableCollection<ExtensionReportItem> ExtensionReports { get; } = new();
    public ObservableCollection<ProfileStorageItem> ProfileStorageItems { get; } = new();
    public ObservableCollection<string> ActivityLogs { get; } = new();
    public ObservableCollection<OptimizationPreset> Presets { get; } = new();
    public ObservableCollection<int> RamGuardThresholds { get; } = new() { 1000, 1500, 2000, 2500 };
    public ObservableCollection<DohOption> DohProviders { get; } = new()
    {
        new() { Key = "auto", DisplayName = "DoH: Tự động" },
        new() { Key = "cloudflare", DisplayName = "DoH: Cloudflare 1.1.1.1" },
        new() { Key = "google", DisplayName = "DoH: Google 8.8.8.8" }
    };

    public string StatusMessage { get => _statusMessage; set { _statusMessage = value; OnPropertyChanged(); } }
    public bool IsBusy { get => _isBusy; set { if (_isBusy == value) return; _isBusy = value; OnPropertyChanged(); CommandManager.InvalidateRequerySuggested(); } }

    public bool AutoRefreshEnabled
    {
        get => _autoRefreshEnabled;
        set
        {
            if (_autoRefreshEnabled == value) return;
            _autoRefreshEnabled = value;
            OnPropertyChanged();
            if (_autoRefreshEnabled) _autoTimer.Start(); else _autoTimer.Stop();
            AddLog(_autoRefreshEnabled ? "Đã bật Tự làm mới (3 giây/lần)." : "Đã tắt Tự làm mới.");
        }
    }

    public bool RamGuardEnabled
    {
        get => _ramGuardEnabled;
        set
        {
            if (_ramGuardEnabled == value) return;
            _ramGuardEnabled = value;
            OnPropertyChanged();
            AddLog(_ramGuardEnabled
                ? $"Đã bật Smart RAM Guard (ngưỡng {SelectedRamGuardThreshold:N0} MB)."
                : "Đã tắt Smart RAM Guard.");
        }
    }

    public int SelectedRamGuardThreshold
    {
        get => _selectedRamGuardThreshold;
        set { if (_selectedRamGuardThreshold == value) return; _selectedRamGuardThreshold = value; OnPropertyChanged(); }
    }

    public bool AutoCleanOnExitEnabled
    {
        get => _autoCleanOnExitEnabled;
        set
        {
            if (_autoCleanOnExitEnabled == value) return;
            _autoCleanOnExitEnabled = value;
            OnPropertyChanged();
            AddLog(_autoCleanOnExitEnabled
                ? "Đã bật Tự dọn Cache khi tắt trình duyệt."
                : "Đã tắt Tự dọn Cache khi tắt trình duyệt.");
        }
    }

    public DohOption? SelectedDohProvider
    {
        get => _selectedDohProvider;
        set { if (_selectedDohProvider == value) return; _selectedDohProvider = value; OnPropertyChanged(); }
    }

    public OptimizationPreset? SelectedPreset
    {
        get => _selectedPreset;
        set { if (_selectedPreset == value) return; _selectedPreset = value; OnPropertyChanged(); }
    }

    public string SelectAllButtonText { get => _selectAllButtonText; set { _selectAllButtonText = value; OnPropertyChanged(); } }
    public string TotalProcText { get => _totalProcText; set { _totalProcText = value; OnPropertyChanged(); } }
    public string TotalRamText { get => _totalRamText; set { _totalRamText = value; OnPropertyChanged(); } }
    public string TotalCacheText { get => _totalCacheText; set { _totalCacheText = value; OnPropertyChanged(); } }
    public string CompareBadgeText { get => _compareBadgeText; set { _compareBadgeText = value; OnPropertyChanged(); } }
    public string CompareRamText { get => _compareRamText; set { _compareRamText = value; OnPropertyChanged(); } }
    public string CompareDetailText { get => _compareDetailText; set { _compareDetailText = value; OnPropertyChanged(); } }
    public bool IsTaskEnabled { get => _isTaskEnabled; set { _isTaskEnabled = value; OnPropertyChanged(); } }
    public string TaskStatusText { get => _taskStatusText; set { _taskStatusText = value; OnPropertyChanged(); } }
    public string TaskButtonText { get => _taskButtonText; set { _taskButtonText = value; OnPropertyChanged(); } }
    public string BackupStatusText { get => _backupStatusText; set { _backupStatusText = value; OnPropertyChanged(); } }
    public ExtensionReportItem? SelectedExtension { get => _selectedExtension; set { _selectedExtension = value; OnPropertyChanged(); } }
    public ProfileStorageItem? SelectedStorageItem { get => _selectedStorageItem; set { _selectedStorageItem = value; OnPropertyChanged(); } }

    public ICommand ToggleSelectAllCommand { get; }
    public ICommand RefreshCommand { get; }
    public ICommand CaptureBaselineCommand { get; }
    public ICommand CopyReportCommand { get; }
    public ICommand ExportHtmlReportCommand { get; }
    public ICommand ApplyPresetCommand { get; }
    public ICommand SaveCurrentPresetCommand { get; }
    public ICommand MaxModeCommand { get; }
    public ICommand UltraMaxCommand { get; }
    public ICommand GamingModeCommand { get; }
    public ICommand TrimRamCommand { get; }
    public ICommand TogglePriorityCommand { get; }
    public ICommand KillProcessesCommand { get; }
    public ICommand CleanCacheCommand { get; }
    public ICommand CleanGpuCacheCommand { get; }
    public ICommand RemoveStartupCommand { get; }
    public ICommand ToggleHwCommand { get; }
    public ICommand ToggleQuicCommand { get; }
    public ICommand FlushDnsAndDohCommand { get; }
    public ICommand ShortcutFlagsCommand { get; }
    public ICommand ScanExtensionsCommand { get; }
    public ICommand OpenExtensionFolderCommand { get; }
    public ICommand OpenExtensionsPageCommand { get; }
    public ICommand ScanProfileStorageCommand { get; }
    public ICommand OpenStorageFolderCommand { get; }
    public ICommand CleanStorageItemCommand { get; }
    public ICommand SaveBackupCommand { get; }
    public ICommand RestoreBackupCommand { get; }
    public ICommand ToggleScheduleTaskCommand { get; }
    public ICommand ResetDefaultCommand { get; }
    public ICommand ClearLogsCommand { get; }

    public MainViewModel()
    {
        ToggleSelectAllCommand = new RelayCommand(_ => ToggleSelectAll(), _ => !IsBusy);
        RefreshCommand = new RelayCommand(async _ => await RefreshAllAsync(true), _ => !IsBusy);
        CaptureBaselineCommand = new RelayCommand(_ => CaptureManualBaseline(), _ => !IsBusy);
        CopyReportCommand = new RelayCommand(_ => CopyReportToClipboard());
        ExportHtmlReportCommand = new RelayCommand(_ => RunExportHtmlReport());
        ApplyPresetCommand = new RelayCommand(async _ => await RunApplyPresetAsync(), _ => !IsBusy && SelectedPreset != null);
        SaveCurrentPresetCommand = new RelayCommand(_ => RunSaveCurrentPreset());
        MaxModeCommand = new RelayCommand(async _ => await RunOptimizeAsync(false), _ => !IsBusy);
        UltraMaxCommand = new RelayCommand(async _ => await RunOptimizeAsync(true), _ => !IsBusy);
        GamingModeCommand = new RelayCommand(async _ => await RunGamingModeAsync(), _ => !IsBusy);
        TrimRamCommand = new RelayCommand(async _ => await RunTrimRamAsync(), _ => !IsBusy);
        TogglePriorityCommand = new RelayCommand(_ => RunTogglePriority(), _ => !IsBusy);
        KillProcessesCommand = new RelayCommand(async _ => await RunKillProcessesAsync(), _ => !IsBusy);
        CleanCacheCommand = new RelayCommand(async _ => await RunCleanCacheAsync(false), _ => !IsBusy);
        CleanGpuCacheCommand = new RelayCommand(async _ => await RunCleanCacheAsync(true), _ => !IsBusy);
        RemoveStartupCommand = new RelayCommand(_ => RunRemoveStartup(), _ => !IsBusy);
        ToggleHwCommand = new RelayCommand(_ => RunToggleHw(), _ => !IsBusy);
        ToggleQuicCommand = new RelayCommand(_ => RunToggleQuic(), _ => !IsBusy);
        FlushDnsAndDohCommand = new RelayCommand(async _ => await RunFlushDnsAndDohAsync(), _ => !IsBusy);
        ShortcutFlagsCommand = new RelayCommand(_ => RunShortcutFlags(), _ => !IsBusy);
        ScanExtensionsCommand = new RelayCommand(async _ => await RunScanExtensionsAsync(), _ => !IsBusy);
        OpenExtensionFolderCommand = new RelayCommand(param => RunOpenExtensionFolder(param));
        OpenExtensionsPageCommand = new RelayCommand(param => RunOpenExtensionsPage(param));
        ScanProfileStorageCommand = new RelayCommand(async _ => await RunScanProfileStorageAsync(), _ => !IsBusy);
        OpenStorageFolderCommand = new RelayCommand(param => RunOpenStorageFolder(param));
        CleanStorageItemCommand = new RelayCommand(async param => await RunCleanStorageItemAsync(param), _ => !IsBusy);
        SaveBackupCommand = new RelayCommand(_ => RunSaveBackup(), _ => !IsBusy);
        RestoreBackupCommand = new RelayCommand(_ => RunRestoreBackup(), _ => !IsBusy);
        ToggleScheduleTaskCommand = new RelayCommand(async _ => await RunToggleScheduleTaskAsync(), _ => !IsBusy);
        ResetDefaultCommand = new RelayCommand(_ => RunReset(), _ => !IsBusy);
        ClearLogsCommand = new RelayCommand(_ => ActivityLogs.Clear());

        _selectedDohProvider = DohProviders.First();

        foreach (var preset in _service.LoadPresets()) Presets.Add(preset);
        _selectedPreset = Presets.FirstOrDefault();

        _autoTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _autoTimer.Tick += async (_, _) => await RefreshLiveMetricsAsync(allowAutomation: true);

        ApplyMetricsToUi(_service.GetLiveMetrics(), allowAutomation: false);
        BackupStatusText = _service.GetBackupTimestampText();

        if (_autoRefreshEnabled) _autoTimer.Start();
        AddLog("Khởi động v4.5 thành công (7 trình duyệt Chromium).");
        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        await RefreshCacheSizesAsync();
        await CheckTaskStatusAsync();
    }

    private List<BrowserTarget> GetSelectedTargets()
    {
        var selectedKeys = Browsers.Where(b => b.IsSelected).Select(b => b.Key).ToHashSet();
        return _service.GetSupportedBrowsers().Where(t => selectedKeys.Contains(t.Key)).ToList();
    }

    private void ToggleSelectAll()
    {
        var installed = Browsers.Where(b => b.IsInstalled).ToList();
        if (installed.Count == 0) return;
        bool allSelected = installed.All(b => b.IsSelected);
        foreach (var b in installed) b.IsSelected = !allSelected;
        foreach (var b in Browsers.Where(b => !b.IsInstalled)) b.IsSelected = false;
        UpdateSelectAllText();
    }

    private async Task RefreshLiveMetricsAsync(bool allowAutomation)
    {
        if (_isRefreshingMetrics || IsBusy) return;
        _isRefreshingMetrics = true;
        try
        {
            var latest = await Task.Run(() => _service.GetLiveMetrics());
            ApplyMetricsToUi(latest, allowAutomation);
        }
        finally { _isRefreshingMetrics = false; }
    }

    private void ApplyMetricsToUi(List<BrowserStatus> latest, bool allowAutomation)
    {
        if (Browsers.Count == 0)
        {
            foreach (var item in latest)
            {
                item.CacheText = item.IsInstalled ? "..." : "-";
                item.IsSelected = item.IsInstalled;
                item.PropertyChanged += BrowserItem_PropertyChanged;
                Browsers.Add(item);
                if (item.ProcessCount > 0) _wasRunningKeys.Add(item.Key);
            }
        }
        else
        {
            var closedKeys = new List<string>();
            foreach (var item in latest)
            {
                var existing = Browsers.FirstOrDefault(b => b.Key == item.Key);
                if (existing == null) continue;

                bool wasRunning = _wasRunningKeys.Contains(item.Key);
                if (item.ProcessCount > 0)
                {
                    _wasRunningKeys.Add(item.Key);
                }
                else if (wasRunning)
                {
                    _wasRunningKeys.Remove(item.Key);
                    closedKeys.Add(item.Key);
                }

                existing.IsInstalled = item.IsInstalled;
                existing.ProcessCount = item.ProcessCount;
                existing.RamMB = item.RamMB;
                existing.StartupText = item.StartupText;
                existing.BgModeText = item.BgModeText;
                existing.MemSaverText = item.MemSaverText;
                existing.AiOffText = item.AiOffText;
                existing.QuicText = item.QuicText;
                existing.CacheCapText = item.CacheCapText;
                existing.HwAccelText = item.HwAccelText;
                existing.PriorityText = item.PriorityText;
            }

            if (allowAutomation && !IsBusy)
            {
                if (AutoCleanOnExitEnabled && closedKeys.Count > 0)
                    _ = HandleAutoCleanOnExitAsync(closedKeys);

                if (RamGuardEnabled)
                    _ = HandleRamGuardTickAsync();
            }
        }
        UpdateSummaryTotals();
        UpdateSelectAllText();
        UpdateComparisonCard();
    }

    private async Task HandleAutoCleanOnExitAsync(List<string> closedKeys)
    {
        var targets = _service.GetSupportedBrowsers()
            .Where(t => closedKeys.Contains(t.Key))
            .ToList();
        if (targets.Count == 0) return;

        await Task.Delay(1500);
        foreach (var t in targets)
        {
            double freed = await Task.Run(() => _service.CleanCache(t, closeIfRunning: false));
            if (freed > 0)
            {
                _lastFreedCacheBytes += freed;
                string txt = BrowserOptimizerService.FormatSize(freed);
                AddLog($"Auto-Clean khi tắt {t.Name}: Dọn {txt} cache.");
                TrayNotificationRequested?.Invoke("Auto-Clean hoàn tất", $"Đã dọn {txt} cache khi đóng {t.Name}.");
            }
        }
        await RefreshCacheSizesAsync();
    }

    private async Task HandleRamGuardTickAsync()
    {
        var now = DateTime.Now;
        var overKeys = Browsers
            .Where(b => b.IsSelected && b.ProcessCount > 0 && b.RamMB >= SelectedRamGuardThreshold)
            .Where(b => !_ramGuardCooldowns.TryGetValue(b.Key, out var last) || (now - last).TotalSeconds >= 30)
            .Select(b => b.Key)
            .ToList();

        if (overKeys.Count == 0) return;
        foreach (var k in overKeys) _ramGuardCooldowns[k] = now;

        var targets = _service.GetSupportedBrowsers().Where(t => overKeys.Contains(t.Key)).ToList();
        var (count, freedMb) = await Task.Run(() => _service.TrimWorkingSet(targets));
        if (count > 0 && freedMb >= 5)
        {
            string names = string.Join(", ", targets.Select(t => t.Name));
            AddLog($"Smart RAM Guard: Xả {freedMb:N1} MB từ {names} (ngưỡng {SelectedRamGuardThreshold:N0} MB).");
            TrayNotificationRequested?.Invoke("Smart RAM Guard", $"Đã xả {freedMb:N1} MB RAM từ {names}.");
        }
    }

    private async Task RefreshCacheSizesAsync()
    {
        if (_isScanningCache) return;
        _isScanningCache = true;
        try
        {
            var map = await Task.Run(() => _service.ScanAllCacheSizes());
            foreach (var b in Browsers)
            {
                if (map.TryGetValue(b.Key, out double bytes))
                {
                    b.CacheBytes = bytes;
                    b.CacheText = b.IsInstalled ? BrowserOptimizerService.FormatSize(bytes) : "-";
                }
            }
            UpdateSummaryTotals();
            UpdateComparisonCard();
        }
        finally { _isScanningCache = false; }
    }

    private async Task RefreshAllAsync(bool logIt)
    {
        await RefreshLiveMetricsAsync(allowAutomation: false);
        await RefreshCacheSizesAsync();
        if (logIt)
        {
            StatusMessage = "Đã làm mới thông số RAM, Tiến trình và Cache.";
            AddLog("Đã làm mới RAM / PROC / Cache.");
        }
    }

    private void EnsureAutoBackupIfMissing(IEnumerable<BrowserTarget> targets)
    {
        if (_service.HasBackupFile()) return;
        var (ok, msg) = _service.SaveRegistryBackup(targets);
        if (ok)
        {
            BackupStatusText = _service.GetBackupTimestampText();
            AddLog("Tự động tạo bản backup gốc trước khi tối ưu.");
        }
    }

    private void BrowserItem_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(BrowserStatus.IsSelected)) UpdateSelectAllText();
    }

    private void UpdateSelectAllText()
    {
        var installed = Browsers.Where(b => b.IsInstalled).ToList();
        SelectAllButtonText = (installed.Count > 0 && installed.All(b => b.IsSelected)) ? "Bỏ chọn tất cả" : "Chọn có sẵn";
    }

    private void UpdateSummaryTotals()
    {
        TotalProcText = $"{Browsers.Sum(b => b.ProcessCount)}";
        TotalRamText = $"{Browsers.Sum(b => b.RamMB):N0} MB";
        TotalCacheText = BrowserOptimizerService.FormatSize(Browsers.Sum(b => b.CacheBytes));
    }

    private MetricSnapshot TakeSnapshot(IEnumerable<string> targetKeys)
    {
        var keys = targetKeys.ToArray();
        var items = Browsers.Where(b => keys.Contains(b.Key)).ToList();
        return new MetricSnapshot
        {
            CapturedAtText = DateTime.Now.ToString("HH:mm:ss"),
            TotalProc = items.Sum(b => b.ProcessCount),
            TotalRamMB = items.Sum(b => b.RamMB),
            TotalCacheBytes = items.Sum(b => b.CacheBytes),
            TargetKeys = keys
        };
    }

    private void CaptureManualBaseline()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        _hasManualBaseline = true;
        _lastFreedCacheBytes = 0;
        _baseline = TakeSnapshot(targets.Select(t => t.Key));
        CompareBadgeText = $"MỐC {_baseline.CapturedAtText}";
        UpdateComparisonCard();
        StatusMessage = $"[OK] Đã lưu mốc ({_baseline.TotalRamMB:N0} MB RAM, {_baseline.TotalProc} tiến trình).";
        AddLog($"Lưu mốc {_baseline.CapturedAtText}: {_baseline.TotalRamMB:N0} MB / {_baseline.TotalProc} proc.");
    }

    private void UpdateComparisonCard()
    {
        if (_baseline == null) return;
        var afterItems = Browsers.Where(b => _baseline.TargetKeys.Contains(b.Key)).ToList();
        double afterRam = afterItems.Sum(b => b.RamMB);
        int afterProc = afterItems.Sum(b => b.ProcessCount);
        double ramDelta = _baseline.TotalRamMB - afterRam;
        int procDelta = _baseline.TotalProc - afterProc;
        string ramDiff = ramDelta >= 0 ? $"-{ramDelta:N0} MB" : $"+{Math.Abs(ramDelta):N0} MB";
        string procDiff = procDelta >= 0 ? $"-{procDelta}" : $"+{Math.Abs(procDelta)}";
        CompareRamText = $"{_baseline.TotalRamMB:N0} → {afterRam:N0} MB ({ramDiff})";
        CompareDetailText = $"Proc: {_baseline.TotalProc} → {afterProc} ({procDiff}) | Dọn: {BrowserOptimizerService.FormatSize(_lastFreedCacheBytes)}";
    }

    private void CopyReportToClipboard()
    {
        var sb = new StringBuilder();
        sb.AppendLine("=== BÁO CÁO TỐI ƯU TRÌNH DUYỆT (NGUYENDONG v4.5) ===");
        sb.AppendLine($"Thời gian: {DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine($"Tổng hiện tại: {TotalProcText} tiến trình | {TotalRamText} | Cache: {TotalCacheText}");
        if (_baseline != null)
            sb.AppendLine($"So sánh Trước/Sau: {CompareRamText} | {CompareDetailText}");
        sb.AppendLine("--- Chi tiết ---");
        foreach (var b in Browsers)
            sb.AppendLine($"- {b.Name}: {b.ProcessCount} proc, {b.RamMB:N0} MB RAM, Cache {b.CacheText} [BG:{b.BgModeText} | MEM:{b.MemSaverText} | AI:{b.AiOffText} | QUIC:{b.QuicText} | HW:{b.HwAccelText}]");
        if (ExtensionReports.Count > 0)
        {
            var flagged = ExtensionReports.Where(e => e.IsSuspicious || e.IsHeavy).Take(5).ToList();
            if (flagged.Count > 0)
            {
                sb.AppendLine("--- Extensions cần chú ý ---");
                foreach (var ext in flagged)
                    sb.AppendLine($"- {ext.BrowserName} ({ext.ProfileName}): {ext.ExtensionName} ({ext.TotalSizeText}) [{ext.LevelText}]");
            }
        }
        sb.AppendLine("Hỗ trợ tối ưu PC/Game: Fb NguyenDong | Discord: https://discord.gg/cNtpssxgY");

        try
        {
            Clipboard.SetText(sb.ToString());
            StatusMessage = "[OK] Đã copy báo cáo vào Clipboard! Dán gửi Zalo/FB cho khách ngay.";
            AddLog("Đã copy báo cáo vào Clipboard.");
        }
        catch (Exception ex) { StatusMessage = $"[!] Không copy được: {ex.Message}"; }
    }

    private void RunExportHtmlReport()
    {
        var (ok, pathOrErr) = _service.ExportHtmlReport(
            Browsers, ExtensionReports, ProfileStorageItems,
            CompareRamText, CompareDetailText,
            TotalProcText, TotalRamText, TotalCacheText);
        StatusMessage = ok ? $"[OK] Đã xuất báo cáo HTML ra Desktop." : $"[!] Lỗi xuất HTML: {pathOrErr}";
        AddLog(ok ? $"Xuất HTML: {pathOrErr}" : $"Lỗi HTML: {pathOrErr}");
    }

    private async Task RunApplyPresetAsync()
    {
        var preset = SelectedPreset;
        var targets = GetSelectedTargets();
        if (preset == null || targets.Count == 0) { StatusMessage = "[!] Chưa chọn Preset hoặc trình duyệt."; return; }
        if (!_hasManualBaseline) { _baseline = TakeSnapshot(targets.Select(t => t.Key)); _lastFreedCacheBytes = 0; }

        IsBusy = true;
        StatusMessage = $"Đang áp dụng Preset '{preset.DisplayName}'...";
        double freed = 0;
        int removedStartup = 0;
        double freedRamMb = 0;

        await Task.Run(() =>
        {
            EnsureAutoBackupIfMissing(targets);
            _service.ApplyMaxPolicies(targets, preset.DisableHwAccel, preset.DisableQuic, preset.DohProvider);
            if (preset.RemoveStartup) removedStartup = _service.RemoveStartupAutoLaunch(targets);
            if (preset.CleanCache) foreach (var t in targets) freed += _service.CleanCache(t, true);
            if (preset.LowerPriority) _service.SetProcessPriority(targets, true);
            if (preset.TrimRam) (_, freedRamMb) = _service.TrimWorkingSet(targets);
        });

        SelectedRamGuardThreshold = preset.RamGuardThresholdMB;
        RamGuardEnabled = preset.EnableRamGuard;
        AutoCleanOnExitEnabled = preset.AutoCleanOnExit;
        SelectedDohProvider = DohProviders.FirstOrDefault(d => d.Key == preset.DohProvider) ?? DohProviders.First();

        _lastFreedCacheBytes += freed;
        IsBusy = false;
        await RefreshLiveMetricsAsync(allowAutomation: false);
        await RefreshCacheSizesAsync();
        CompareBadgeText = _hasManualBaseline ? $"MỐC {_baseline!.CapturedAtText}" : preset.DisplayName.ToUpperInvariant();
        UpdateComparisonCard();

        string freedTxt = BrowserOptimizerService.FormatSize(freed);
        StatusMessage = $"[OK] Đã áp dụng '{preset.DisplayName}'! Dọn {freedTxt}, xả {freedRamMb:N1} MB RAM, gỡ {removedStartup} Startup.";
        AddLog($"Preset '{preset.DisplayName}': Cache {freedTxt}, RAM {freedRamMb:N1} MB, Startup -{removedStartup}.");
    }

    private void RunSaveCurrentPreset()
    {
        string dohKey = SelectedDohProvider?.Key ?? "auto";
        var custom = new OptimizationPreset
        {
            Id = $"custom_{DateTime.Now:HHmmss}",
            DisplayName = $"Tùy chỉnh ({DateTime.Now:HH:mm})",
            Description = "Preset tự lưu từ thiết lập hiện tại trên màn hình.",
            DisableHwAccel = false,
            DisableQuic = true,
            LowerPriority = false,
            TrimRam = true,
            RemoveStartup = true,
            CleanCache = false,
            EnableRamGuard = RamGuardEnabled,
            RamGuardThresholdMB = SelectedRamGuardThreshold,
            AutoCleanOnExit = AutoCleanOnExitEnabled,
            DohProvider = dohKey
        };
        Presets.Add(custom);
        SelectedPreset = custom;
        _service.SavePresets(Presets.ToList());
        StatusMessage = $"[OK] Đã lưu Preset '{custom.DisplayName}' vào presets.json.";
        AddLog($"Đã lưu Preset: {custom.DisplayName}.");
    }

    private async Task RunOptimizeAsync(bool disableHw)
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        if (!_hasManualBaseline) { _baseline = TakeSnapshot(targets.Select(t => t.Key)); _lastFreedCacheBytes = 0; }
        IsBusy = true;
        string dohKey = SelectedDohProvider?.Key ?? "auto";
        string modeName = disableHw ? "ULTRA MAX (HW: TẮT)" : "MAX MODE (HW: BẬT)";
        StatusMessage = $"Đang áp dụng {modeName}, tắt AI/bloat, chặn tự chạy & dọn cache...";
        double freed = 0;
        int removedStartup = 0;
        await Task.Run(() =>
        {
            EnsureAutoBackupIfMissing(targets);
            _service.ApplyMaxPolicies(targets, disableHw, gamingTune: false, dohProvider: dohKey);
            removedStartup = _service.RemoveStartupAutoLaunch(targets);
            foreach (var t in targets) freed += _service.CleanCache(t, true);
        });
        _lastFreedCacheBytes += freed;
        IsBusy = false;
        await RefreshLiveMetricsAsync(allowAutomation: false);
        await RefreshCacheSizesAsync();
        CompareBadgeText = _hasManualBaseline ? $"MỐC {_baseline!.CapturedAtText}" : "ĐÃ TỐI ƯU";
        UpdateComparisonCard();
        string freedTxt = BrowserOptimizerService.FormatSize(freed);
        StatusMessage = $"[OK] Hoàn tất {modeName}! Dọn {freedTxt} cache, gỡ {removedStartup} mục tự chạy.";
        AddLog($"{modeName}: Dọn {freedTxt} cache, gỡ {removedStartup} Startup.");
    }

    private async Task RunGamingModeAsync()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        if (!_hasManualBaseline) { _baseline = TakeSnapshot(targets.Select(t => t.Key)); _lastFreedCacheBytes = 0; }
        IsBusy = true;
        string dohKey = SelectedDohProvider?.Key ?? "cloudflare";
        StatusMessage = "Đang kích hoạt Gaming Mode (Tắt QUIC/AI, flushdns, hạ ưu tiên & xả RAM)...";
        int removedStartup = 0;
        int prioCount = 0;
        double freedMb = 0;
        await Task.Run(() =>
        {
            EnsureAutoBackupIfMissing(targets);
            _service.ApplyMaxPolicies(targets, disableHwAccel: false, gamingTune: true, dohProvider: dohKey);
            removedStartup = _service.RemoveStartupAutoLaunch(targets);
            _service.FlushDns();
            (prioCount, _) = _service.SetProcessPriority(targets, lowerToBelowNormal: true);
            (_, freedMb) = _service.TrimWorkingSet(targets);
        });
        IsBusy = false;
        await RefreshLiveMetricsAsync(allowAutomation: false);
        CompareBadgeText = _hasManualBaseline ? $"MỐC {_baseline!.CapturedAtText}" : "GAMING MODE";
        UpdateComparisonCard();
        StatusMessage = $"[OK] Gaming Mode xong! Xả {freedMb:N1} MB RAM, hạ ưu tiên {prioCount} proc, tắt QUIC + flushdns.";
        AddLog($"Gaming Mode: Xả {freedMb:N1} MB RAM, hạ {prioCount} proc, gỡ {removedStartup} Startup + flushdns.");
    }

    public async Task TrimFromTrayAsync()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) return;
        var (count, freedMb) = await Task.Run(() => _service.TrimWorkingSet(targets));
        await RefreshLiveMetricsAsync(allowAutomation: false);
        TrayNotificationRequested?.Invoke("Xả RAM hoàn tất", $"Đã giải phóng {freedMb:N1} MB từ {count} tiến trình.");
        AddLog($"Tray — Xả RAM: {freedMb:N1} MB ({count} proc).");
    }

    public async Task CleanClosedFromTrayAsync()
    {
        double total = 0;
        await Task.Run(() =>
        {
            foreach (var b in _service.GetSupportedBrowsers())
                total += _service.CleanCache(b, closeIfRunning: false);
        });
        _lastFreedCacheBytes += total;
        await RefreshCacheSizesAsync();
        string txt = BrowserOptimizerService.FormatSize(total);
        TrayNotificationRequested?.Invoke("Dọn Cache hoàn tất", $"Đã giải phóng {txt} từ trình duyệt đang đóng.");
        AddLog($"Tray — Dọn cache đóng: {txt}.");
    }

    private async Task RunTrimRamAsync()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        if (!_hasManualBaseline) { _baseline = TakeSnapshot(targets.Select(t => t.Key)); _lastFreedCacheBytes = 0; }
        IsBusy = true;
        var (procCount, freedMb) = await Task.Run(() => _service.TrimWorkingSet(targets));
        IsBusy = false;
        await RefreshLiveMetricsAsync(allowAutomation: false);
        CompareBadgeText = _hasManualBaseline ? $"MỐC {_baseline!.CapturedAtText}" : "ĐÃ XẢ RAM";
        UpdateComparisonCard();
        StatusMessage = procCount > 0
            ? $"[OK] Đã xả {freedMb:N1} MB RAM nhàn rỗi từ {procCount} tiến trình (không mất tab)."
            : "[!] Không có trình duyệt đã chọn nào đang mở.";
        AddLog($"Xả RAM tức thời: {freedMb:N1} MB ({procCount} proc).");
    }

    private void RunTogglePriority()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        var (count, label) = _service.ToggleProcessPriority(targets);
        _ = RefreshLiveMetricsAsync(allowAutomation: false);
        StatusMessage = count > 0
            ? $"[OK] Đã chuyển mức ưu tiên CPU sang {label} cho {count} tiến trình."
            : "[!] Không có tiến trình đang chạy để chỉnh ưu tiên.";
        AddLog($"CPU Priority → {label} ({count} proc).");
    }

    private async Task RunCleanCacheAsync(bool gpuOnly)
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        if (!_hasManualBaseline) { _baseline = TakeSnapshot(targets.Select(t => t.Key)); _lastFreedCacheBytes = 0; }
        IsBusy = true;
        StatusMessage = gpuOnly ? "Đang dọn riêng Cache GPU / Shader..." : "Đang dọn cache sâu (giữ mật khẩu, cookie, tab)...";
        double freed = 0;
        await Task.Run(() =>
        {
            foreach (var t in targets)
                freed += gpuOnly ? _service.CleanGpuShaderCache(t, true) : _service.CleanCache(t, true);
        });
        _lastFreedCacheBytes += freed;
        IsBusy = false;
        await RefreshLiveMetricsAsync(allowAutomation: false);
        await RefreshCacheSizesAsync();
        CompareBadgeText = _hasManualBaseline ? $"MỐC {_baseline!.CapturedAtText}" : "ĐÃ DỌN CACHE";
        UpdateComparisonCard();
        string freedTxt = BrowserOptimizerService.FormatSize(freed);
        string tag = gpuOnly ? "GPU/Shader" : "Cache sâu";
        StatusMessage = $"[OK] Đã giải phóng {freedTxt} ({tag}).";
        AddLog($"Dọn {tag}: {freedTxt}.");
    }

    private void RunRemoveStartup()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        EnsureAutoBackupIfMissing(targets);
        int removed = _service.RemoveStartupAutoLaunch(targets);
        _ = RefreshLiveMetricsAsync(allowAutomation: false);
        StatusMessage = removed > 0 ? $"[OK] Đã gỡ {removed} khóa tự chạy cùng Windows." : "[OK] Sạch sẽ! Không còn khóa tự chạy cùng Windows.";
        AddLog($"Chặn Startup: đã gỡ {removed} khóa.");
    }

    private async Task RunKillProcessesAsync()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        if (!_hasManualBaseline) { _baseline = TakeSnapshot(targets.Select(t => t.Key)); _lastFreedCacheBytes = 0; }
        IsBusy = true;
        int killed = await Task.Run(() => _service.KillBrowserProcesses(targets));
        IsBusy = false;
        await RefreshLiveMetricsAsync(allowAutomation: false);
        CompareBadgeText = _hasManualBaseline ? $"MỐC {_baseline!.CapturedAtText}" : "ĐÃ ĐÓNG PROC";
        UpdateComparisonCard();
        StatusMessage = killed > 0 ? $"[OK] Đã đóng {killed} tiến trình (giữ cache)." : "[!] Không có tiến trình nào đang chạy.";
        AddLog($"Kill Process: đóng {killed} tiến trình.");
    }

    private void RunToggleHw()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        int newVal = _service.ToggleHwAccel(targets);
        _ = RefreshLiveMetricsAsync(allowAutomation: false);
        string txt = newVal == 1 ? "BẬT (Mượt video)" : "TẮT (Hạ nhiệt GPU)";
        StatusMessage = $"[OK] Đã chuyển HW-Accel sang {txt}. Mở lại trình duyệt để áp dụng.";
        AddLog($"HW-Accel → {txt}.");
    }

    private void RunToggleQuic()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        int newVal = _service.ToggleQuicAllowed(targets);
        _ = RefreshLiveMetricsAsync(allowAutomation: false);
        string txt = newVal == 0 ? "TẮT (Ổn định ping game)" : "MẶC ĐỊNH (Cho phép QUIC)";
        StatusMessage = $"[OK] Đã chuyển giao thức QUIC sang {txt}.";
        AddLog($"QUIC/UDP → {txt}.");
    }

    private async Task RunFlushDnsAndDohAsync()
    {
        var targets = GetSelectedTargets();
        var doh = SelectedDohProvider ?? DohProviders.First();
        IsBusy = true;
        var (ok, msg) = await Task.Run(() =>
        {
            if (targets.Count > 0) _service.ApplyDohPolicy(targets, doh.Key);
            return _service.FlushDns();
        });
        IsBusy = false;
        StatusMessage = ok ? $"[OK] {msg} | Đã áp {doh.DisplayName}." : $"[!] {msg}";
        AddLog($"{msg} | {doh.DisplayName}.");
    }

    private void RunShortcutFlags()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        int updated = _service.OptimizeDesktopShortcuts(targets);
        StatusMessage = updated > 0 ? $"[OK] Đã chèn --process-per-site vào {updated} shortcut Desktop." : "[!] Không có shortcut mới cần sửa.";
        AddLog($"Shortcut Flags: cập nhật {updated} shortcut.");
    }

    private async Task RunScanExtensionsAsync()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        IsBusy = true;
        StatusMessage = "Đang đọc manifest.json & kiểm tra Extensions...";
        var report = await Task.Run(() => _service.ScanExtensions(targets));
        ExtensionReports.Clear();
        foreach (var item in report) ExtensionReports.Add(item);
        int suspectCount = report.Count(r => r.IsSuspicious);
        int heavyCount = report.Count(r => r.IsHeavy && !r.IsSuspicious);
        IsBusy = false;
        StatusMessage = $"[OK] Quét {report.Count} ext ({suspectCount} nghi vấn, {heavyCount} nặng).";
        AddLog($"Quét Extensions: {report.Count} ext ({suspectCount} nghi vấn, {heavyCount} nặng).");
    }

    private void RunOpenExtensionFolder(object? param)
    {
        var item = param as ExtensionReportItem ?? SelectedExtension;
        if (item == null || string.IsNullOrWhiteSpace(item.ExtensionsFolderPath))
        { StatusMessage = "[!] Hãy chọn 1 dòng trong bảng Extensions trước."; return; }
        _service.OpenFolder(item.ExtensionsFolderPath);
        AddLog($"Mở thư mục: {item.ExtensionName}.");
    }

    private void RunOpenExtensionsPage(object? param)
    {
        var item = param as ExtensionReportItem ?? SelectedExtension;
        BrowserTarget? target = item != null
            ? _service.GetSupportedBrowsers().FirstOrDefault(b => b.Key == item.BrowserKey)
            : GetSelectedTargets().FirstOrDefault();

        if (target == null) { StatusMessage = "[!] Hãy chọn trình duyệt hoặc 1 dòng Extension."; return; }
        var (ok, msg) = _service.OpenExtensionsPage(target);
        StatusMessage = ok ? $"[OK] {msg}" : $"[!] {msg}";
        AddLog(msg);
    }

    private async Task RunScanProfileStorageAsync()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        IsBusy = true;
        StatusMessage = "Đang quét sâu dung lượng Profile (IndexedDB, Service Worker, File System)...";
        var list = await Task.Run(() => _service.ScanProfileStorage(targets));
        ProfileStorageItems.Clear();
        foreach (var item in list) ProfileStorageItems.Add(item);
        IsBusy = false;
        StatusMessage = $"[OK] Tìm thấy {list.Count} mục dữ liệu lớn (>= 512 KB).";
        AddLog($"Quét sâu Profile: {list.Count} mục lớn.");
    }

    private void RunOpenStorageFolder(object? param)
    {
        var item = param as ProfileStorageItem ?? SelectedStorageItem;
        if (item == null) { StatusMessage = "[!] Chọn 1 dòng trong tab Dữ liệu Profile trước."; return; }
        _service.OpenFolder(item.FullPath);
        AddLog($"Mở thư mục Profile: {item.BrowserName} — {item.FolderName}.");
    }

    private async Task RunCleanStorageItemAsync(object? param)
    {
        var item = param as ProfileStorageItem ?? SelectedStorageItem;
        if (item == null) { StatusMessage = "[!] Chọn 1 mục cần dọn trong tab Dữ liệu Profile."; return; }
        if (!item.IsDirectory)
        { StatusMessage = "[!] File SQLite (History/Favicons) chỉ xem để bảo vệ dữ liệu của bạn."; return; }

        if (!item.CanSafeClean)
        {
            var confirm = MessageBox.Show(
                $"Thư mục '{item.FolderName}' ({item.TotalSizeText}) của {item.BrowserName}:\n{item.WarningNote}\n\nBạn vẫn muốn xóa sạch nội dung bên trong?",
                "Xác nhận dọn dữ liệu Profile",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirm != MessageBoxResult.Yes) return;
        }

        var browser = _service.GetSupportedBrowsers().FirstOrDefault(b => b.Key == item.BrowserKey);
        if (browser == null) return;

        IsBusy = true;
        double freed = await Task.Run(() => _service.CleanStorageItem(item, browser));
        _lastFreedCacheBytes += freed;
        IsBusy = false;
        string txt = BrowserOptimizerService.FormatSize(freed);
        StatusMessage = $"[OK] Đã dọn {txt} từ {item.BrowserName} ({item.FolderName}).";
        AddLog($"Dọn Profile {item.BrowserName}/{item.FolderName}: {txt}.");
        await RunScanProfileStorageAsync();
    }

    private void RunSaveBackup()
    {
        var targets = _service.GetSupportedBrowsers();
        var (ok, msg) = _service.SaveRegistryBackup(targets);
        BackupStatusText = _service.GetBackupTimestampText();
        StatusMessage = ok ? $"[OK] {msg}" : $"[!] {msg}";
        AddLog(msg);
    }

    private void RunRestoreBackup()
    {
        var confirm = MessageBox.Show(
            "Khôi phục toàn bộ Policy & khóa Startup về đúng bản backup đã lưu?",
            "Khôi phục bản Backup",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        var (ok, msg) = _service.RestoreRegistryBackup();
        _ = RefreshLiveMetricsAsync(allowAutomation: false);
        StatusMessage = ok ? $"[OK] {msg}" : $"[!] {msg}";
        AddLog(msg);
    }

    private async Task CheckTaskStatusAsync()
    {
        bool exists = await Task.Run(() => _service.IsScheduledTaskExists());
        IsTaskEnabled = exists;
        TaskStatusText = exists ? "Hàng tuần (CN 09:00)" : "Chưa bật";
        TaskButtonText = exists ? "Xóa lịch dọn hàng tuần" : "Bật lịch dọn hàng tuần";
    }

    private async Task RunToggleScheduleTaskAsync()
    {
        IsBusy = true;
        bool cur = IsTaskEnabled;
        var (ok, msg) = await Task.Run(() => cur ? _service.DeleteWeeklyCleanupTask() : _service.CreateWeeklyCleanupTask());
        await CheckTaskStatusAsync();
        IsBusy = false;
        StatusMessage = ok ? $"[OK] {msg}" : $"[!] {msg}";
        AddLog(msg);
    }

    private void RunReset()
    {
        var targets = GetSelectedTargets();
        if (targets.Count == 0) { StatusMessage = "[!] Chưa chọn trình duyệt nào."; return; }
        _service.ResetPolicies(targets);
        _ = RefreshLiveMetricsAsync(allowAutomation: false);
        StatusMessage = "[OK] Đã khôi phục toàn bộ policy về mặc định.";
        AddLog("Khôi phục policy về mặc định.");
    }

    private void AddLog(string message)
    {
        ActivityLogs.Insert(0, $"[{DateTime.Now:HH:mm:ss}] {message}");
        while (ActivityLogs.Count > 150) ActivityLogs.RemoveAt(ActivityLogs.Count - 1);
    }

    public void Dispose() => _autoTimer.Stop();
    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
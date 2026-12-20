using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NguyenDongBrowserOptimizer.Models;

public class BrowserTarget
{
    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;
    public string ProcessPathFilter { get; set; } = string.Empty;
    public string ProcessPathExclude { get; set; } = string.Empty;
    public string UserDataDir { get; set; } = string.Empty;
    public string ExtraLocalCacheDir { get; set; } = string.Empty;
    public string PolicyRegPath { get; set; } = string.Empty;
    public string ExtensionsUrl { get; set; } = "chrome://extensions";
    public string[] StartupPatterns { get; set; } = Array.Empty<string>();
    public bool IsSingleProfileRoot { get; set; }
    public bool SupportsGoogleAiPolicies { get; set; }
    public bool SupportsEdgePolicies { get; set; }
}

public class BrowserStatus : INotifyPropertyChanged
{
    private bool _isInstalled;
    private bool _isSelected = true;
    private int _processCount;
    private double _ramMB;
    private double _cacheBytes;
    private string _cacheText = "-";
    private string _startupText = "SẠCH";
    private string _bgModeText = "MĐ";
    private string _memSaverText = "MĐ";
    private string _aiOffText = "MĐ";
    private string _quicText = "MĐ";
    private string _cacheCapText = "MĐ";
    private string _hwAccelText = "MĐ";
    private string _priorityText = "-";

    public string Key { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string ProcessName { get; set; } = string.Empty;

    public bool IsInstalled
    {
        get => _isInstalled;
        set
        {
            if (_isInstalled == value) return;
            _isInstalled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(InstallStatusText));
        }
    }

    public string InstallStatusText => IsInstalled ? "CÓ SẴN" : "CHƯA CÀI";
    public bool IsHighRam => RamMB >= 1500;

    public bool IsSelected
    {
        get => _isSelected;
        set { if (_isSelected == value) return; _isSelected = value; OnPropertyChanged(); }
    }

    public int ProcessCount
    {
        get => _processCount;
        set { if (_processCount == value) return; _processCount = value; OnPropertyChanged(); }
    }

    public double RamMB
    {
        get => _ramMB;
        set
        {
            if (_ramMB == value) return;
            _ramMB = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsHighRam));
        }
    }

    public double CacheBytes
    {
        get => _cacheBytes;
        set { if (_cacheBytes == value) return; _cacheBytes = value; OnPropertyChanged(); }
    }

    public string CacheText { get => _cacheText; set { if (_cacheText == value) return; _cacheText = value; OnPropertyChanged(); } }
    public string StartupText { get => _startupText; set { if (_startupText == value) return; _startupText = value; OnPropertyChanged(); } }
    public string BgModeText { get => _bgModeText; set { if (_bgModeText == value) return; _bgModeText = value; OnPropertyChanged(); } }
    public string MemSaverText { get => _memSaverText; set { if (_memSaverText == value) return; _memSaverText = value; OnPropertyChanged(); } }
    public string AiOffText { get => _aiOffText; set { if (_aiOffText == value) return; _aiOffText = value; OnPropertyChanged(); } }
    public string QuicText { get => _quicText; set { if (_quicText == value) return; _quicText = value; OnPropertyChanged(); } }
    public string CacheCapText { get => _cacheCapText; set { if (_cacheCapText == value) return; _cacheCapText = value; OnPropertyChanged(); } }
    public string HwAccelText { get => _hwAccelText; set { if (_hwAccelText == value) return; _hwAccelText = value; OnPropertyChanged(); } }
    public string PriorityText { get => _priorityText; set { if (_priorityText == value) return; _priorityText = value; OnPropertyChanged(); } }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public class ExtensionReportItem
{
    public string BrowserKey { get; set; } = string.Empty;
    public string BrowserName { get; set; } = string.Empty;
    public string ProfileName { get; set; } = string.Empty;
    public string ExtensionId { get; set; } = string.Empty;
    public string ExtensionName { get; set; } = string.Empty;
    public int ExtensionCount { get; set; }
    public double TotalBytes { get; set; }
    public string TotalSizeText { get; set; } = "-";
    public string ExtensionsFolderPath { get; set; } = string.Empty;
    public string ExtensionsPageUrl { get; set; } = "chrome://extensions";
    public bool IsSuspicious { get; set; }
    public string SuspiciousReason { get; set; } = string.Empty;
    public bool IsHeavy => TotalBytes >= 15728640 || ExtensionCount >= 8;
    public string LevelText => IsSuspicious ? "NGHI VẤN" : (IsHeavy ? "NẶNG" : "ỔN");
}

public class ProfileStorageItem
{
    public string BrowserKey { get; set; } = string.Empty;
    public string BrowserName { get; set; } = string.Empty;
    public string ProfileName { get; set; } = string.Empty;
    public string FolderName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public double TotalBytes { get; set; }
    public string TotalSizeText { get; set; } = "-";
    public string FullPath { get; set; } = string.Empty;
    public bool CanSafeClean { get; set; }
    public bool IsDirectory { get; set; } = true;
    public string WarningNote { get; set; } = string.Empty;
    public string LevelText => TotalBytes >= 524288000 ? "RẤT NẶNG" : (TotalBytes >= 157286400 ? "NẶNG" : "ỔN");
}

public class DohOption
{
    public string Key { get; set; } = "auto";
    public string DisplayName { get; set; } = "DoH: Tự động";
}

public class OptimizationPreset
{
    public string Id { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool DisableHwAccel { get; set; }
    public bool DisableQuic { get; set; }
    public bool LowerPriority { get; set; }
    public bool TrimRam { get; set; }
    public bool RemoveStartup { get; set; } = true;
    public bool CleanCache { get; set; } = true;
    public bool EnableRamGuard { get; set; }
    public int RamGuardThresholdMB { get; set; } = 1500;
    public bool AutoCleanOnExit { get; set; }
    public string DohProvider { get; set; } = "auto";
}

public class RegistryBackupValue
{
    public string Name { get; set; } = string.Empty;
    public string Kind { get; set; } = "DWord";
    public string Value { get; set; } = string.Empty;
}

public class RunBackupValue
{
    public string Hive { get; set; } = "HKCU";
    public string Name { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}

public class BrowserBackupEntry
{
    public string BrowserKey { get; set; } = string.Empty;
    public string PolicyRegPath { get; set; } = string.Empty;
    public List<RegistryBackupValue> PolicyValues { get; set; } = new();
    public List<RunBackupValue> RunValues { get; set; } = new();
}

public class RegistryBackupData
{
    public string CreatedAt { get; set; } = string.Empty;
    public List<BrowserBackupEntry> Entries { get; set; } = new();
}

public class MetricSnapshot
{
    public string CapturedAtText { get; set; } = string.Empty;
    public int TotalProc { get; set; }
    public double TotalRamMB { get; set; }
    public double TotalCacheBytes { get; set; }
    public string[] TargetKeys { get; set; } = Array.Empty<string>();
}
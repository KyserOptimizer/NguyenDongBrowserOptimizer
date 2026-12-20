using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace NguyenDongBrowserOptimizer.Models;

public class BrowserInfo : INotifyPropertyChanged
{
    private bool _isInstalled;
    private int _processCount;
    private long _ramMB;
    private double _cacheBytes;
    private string _backgroundPolicy = "DEF";
    private string _memorySaverPolicy = "DEF";
    private string _cacheCapPolicy = "DEF";
    private string _hwAccelPolicy = "DEF";
    private bool _isSelected = true;

    public string Key { get; init; } = "";
    public string Name { get; init; } = "";
    public string ProcessName { get; init; } = "";
    public string DataDir { get; init; } = "";
    public string PolicyPath { get; init; } = "";

    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public bool IsInstalled
    {
        get => _isInstalled;
        set { _isInstalled = value; OnPropertyChanged(); OnPropertyChanged(nameof(StatusText)); }
    }

    public string StatusText => IsInstalled ? "Đã cài" : "Chưa cài";

    public int ProcessCount
    {
        get => _processCount;
        set { _processCount = value; OnPropertyChanged(); OnPropertyChanged(nameof(ProcessText)); }
    }

    public string ProcessText => ProcessCount > 0 ? ProcessCount.ToString() : "-";

    public long RamMB
    {
        get => _ramMB;
        set { _ramMB = value; OnPropertyChanged(); OnPropertyChanged(nameof(RamText)); }
    }

    public string RamText => RamMB > 0 ? $"{RamMB} MB" : "-";

    public double CacheBytes
    {
        get => _cacheBytes;
        set { _cacheBytes = value; OnPropertyChanged(); OnPropertyChanged(nameof(CacheText)); }
    }

    public string CacheText => IsInstalled ? FormatSize(CacheBytes) : "-";

    public string BackgroundPolicy
    {
        get => _backgroundPolicy;
        set { _backgroundPolicy = value; OnPropertyChanged(); }
    }

    public string MemorySaverPolicy
    {
        get => _memorySaverPolicy;
        set { _memorySaverPolicy = value; OnPropertyChanged(); }
    }

    public string CacheCapPolicy
    {
        get => _cacheCapPolicy;
        set { _cacheCapPolicy = value; OnPropertyChanged(); }
    }

    public string HwAccelPolicy
    {
        get => _hwAccelPolicy;
        set { _hwAccelPolicy = value; OnPropertyChanged(); }
    }

    public static string FormatSize(double bytes)
    {
        if (bytes >= 1024d * 1024 * 1024) return $"{bytes / (1024d * 1024 * 1024):0.00} GB";
        if (bytes >= 1024d * 1024) return $"{bytes / (1024d * 1024):0.0} MB";
        if (bytes >= 1024d) return $"{bytes / 1024d:0} KB";
        return $"{bytes:0} B";
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

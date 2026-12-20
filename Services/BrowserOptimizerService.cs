using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using Microsoft.Win32;
using NguyenDongBrowserOptimizer.Models;

namespace NguyenDongBrowserOptimizer.Services;

public class BrowserOptimizerService
{
    public const string ScheduledTaskName = "NguyenDong_BrowserCacheClean";

    private static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NguyenDongBrowserOptimizer");

    public static string BackupFilePath => Path.Combine(DataDir, "policy_backup_latest.json");
    public static string PresetsFilePath => Path.Combine(DataDir, "presets.json");

    [DllImport("psapi.dll", SetLastError = true)]
    private static extern bool EmptyWorkingSet(IntPtr hProcess);

    public static readonly string[] CacheSubPaths =
    {
        "Cache",
        "Code Cache",
        "GPUCache",
        "DawnCache",
        "DawnGraphiteCache",
        "DawnWebGPUCache",
        "GrShaderCache",
        "ShaderCache",
        "Media Cache",
        @"Service Worker\CacheStorage",
        @"Service Worker\ScriptCache"
    };

    public static readonly string[] GpuCacheSubPaths =
    {
        "GPUCache",
        "DawnCache",
        "DawnGraphiteCache",
        "DawnWebGPUCache",
        "GrShaderCache",
        "ShaderCache"
    };

    public static readonly string[] ExtraRootCaches =
    {
        @"Crashpad\reports",
        "ShaderCache",
        "GrShaderCache",
        "GraphiteDawnCache"
    };

    public static readonly string[] GpuExtraRootCaches =
    {
        "ShaderCache",
        "GrShaderCache",
        "GraphiteDawnCache"
    };

    private static readonly string[] AllPolicyKeys =
    {
        "BackgroundModeEnabled", "NetworkPredictionOptions", "HighEfficiencyModeEnabled",
        "MemorySaverModeSavings", "BatterySaverModeAvailability", "IntensiveWakeUpThrottlingEnabled",
        "DiskCacheSize", "MediaCacheSize", "MetricsReportingEnabled",
        "UrlKeyedAnonymizedDataCollectionEnabled", "SearchSuggestEnabled", "SpellCheckServiceEnabled",
        "PromotionsEnabled", "ShoppingListEnabled", "BrowserSignin",
        "DnsOverHttpsMode", "DnsOverHttpsTemplates", "QuicAllowed",
        "PrivacySandboxPromptEnabled", "PrivacySandboxAdTopicsEnabled",
        "PrivacySandboxSiteEnabledAdsEnabled", "HelpMeWriteSettings", "HistorySearchSettings",
        "TabCompareSettings", "DevToolsGenAiSettings", "StartupBoostEnabled",
        "HubsSidebarEnabled", "CopilotPageContext", "EdgeAssetDeliveryServiceEnabled",
        "EdgeShoppingAssistantEnabled", "NewTabPageContentEnabled", "NewTabPageQuickLinksEnabled",
        "SpotlightExperiencesAndRecommendationsEnabled", "ShowMicrosoftRewards",
        "EdgeCollectionsEnabled", "GamerModeEnabled", "SleepingTabsEnabled",
        "SleepingTabsTimeout", "EfficiencyMode", "HardwareAccelerationModeEnabled"
    };

    private static readonly string[] SuspiciousKeywords =
    {
        "search redirect", "newtab redirect", "bing redirect", "yahoo redirect",
        "browser hijacker", "coupon finder", "shopping helper", "free vpn proxy",
        "ad inject", "superfast search", "tab search pro"
    };

    private static readonly string[] KnownSafeKeywords =
    {
        "ublock", "adguard", "bitwarden", "1password", "keepass", "lastpass",
        "dark reader", "sponsorblock", "google docs", "google translate", "metamask",
        "tampermonkey", "violentmonkey", "return youtube dislike", "react developer"
    };

    private const string RunSubKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public List<BrowserTarget> GetSupportedBrowsers()
    {
        var localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roamingApp = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

        return new List<BrowserTarget>
        {
            new()
            {
                Key = "C",
                Name = "Google Chrome",
                ProcessName = "chrome",
                UserDataDir = Path.Combine(localApp, @"Google\Chrome\User Data"),
                PolicyRegPath = @"SOFTWARE\Policies\Google\Chrome",
                ExtensionsUrl = "chrome://extensions",
                StartupPatterns = new[] { "GoogleChromeAutoLaunch", @"\chrome.exe" },
                SupportsGoogleAiPolicies = true
            },
            new()
            {
                Key = "E",
                Name = "Microsoft Edge",
                ProcessName = "msedge",
                UserDataDir = Path.Combine(localApp, @"Microsoft\Edge\User Data"),
                PolicyRegPath = @"SOFTWARE\Policies\Microsoft\Edge",
                ExtensionsUrl = "edge://extensions",
                StartupPatterns = new[] { "MicrosoftEdgeAutoLaunch", @"\msedge.exe" },
                SupportsEdgePolicies = true
            },
            new()
            {
                Key = "H",
                Name = "Helium",
                ProcessName = "helium",
                UserDataDir = Path.Combine(localApp, @"imput\Helium\User Data"),
                PolicyRegPath = @"SOFTWARE\Policies\Helium",
                ExtensionsUrl = "chrome://extensions",
                StartupPatterns = new[] { "HeliumAutoLaunch", @"\helium.exe" },
                SupportsGoogleAiPolicies = true
            },
            new()
            {
                Key = "CC",
                Name = "Cốc Cốc",
                ProcessName = "browser",
                ProcessPathFilter = "CocCoc",
                UserDataDir = Path.Combine(localApp, @"CocCoc\Browser\User Data"),
                PolicyRegPath = @"SOFTWARE\Policies\CocCoc\Browser",
                ExtensionsUrl = "coccoc://extensions",
                StartupPatterns = new[] { "CocCocAutoLaunch", @"\CocCoc\Browser\Application\browser.exe" }
            },
            new()
            {
                Key = "B",
                Name = "Brave",
                ProcessName = "brave",
                UserDataDir = Path.Combine(localApp, @"BraveSoftware\Brave-Browser\User Data"),
                PolicyRegPath = @"SOFTWARE\Policies\BraveSoftware\Brave",
                ExtensionsUrl = "brave://extensions",
                StartupPatterns = new[] { "BraveAutoLaunch", @"\brave.exe" }
            },
            new()
            {
                Key = "O",
                Name = "Opera",
                ProcessName = "opera",
                ProcessPathFilter = "Opera",
                ProcessPathExclude = "Opera GX",
                UserDataDir = Path.Combine(roamingApp, @"Opera Software\Opera Stable"),
                ExtraLocalCacheDir = Path.Combine(localApp, @"Opera Software\Opera Stable"),
                PolicyRegPath = @"SOFTWARE\Policies\Opera Software\Opera",
                ExtensionsUrl = "opera://extensions",
                StartupPatterns = new[] { "Opera Browser Assistant", @"\Opera\opera.exe", @"\Opera\launcher.exe" },
                IsSingleProfileRoot = true
            },
            new()
            {
                Key = "OGX",
                Name = "Opera GX",
                ProcessName = "opera",
                ProcessPathFilter = "Opera GX",
                UserDataDir = Path.Combine(roamingApp, @"Opera Software\Opera GX Stable"),
                ExtraLocalCacheDir = Path.Combine(localApp, @"Opera Software\Opera GX Stable"),
                PolicyRegPath = @"SOFTWARE\Policies\Opera Software\Opera GX",
                ExtensionsUrl = "opera://extensions",
                StartupPatterns = new[] { "Opera GX", @"\Opera GX\opera.exe", @"\Opera GX\launcher.exe" },
                IsSingleProfileRoot = true
            }
        };
    }

    public List<BrowserStatus> GetLiveMetrics()
    {
        var list = new List<BrowserStatus>();
        foreach (var b in GetSupportedBrowsers())
        {
            var (procCount, ramMb, prioText) = ReadProcessStats(b);
            bool installed = Directory.Exists(b.UserDataDir) || procCount > 0;

            int? bg = ReadDword(b.PolicyRegPath, "BackgroundModeEnabled");
            int? mem = ReadDword(b.PolicyRegPath, "HighEfficiencyModeEnabled");
            int? cap = ReadDword(b.PolicyRegPath, "DiskCacheSize");
            int? hw = ReadDword(b.PolicyRegPath, "HardwareAccelerationModeEnabled");
            int? quic = ReadDword(b.PolicyRegPath, "QuicAllowed");

            bool aiOff = false;
            if (b.SupportsEdgePolicies)
                aiOff = ReadDword(b.PolicyRegPath, "CopilotPageContext") == 0;
            else if (b.SupportsGoogleAiPolicies)
                aiOff = ReadDword(b.PolicyRegPath, "HelpMeWriteSettings") == 2;

            int startupCount = CountStartupEntries(b);

            list.Add(new BrowserStatus
            {
                Key = b.Key,
                Name = b.Name,
                ProcessName = b.ProcessName,
                IsInstalled = installed,
                ProcessCount = procCount,
                RamMB = ramMb,
                StartupText = startupCount > 0 ? "CÓ" : "SẠCH",
                BgModeText = bg == 0 ? "TẮT" : (bg == 1 ? "BẬT" : "MĐ"),
                MemSaverText = mem == 1 ? "BẬT" : (mem == 0 ? "TẮT" : "MĐ"),
                AiOffText = aiOff ? "TẮT" : "MĐ",
                QuicText = quic == 0 ? "TẮT" : "MĐ",
                CacheCapText = cap == 134217728 ? "128M" : "MĐ",
                HwAccelText = hw == 0 ? "TẮT" : (hw == 1 ? "BẬT" : "MĐ"),
                PriorityText = prioText
            });
        }
        return list;
    }

    public Dictionary<string, double> ScanAllCacheSizes()
    {
        var map = new Dictionary<string, double>();
        foreach (var b in GetSupportedBrowsers())
        {
            map[b.Key] = GetCacheSize(b);
        }
        return map;
    }

    public void ApplyMaxPolicies(IEnumerable<BrowserTarget> targets, bool disableHwAccel, bool gamingTune = false, string dohProvider = "auto")
    {
        foreach (var b in targets)
        {
            using var key = Registry.LocalMachine.CreateSubKey(b.PolicyRegPath, true);
            if (key == null) continue;

            key.SetValue("BackgroundModeEnabled", 0, RegistryValueKind.DWord);
            key.SetValue("NetworkPredictionOptions", 2, RegistryValueKind.DWord);
            key.SetValue("HighEfficiencyModeEnabled", 1, RegistryValueKind.DWord);
            key.SetValue("MemorySaverModeSavings", 2, RegistryValueKind.DWord);
            key.SetValue("BatterySaverModeAvailability", 2, RegistryValueKind.DWord);
            key.SetValue("IntensiveWakeUpThrottlingEnabled", 1, RegistryValueKind.DWord);
            key.SetValue("DiskCacheSize", 134217728, RegistryValueKind.DWord);
            key.SetValue("MediaCacheSize", 67108864, RegistryValueKind.DWord);

            key.SetValue("MetricsReportingEnabled", 0, RegistryValueKind.DWord);
            key.SetValue("UrlKeyedAnonymizedDataCollectionEnabled", 0, RegistryValueKind.DWord);
            key.SetValue("SearchSuggestEnabled", 0, RegistryValueKind.DWord);
            key.SetValue("SpellCheckServiceEnabled", 0, RegistryValueKind.DWord);
            key.SetValue("PromotionsEnabled", 0, RegistryValueKind.DWord);
            key.SetValue("ShoppingListEnabled", 0, RegistryValueKind.DWord);

            if (gamingTune)
                key.SetValue("QuicAllowed", 0, RegistryValueKind.DWord);

            if (b.SupportsGoogleAiPolicies)
            {
                key.SetValue("PrivacySandboxPromptEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("PrivacySandboxAdTopicsEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("PrivacySandboxSiteEnabledAdsEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("HelpMeWriteSettings", 2, RegistryValueKind.DWord);
                key.SetValue("HistorySearchSettings", 2, RegistryValueKind.DWord);
                key.SetValue("TabCompareSettings", 2, RegistryValueKind.DWord);
                key.SetValue("DevToolsGenAiSettings", 2, RegistryValueKind.DWord);
            }
            else if (b.SupportsEdgePolicies)
            {
                key.SetValue("StartupBoostEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("HubsSidebarEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("CopilotPageContext", 0, RegistryValueKind.DWord);
                key.SetValue("EdgeAssetDeliveryServiceEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("EdgeShoppingAssistantEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("NewTabPageContentEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("NewTabPageQuickLinksEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("SpotlightExperiencesAndRecommendationsEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("ShowMicrosoftRewards", 0, RegistryValueKind.DWord);
                key.SetValue("EdgeCollectionsEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("GamerModeEnabled", 0, RegistryValueKind.DWord);
                key.SetValue("SleepingTabsEnabled", 1, RegistryValueKind.DWord);
                key.SetValue("SleepingTabsTimeout", gamingTune ? 60 : 300, RegistryValueKind.DWord);
                key.SetValue("EfficiencyMode", 2, RegistryValueKind.DWord);
            }

            key.SetValue("HardwareAccelerationModeEnabled", disableHwAccel ? 0 : 1, RegistryValueKind.DWord);
        }

        ApplyDohPolicy(targets, dohProvider);
    }

    public void ApplyDohPolicy(IEnumerable<BrowserTarget> targets, string provider)
    {
        foreach (var b in targets)
        {
            using var key = Registry.LocalMachine.CreateSubKey(b.PolicyRegPath, true);
            if (key == null) continue;

            if (provider == "cloudflare")
            {
                key.SetValue("DnsOverHttpsMode", "secure", RegistryValueKind.String);
                key.SetValue("DnsOverHttpsTemplates", "https://chrome.cloudflare-dns.com/dns-query", RegistryValueKind.String);
            }
            else if (provider == "google")
            {
                key.SetValue("DnsOverHttpsMode", "secure", RegistryValueKind.String);
                key.SetValue("DnsOverHttpsTemplates", "https://dns.google/dns-query", RegistryValueKind.String);
            }
            else
            {
                key.SetValue("DnsOverHttpsMode", "automatic", RegistryValueKind.String);
                try { key.DeleteValue("DnsOverHttpsTemplates", false); } catch { }
            }
        }
    }

    public (bool Success, string Message) FlushDns()
    {
        try
        {
            var psi = new ProcessStartInfo("ipconfig.exe", "/flushdns")
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var proc = Process.Start(psi);
            if (proc == null) return (false, "Không chạy được ipconfig /flushdns.");
            proc.WaitForExit(5000);
            return proc.ExitCode == 0
                ? (true, "Đã xả sạch bộ nhớ đệm DNS (flushdns).")
                : (false, $"Lỗi flushdns (mã {proc.ExitCode}).");
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    public int ToggleHwAccel(IEnumerable<BrowserTarget> targets)
    {
        var list = targets.ToList();
        if (list.Count == 0) return 1;
        int? cur = ReadDword(list[0].PolicyRegPath, "HardwareAccelerationModeEnabled");
        int newVal = cur == 0 ? 1 : 0;

        foreach (var b in list)
        {
            using var key = Registry.LocalMachine.CreateSubKey(b.PolicyRegPath, true);
            key?.SetValue("HardwareAccelerationModeEnabled", newVal, RegistryValueKind.DWord);
        }
        return newVal;
    }

    public int ToggleQuicAllowed(IEnumerable<BrowserTarget> targets)
    {
        var list = targets.ToList();
        if (list.Count == 0) return 1;
        int? cur = ReadDword(list[0].PolicyRegPath, "QuicAllowed");
        bool disableQuic = cur != 0;

        foreach (var b in list)
        {
            using var key = Registry.LocalMachine.CreateSubKey(b.PolicyRegPath, true);
            if (key == null) continue;
            if (disableQuic) key.SetValue("QuicAllowed", 0, RegistryValueKind.DWord);
            else try { key.DeleteValue("QuicAllowed", false); } catch { }
        }
        return disableQuic ? 0 : 1;
    }

    public bool HasBackupFile() => File.Exists(BackupFilePath);

    public string GetBackupTimestampText()
    {
        if (!File.Exists(BackupFilePath)) return "Chưa có bản lưu";
        try
        {
            var data = JsonSerializer.Deserialize<RegistryBackupData>(File.ReadAllText(BackupFilePath));
            return string.IsNullOrWhiteSpace(data?.CreatedAt) ? "Đã lưu" : $"Lưu lúc {data.CreatedAt}";
        }
        catch { return "Đã lưu"; }
    }

    public (bool Success, string Message) SaveRegistryBackup(IEnumerable<BrowserTarget> targets)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            var backup = new RegistryBackupData
            {
                CreatedAt = DateTime.Now.ToString("dd/MM HH:mm:ss")
            };

            foreach (var b in targets)
            {
                var entry = new BrowserBackupEntry
                {
                    BrowserKey = b.Key,
                    PolicyRegPath = b.PolicyRegPath
                };

                using (var key = Registry.LocalMachine.OpenSubKey(b.PolicyRegPath, false))
                {
                    if (key != null)
                    {
                        foreach (var name in AllPolicyKeys)
                        {
                            var val = key.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
                            if (val == null) continue;
                            var kind = key.GetValueKind(name);
                            entry.PolicyValues.Add(new RegistryBackupValue
                            {
                                Name = name,
                                Kind = kind.ToString(),
                                Value = val.ToString() ?? string.Empty
                            });
                        }
                    }
                }

                CaptureRunBackup(Registry.CurrentUser, "HKCU", b, entry.RunValues);
                CaptureRunBackup(Registry.LocalMachine, "HKLM", b, entry.RunValues);
                backup.Entries.Add(entry);
            }

            File.WriteAllText(BackupFilePath, JsonSerializer.Serialize(backup, JsonOpts), Encoding.UTF8);
            return (true, $"Đã lưu backup Registry gốc lúc {backup.CreatedAt}.");
        }
        catch (Exception ex) { return (false, $"Lỗi lưu backup: {ex.Message}"); }
    }

    public (bool Success, string Message) RestoreRegistryBackup()
    {
        if (!File.Exists(BackupFilePath))
            return (false, "Chưa có file backup nào để khôi phục.");

        try
        {
            var backup = JsonSerializer.Deserialize<RegistryBackupData>(File.ReadAllText(BackupFilePath));
            if (backup == null || backup.Entries.Count == 0)
                return (false, "File backup rỗng hoặc không hợp lệ.");

            foreach (var entry in backup.Entries)
            {
                using (var key = Registry.LocalMachine.CreateSubKey(entry.PolicyRegPath, true))
                {
                    if (key != null)
                    {
                        var savedMap = entry.PolicyValues.ToDictionary(v => v.Name, v => v, StringComparer.OrdinalIgnoreCase);
                        foreach (var name in AllPolicyKeys)
                        {
                            if (savedMap.TryGetValue(name, out var rv))
                            {
                                if (rv.Kind == "DWord" && int.TryParse(rv.Value, out int iv))
                                    key.SetValue(name, iv, RegistryValueKind.DWord);
                                else if (rv.Kind == "QWord" && long.TryParse(rv.Value, out long lv))
                                    key.SetValue(name, lv, RegistryValueKind.QWord);
                                else if (rv.Kind == "ExpandString")
                                    key.SetValue(name, rv.Value, RegistryValueKind.ExpandString);
                                else
                                    key.SetValue(name, rv.Value, RegistryValueKind.String);
                            }
                            else
                            {
                                try { key.DeleteValue(name, false); } catch { }
                            }
                        }
                    }
                }

                foreach (var runVal in entry.RunValues)
                {
                    var hive = runVal.Hive == "HKLM" ? Registry.LocalMachine : Registry.CurrentUser;
                    try
                    {
                        using var runKey = hive.CreateSubKey(RunSubKey, true);
                        runKey?.SetValue(runVal.Name, runVal.Value, RegistryValueKind.String);
                    }
                    catch { }
                }
            }

            return (true, $"Đã khôi phục nguyên trạng Registry từ bản backup ({backup.CreatedAt}).");
        }
        catch (Exception ex) { return (false, $"Lỗi khôi phục backup: {ex.Message}"); }
    }

    private static void CaptureRunBackup(RegistryKey hive, string hiveName, BrowserTarget b, List<RunBackupValue> targetList)
    {
        try
        {
            using var runKey = hive.OpenSubKey(RunSubKey, false);
            if (runKey == null) return;
            foreach (var valName in runKey.GetValueNames())
            {
                string valData = runKey.GetValue(valName)?.ToString() ?? string.Empty;
                if (IsStartupMatch(b, valName, valData))
                    targetList.Add(new RunBackupValue { Hive = hiveName, Name = valName, Value = valData });
            }
        }
        catch { }
    }

    public List<OptimizationPreset> LoadPresets()
    {
        var defaults = GetDefaultPresets();
        try
        {
            Directory.CreateDirectory(DataDir);
            if (!File.Exists(PresetsFilePath))
            {
                File.WriteAllText(PresetsFilePath, JsonSerializer.Serialize(defaults, JsonOpts), Encoding.UTF8);
                return defaults;
            }
            var loaded = JsonSerializer.Deserialize<List<OptimizationPreset>>(File.ReadAllText(PresetsFilePath));
            return (loaded != null && loaded.Count > 0) ? loaded : defaults;
        }
        catch { return defaults; }
    }

    public void SavePresets(List<OptimizationPreset> presets)
    {
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(PresetsFilePath, JsonSerializer.Serialize(presets, JsonOpts), Encoding.UTF8);
        }
        catch { }
    }

    private static List<OptimizationPreset> GetDefaultPresets() => new()
    {
        new()
        {
            Id = "low_ram",
            DisplayName = "Máy yếu (4–8GB RAM)",
            Description = "Tắt HW-Accel, giới hạn chặt RAM Guard 1000 MB, tự dọn cache khi thoát.",
            DisableHwAccel = true,
            DisableQuic = false,
            LowerPriority = false,
            TrimRam = true,
            RemoveStartup = true,
            CleanCache = true,
            EnableRamGuard = true,
            RamGuardThresholdMB = 1000,
            AutoCleanOnExit = true,
            DohProvider = "auto"
        },
        new()
        {
            Id = "gaming",
            DisplayName = "Gaming / Stream",
            Description = "Giữ HW-Accel mượt video, tắt QUIC ổn định ping, hạ ưu tiên CPU, DoH Cloudflare.",
            DisableHwAccel = false,
            DisableQuic = true,
            LowerPriority = true,
            TrimRam = true,
            RemoveStartup = true,
            CleanCache = false,
            EnableRamGuard = true,
            RamGuardThresholdMB = 1500,
            AutoCleanOnExit = true,
            DohProvider = "cloudflare"
        },
        new()
        {
            Id = "office",
            DisplayName = "Văn phòng / Học tập",
            Description = "Cân bằng độ mượt, tắt chạy ngầm/AI/bloat, dọn cache định kỳ.",
            DisableHwAccel = false,
            DisableQuic = false,
            LowerPriority = false,
            TrimRam = false,
            RemoveStartup = true,
            CleanCache = true,
            EnableRamGuard = false,
            RamGuardThresholdMB = 2000,
            AutoCleanOnExit = false,
            DohProvider = "auto"
        }
    };

    public int RemoveStartupAutoLaunch(IEnumerable<BrowserTarget> targets)
    {
        int removed = 0;
        var targetList = targets.ToList();
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var runKey = hive.OpenSubKey(RunSubKey, true);
                if (runKey == null) continue;
                foreach (var valName in runKey.GetValueNames())
                {
                    string valData = runKey.GetValue(valName)?.ToString() ?? string.Empty;
                    if (targetList.Any(b => IsStartupMatch(b, valName, valData)))
                    {
                        try { runKey.DeleteValue(valName, false); removed++; } catch { }
                    }
                }
            }
            catch { }
        }
        return removed;
    }

    private static int CountStartupEntries(BrowserTarget browser)
    {
        int count = 0;
        foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine })
        {
            try
            {
                using var runKey = hive.OpenSubKey(RunSubKey, false);
                if (runKey == null) continue;
                foreach (var valName in runKey.GetValueNames())
                {
                    string valData = runKey.GetValue(valName)?.ToString() ?? string.Empty;
                    if (IsStartupMatch(browser, valName, valData)) count++;
                }
            }
            catch { }
        }
        return count;
    }

    private static bool IsStartupMatch(BrowserTarget browser, string valueName, string valueData)
    {
        foreach (var pattern in browser.StartupPatterns)
        {
            if (valueName.Contains(pattern, StringComparison.OrdinalIgnoreCase) ||
                valueData.Contains(pattern, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    public (int ProcessCount, double FreedMB) TrimWorkingSet(IEnumerable<BrowserTarget> targets)
    {
        int count = 0;
        long beforeBytes = 0;
        long afterBytes = 0;

        foreach (var b in targets)
        {
            var procs = GetMatchingProcesses(b);
            foreach (var p in procs)
            {
                try
                {
                    beforeBytes += p.WorkingSet64;
                    if (EmptyWorkingSet(p.Handle))
                    {
                        p.Refresh();
                        afterBytes += p.WorkingSet64;
                        count++;
                    }
                    else afterBytes += p.WorkingSet64;
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
        return (count, Math.Round(Math.Max(0, (beforeBytes - afterBytes) / 1048576.0), 1));
    }

    public (int UpdatedCount, string ModeLabel) SetProcessPriority(IEnumerable<BrowserTarget> targets, bool lowerToBelowNormal)
    {
        int updated = 0;
        var prio = lowerToBelowNormal ? ProcessPriorityClass.BelowNormal : ProcessPriorityClass.Normal;
        foreach (var b in targets)
        {
            var procs = GetMatchingProcesses(b);
            foreach (var p in procs)
            {
                try { p.PriorityClass = prio; updated++; }
                catch { }
                finally { p.Dispose(); }
            }
        }
        return (updated, lowerToBelowNormal ? "THẤP (BelowNormal)" : "BÌNH THƯỜNG (Normal)");
    }

    public (int UpdatedCount, string ModeLabel) ToggleProcessPriority(IEnumerable<BrowserTarget> targets)
    {
        var list = targets.ToList();
        bool currentlyLow = false;
        foreach (var b in list)
        {
            var procs = GetMatchingProcesses(b);
            foreach (var p in procs)
            {
                try
                {
                    if (p.PriorityClass == ProcessPriorityClass.BelowNormal || p.PriorityClass == ProcessPriorityClass.Idle)
                        currentlyLow = true;
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
        return SetProcessPriority(list, !currentlyLow);
    }

    public void ResetPolicies(IEnumerable<BrowserTarget> targets)
    {
        foreach (var b in targets)
        {
            using var key = Registry.LocalMachine.OpenSubKey(b.PolicyRegPath, true);
            if (key == null) continue;
            foreach (var name in AllPolicyKeys)
                try { key.DeleteValue(name, false); } catch { }
        }
    }

    public int KillBrowserProcesses(IEnumerable<BrowserTarget> targets)
    {
        int killed = 0;
        foreach (var b in targets)
        {
            var procs = GetMatchingProcesses(b);
            foreach (var p in procs)
            {
                try { p.Kill(); killed++; }
                catch { }
                finally { p.Dispose(); }
            }
        }
        if (killed > 0) Thread.Sleep(400);
        return killed;
    }

    public double CleanCache(BrowserTarget browser, bool closeIfRunning = true)
        => CleanSelectedPaths(browser, CacheSubPaths, ExtraRootCaches, closeIfRunning);

    public double CleanGpuShaderCache(BrowserTarget browser, bool closeIfRunning = true)
        => CleanSelectedPaths(browser, GpuCacheSubPaths, GpuExtraRootCaches, closeIfRunning);

    private double CleanSelectedPaths(BrowserTarget browser, string[] subPaths, string[] rootPaths, bool closeIfRunning)
    {
        bool hasMain = Directory.Exists(browser.UserDataDir);
        bool hasExtra = !string.IsNullOrWhiteSpace(browser.ExtraLocalCacheDir) && Directory.Exists(browser.ExtraLocalCacheDir);
        if (!hasMain && !hasExtra) return 0;

        var procs = GetMatchingProcesses(browser);
        if (procs.Count > 0)
        {
            if (!closeIfRunning)
            {
                foreach (var p in procs) p.Dispose();
                return 0;
            }
            foreach (var p in procs)
            {
                try { p.Kill(); } catch { }
                finally { p.Dispose(); }
            }
            Thread.Sleep(700);
        }

        double freed = 0;
        if (hasMain)
        {
            foreach (var profileDir in GetProfileDirectories(browser))
            {
                foreach (var sub in subPaths)
                    freed += DeleteDirectoryContentsAccurate(Path.Combine(profileDir, sub));
            }
            foreach (var extra in rootPaths)
                freed += DeleteDirectoryContentsAccurate(Path.Combine(browser.UserDataDir, extra));
        }
        if (hasExtra)
        {
            foreach (var sub in subPaths)
                freed += DeleteDirectoryContentsAccurate(Path.Combine(browser.ExtraLocalCacheDir, sub));
            foreach (var extra in rootPaths)
                freed += DeleteDirectoryContentsAccurate(Path.Combine(browser.ExtraLocalCacheDir, extra));
        }
        return freed;
    }

    public List<ProfileStorageItem> ScanProfileStorage(IEnumerable<BrowserTarget> targets)
    {
        var items = new List<ProfileStorageItem>();
        var folderSpecs = new (string SubPath, string Category, bool Safe, string Note)[]
        {
            (@"Service Worker\CacheStorage", "Cache ngoại tuyến", true, "Xóa an toàn — sẽ tải lại khi vào web"),
            (@"Service Worker\ScriptCache", "Script cache", true, "Xóa an toàn"),
            ("Cache", "Cache web", true, "Xóa an toàn"),
            ("Code Cache", "Code Cache JS", true, "Xóa an toàn"),
            ("GPUCache", "Cache GPU/Shader", true, "Xóa an toàn"),
            ("IndexedDB", "Dữ liệu web (IDB)", false, "Cảnh báo: có thể chứa dữ liệu offline Zalo/Discord Web"),
            ("File System", "File tạm web", false, "Cảnh báo: một số web app lưu file tải offline ở đây")
        };

        foreach (var b in targets)
        {
            if (!Directory.Exists(b.UserDataDir)) continue;
            foreach (var profileDir in GetProfileDirectories(b))
            {
                string profName = profileDir == b.UserDataDir ? "Root" : Path.GetFileName(profileDir);
                foreach (var spec in folderSpecs)
                {
                    string path = Path.Combine(profileDir, spec.SubPath);
                    if (!Directory.Exists(path)) continue;
                    double size = GetDirectorySize(path);
                    if (size < 524288) continue;

                    items.Add(new ProfileStorageItem
                    {
                        BrowserKey = b.Key,
                        BrowserName = b.Name,
                        ProfileName = profName,
                        FolderName = spec.SubPath,
                        Category = spec.Category,
                        TotalBytes = size,
                        TotalSizeText = FormatSize(size),
                        FullPath = path,
                        CanSafeClean = spec.Safe,
                        IsDirectory = true,
                        WarningNote = spec.Note
                    });
                }

                foreach (var sqliteFile in new[] { "History", "Favicons" })
                {
                    string filePath = Path.Combine(profileDir, sqliteFile);
                    if (!File.Exists(filePath)) continue;
                    try
                    {
                        double size = new FileInfo(filePath).Length;
                        if (size < 2097152) continue;
                        items.Add(new ProfileStorageItem
                        {
                            BrowserKey = b.Key,
                            BrowserName = b.Name,
                            ProfileName = profName,
                            FolderName = sqliteFile,
                            Category = "SQLite (chỉ xem)",
                            TotalBytes = size,
                            TotalSizeText = FormatSize(size),
                            FullPath = filePath,
                            CanSafeClean = false,
                            IsDirectory = false,
                            WarningNote = "Không tự xóa để bảo vệ lịch sử & icon dấu trang"
                        });
                    }
                    catch { }
                }
            }
        }
        return items.OrderByDescending(i => i.TotalBytes).ToList();
    }

    public double CleanStorageItem(ProfileStorageItem item, BrowserTarget browser)
    {
        if (!item.IsDirectory) return 0;
        var procs = GetMatchingProcesses(browser);
        if (procs.Count > 0)
        {
            foreach (var p in procs)
            {
                try { p.Kill(); } catch { }
                finally { p.Dispose(); }
            }
            Thread.Sleep(600);
        }
        return DeleteDirectoryContentsAccurate(item.FullPath);
    }

    public int OptimizeDesktopShortcuts(IEnumerable<BrowserTarget> targets)
    {
        const string flags = "--process-per-site --disable-logging --disable-breakpad";
        var shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType == null) return 0;
        dynamic shell = Activator.CreateInstance(shellType)!;

        string[] desktops =
        {
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory)
        };

        int updated = 0;
        foreach (var b in targets)
        {
            string exeName = $"\\{b.ProcessName}.exe";
            foreach (var d in desktops)
            {
                if (!Directory.Exists(d)) continue;
                foreach (var lnk in Directory.GetFiles(d, "*.lnk"))
                {
                    try
                    {
                        dynamic sc = shell.CreateShortcut(lnk);
                        string targetPath = sc.TargetPath as string ?? string.Empty;
                        if (!targetPath.EndsWith(exeName, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!string.IsNullOrEmpty(b.ProcessPathFilter) &&
                            !targetPath.Contains(b.ProcessPathFilter, StringComparison.OrdinalIgnoreCase)) continue;
                        if (!string.IsNullOrEmpty(b.ProcessPathExclude) &&
                            targetPath.Contains(b.ProcessPathExclude, StringComparison.OrdinalIgnoreCase)) continue;

                        string args = sc.Arguments as string ?? string.Empty;
                        if (!args.Contains("--process-per-site", StringComparison.OrdinalIgnoreCase))
                        {
                            sc.Arguments = (args + " " + flags).Trim();
                            sc.Save();
                            updated++;
                        }
                    }
                    catch { }
                }
            }
        }
        return updated;
    }

    public List<ExtensionReportItem> ScanExtensions(IEnumerable<BrowserTarget> targets)
    {
        var report = new List<ExtensionReportItem>();
        foreach (var b in targets)
        {
            if (!Directory.Exists(b.UserDataDir)) continue;
            foreach (var profileDir in GetProfileDirectories(b))
            {
                var extDir = Path.Combine(profileDir, "Extensions");
                if (!Directory.Exists(extDir)) continue;

                string profName = profileDir == b.UserDataDir ? "Root" : Path.GetFileName(profileDir);
                var folders = Directory.GetDirectories(extDir)
                    .Where(d => !Path.GetFileName(d).Equals("Temp", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                int countInProfile = folders.Count;
                foreach (var ef in folders)
                {
                    var (extName, isSuspicious, reason) = ReadExtensionManifestInfo(ef);
                    double size = GetDirectorySize(ef);
                    report.Add(new ExtensionReportItem
                    {
                        BrowserKey = b.Key,
                        BrowserName = b.Name,
                        ProfileName = profName,
                        ExtensionId = Path.GetFileName(ef),
                        ExtensionName = extName,
                        ExtensionCount = countInProfile,
                        TotalBytes = size,
                        TotalSizeText = FormatSize(size),
                        ExtensionsFolderPath = ef,
                        ExtensionsPageUrl = b.ExtensionsUrl,
                        IsSuspicious = isSuspicious,
                        SuspiciousReason = reason
                    });
                }
            }
        }
        return report.OrderByDescending(x => x.IsSuspicious).ThenByDescending(x => x.TotalBytes).ToList();
    }

    private static (string Name, bool IsSuspicious, string Reason) ReadExtensionManifestInfo(string extFolder)
    {
        string fallback = Path.GetFileName(extFolder);
        try
        {
            var latestVer = Directory.GetDirectories(extFolder)
                .OrderByDescending(Path.GetFileName)
                .FirstOrDefault();
            if (latestVer == null) return (fallback, false, string.Empty);

            var manifestPath = Path.Combine(latestVer, "manifest.json");
            if (!File.Exists(manifestPath)) return (fallback, false, string.Empty);

            using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var root = doc.RootElement;
            string name = fallback;

            if (root.TryGetProperty("name", out var nameProp))
            {
                string rawName = nameProp.GetString() ?? fallback;
                if (rawName.StartsWith("__MSG_") && rawName.EndsWith("__"))
                {
                    string key = rawName.Substring(6, rawName.Length - 8);
                    foreach (var lang in new[] { "vi", "en", "en_US" })
                    {
                        var msgPath = Path.Combine(latestVer, "_locales", lang, "messages.json");
                        if (!File.Exists(msgPath)) continue;
                        using var msgDoc = JsonDocument.Parse(File.ReadAllText(msgPath));
                        if (msgDoc.RootElement.TryGetProperty(key, out var entry) &&
                            entry.TryGetProperty("message", out var msgVal))
                        {
                            var localized = msgVal.GetString();
                            if (!string.IsNullOrWhiteSpace(localized)) { name = localized; break; }
                        }
                    }
                }
                else if (!string.IsNullOrWhiteSpace(rawName)) name = rawName;
            }

            string lowerName = name.ToLowerInvariant();
            bool isKnownSafe = KnownSafeKeywords.Any(k => lowerName.Contains(k));
            if (isKnownSafe) return (name, false, string.Empty);

            if (SuspiciousKeywords.Any(k => lowerName.Contains(k)))
                return (name, true, "Tên giống tiện ích quảng cáo / đổi công cụ tìm kiếm");

            bool overridesSearch = root.TryGetProperty("chrome_settings_overrides", out var sOv) &&
                                   sOv.ValueKind == JsonValueKind.Object &&
                                   (sOv.TryGetProperty("search_provider", out _) || sOv.TryGetProperty("homepage", out _));
            if (overridesSearch)
                return (name, true, "Thay đổi trang chủ / công cụ tìm kiếm mặc định");

            if (root.TryGetProperty("permissions", out var perms) && perms.ValueKind == JsonValueKind.Array)
            {
                bool hasProxy = perms.EnumerateArray().Any(p => p.ValueKind == JsonValueKind.String && p.GetString() == "proxy");
                if (hasProxy) return (name, true, "Có quyền can thiệp Proxy mạng");
            }

            return (name, false, string.Empty);
        }
        catch { return (fallback, false, string.Empty); }
    }

    public (bool Success, string Message) OpenExtensionsPage(BrowserTarget browser)
    {
        string? exePath = FindBrowserExecutable(browser);
        if (string.IsNullOrWhiteSpace(exePath))
            return (false, $"Không tìm thấy file chạy của {browser.Name}.");

        try
        {
            Process.Start(new ProcessStartInfo(exePath, browser.ExtensionsUrl) { UseShellExecute = true });
            return (true, $"Đã mở {browser.ExtensionsUrl} trên {browser.Name}.");
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    private static string? FindBrowserExecutable(BrowserTarget b)
    {
        var procs = GetMatchingProcesses(b);
        foreach (var p in procs)
        {
            try
            {
                var path = p.MainModule?.FileName;
                if (!string.IsNullOrWhiteSpace(path) && File.Exists(path)) return path;
            }
            catch { }
            finally { p.Dispose(); }
        }

        string exeFile = $"{b.ProcessName}.exe";
        try
        {
            using var appPathKey = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\{exeFile}", false);
            var regPath = appPathKey?.GetValue(null)?.ToString()?.Trim('"');
            if (!string.IsNullOrWhiteSpace(regPath) && File.Exists(regPath) && MatchesFilter(b, regPath))
                return regPath;
        }
        catch { }

        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        var pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);

        string[] candidates = b.Key switch
        {
            "C"   => new[] { Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"), Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"), Path.Combine(local, @"Google\Chrome\Application\chrome.exe") },
            "E"   => new[] { Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"), Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe") },
            "CC"  => new[] { Path.Combine(pf, @"CocCoc\Browser\Application\browser.exe"), Path.Combine(pf86, @"CocCoc\Browser\Application\browser.exe"), Path.Combine(local, @"CocCoc\Browser\Application\browser.exe") },
            "B"   => new[] { Path.Combine(pf, @"BraveSoftware\Brave-Browser\Application\brave.exe"), Path.Combine(local, @"BraveSoftware\Brave-Browser\Application\brave.exe") },
            "O"   => new[] { Path.Combine(local, @"Programs\Opera\opera.exe"), Path.Combine(local, @"Programs\Opera\launcher.exe"), Path.Combine(pf, @"Opera\opera.exe") },
            "OGX" => new[] { Path.Combine(local, @"Programs\Opera GX\opera.exe"), Path.Combine(local, @"Programs\Opera GX\launcher.exe"), Path.Combine(pf, @"Opera GX\opera.exe") },
            _     => Array.Empty<string>()
        };

        return candidates.FirstOrDefault(File.Exists);
    }

    public (bool Success, string PathOrError) ExportHtmlReport(
        IEnumerable<BrowserStatus> browsers,
        IEnumerable<ExtensionReportItem> extensions,
        IEnumerable<ProfileStorageItem> storageItems,
        string compareRam,
        string compareDetail,
        string totalProc,
        string totalRam,
        string totalCache)
    {
        try
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string filePath = Path.Combine(desktop, $"BaoCao_ToiUuTrinhDuyet_{DateTime.Now:yyyyMMdd_HHmm}.html");
            var sb = new StringBuilder();
            sb.AppendLine("<!DOCTYPE html><html lang='vi'><head><meta charset='UTF-8'><title>Báo cáo Tối ưu Trình duyệt - NguyenDong</title>");
            sb.AppendLine("<style>body{background:#070D1A;color:#F1F5F9;font-family:Segoe UI,Arial,sans-serif;padding:28px;max-width:960px;margin:auto}");
            sb.AppendLine(".card{background:#0F172A;border:1px solid #1E293B;border-radius:10px;padding:18px;margin-bottom:16px}");
            sb.AppendLine("h1{color:#22D3EE;margin:0 0 6px}h2{color:#94A3B8;font-size:14px;margin:0 0 12px;text-transform:uppercase}");
            sb.AppendLine(".grid{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}.kpi{font-size:24px;font-weight:700;color:#34D399}");
            sb.AppendLine("table{width:100%;border-collapse:collapse;font-size:13px}th,td{padding:9px;border-bottom:1px solid #1E293B;text-align:left}th{color:#94A3B8;font-size:11px}");
            sb.AppendLine(".warn{color:#FBBF24;font-weight:600}.bad{color:#FB7185;font-weight:600}.ok{color:#34D399;font-weight:600}");
            sb.AppendLine(".footer{text-align:center;color:#64748B;font-size:12px;margin-top:20px}</style></head><body>");

            sb.AppendLine($"<div class='card'><h1>NGUYENDONG BROWSER OPTIMIZER v4.5</h1><div>Thời gian báo cáo: {DateTime.Now:dd/MM/yyyy HH:mm}</div></div>");
            sb.AppendLine($"<div class='grid'><div class='card'><h2>Tổng tiến trình</h2><div class='kpi'>{WebUtility.HtmlEncode(totalProc)}</div></div>");
            sb.AppendLine($"<div class='card'><h2>Tổng RAM</h2><div class='kpi'>{WebUtility.HtmlEncode(totalRam)}</div></div>");
            sb.AppendLine($"<div class='card'><h2>Tổng Cache</h2><div class='kpi'>{WebUtility.HtmlEncode(totalCache)}</div></div></div>");
            sb.AppendLine($"<div class='card'><h2>So sánh Trước / Sau</h2><div class='kpi'>{WebUtility.HtmlEncode(compareRam)}</div><div>{WebUtility.HtmlEncode(compareDetail)}</div></div>");

            sb.AppendLine("<div class='card'><h2>Chi tiết trình duyệt</h2><table><tr><th>Trình duyệt</th><th>Trạng thái</th><th>Proc</th><th>RAM</th><th>Cache</th><th>Startup</th><th>BG</th><th>MEM</th><th>AI</th><th>QUIC</th><th>HW</th><th>Ưu tiên</th></tr>");
            foreach (var b in browsers)
            {
                sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(b.Name)}</td><td>{WebUtility.HtmlEncode(b.InstallStatusText)}</td><td>{b.ProcessCount}</td><td>{b.RamMB:N0} MB</td><td>{WebUtility.HtmlEncode(b.CacheText)}</td><td>{WebUtility.HtmlEncode(b.StartupText)}</td><td>{WebUtility.HtmlEncode(b.BgModeText)}</td><td>{WebUtility.HtmlEncode(b.MemSaverText)}</td><td>{WebUtility.HtmlEncode(b.AiOffText)}</td><td>{WebUtility.HtmlEncode(b.QuicText)}</td><td>{WebUtility.HtmlEncode(b.HwAccelText)}</td><td>{WebUtility.HtmlEncode(b.PriorityText)}</td></tr>");
            }
            sb.AppendLine("</table></div>");

            var extList = extensions.Take(20).ToList();
            if (extList.Count > 0)
            {
                sb.AppendLine("<div class='card'><h2>Top Extensions</h2><table><tr><th>Trình duyệt</th><th>Profile</th><th>Tên Extension</th><th>Dung lượng</th><th>Mức</th><th>Ghi chú</th></tr>");
                foreach (var e in extList)
                {
                    string cls = e.IsSuspicious ? "bad" : (e.IsHeavy ? "warn" : "ok");
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(e.BrowserName)}</td><td>{WebUtility.HtmlEncode(e.ProfileName)}</td><td>{WebUtility.HtmlEncode(e.ExtensionName)}</td><td>{WebUtility.HtmlEncode(e.TotalSizeText)}</td><td class='{cls}'>{WebUtility.HtmlEncode(e.LevelText)}</td><td>{WebUtility.HtmlEncode(e.SuspiciousReason)}</td></tr>");
                }
                sb.AppendLine("</table></div>");
            }

            var storList = storageItems.Take(15).ToList();
            if (storList.Count > 0)
            {
                sb.AppendLine("<div class='card'><h2>Dung lượng sâu Profile</h2><table><tr><th>Trình duyệt</th><th>Profile</th><th>Thư mục</th><th>Loại</th><th>Dung lượng</th></tr>");
                foreach (var s in storList)
                    sb.AppendLine($"<tr><td>{WebUtility.HtmlEncode(s.BrowserName)}</td><td>{WebUtility.HtmlEncode(s.ProfileName)}</td><td>{WebUtility.HtmlEncode(s.FolderName)}</td><td>{WebUtility.HtmlEncode(s.Category)}</td><td>{WebUtility.HtmlEncode(s.TotalSizeText)}</td></tr>");
                sb.AppendLine("</table></div>");
            }

            sb.AppendLine("<div class='footer'>Hỗ trợ tối ưu PC/Game: Fb NguyenDong | Discord: https://discord.gg/cNtpssxgY</div></body></html>");
            File.WriteAllText(filePath, sb.ToString(), new UTF8Encoding(true));
            Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
            return (true, filePath);
        }
        catch (Exception ex) { return (false, ex.Message); }
    }

    public void OpenFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return;
        string target = File.Exists(path) ? Path.GetDirectoryName(path) ?? string.Empty : path;
        if (!Directory.Exists(target)) return;
        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{target}\"") { UseShellExecute = true });
    }

    public bool IsScheduledTaskExists()
    {
        var (exitCode, _) = RunSchtasks($"/Query /TN \"{ScheduledTaskName}\"");
        return exitCode == 0;
    }

    public (bool Success, string Message) CreateWeeklyCleanupTask()
    {
        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
            return (false, "Không xác định được đường dẫn file .exe.");

        string args = $"/Create /F /SC WEEKLY /D SUN /ST 09:00 /RL HIGHEST /TN \"{ScheduledTaskName}\" /TR \"\\\"{exePath}\\\" -Silent\"";
        var (exitCode, output) = RunSchtasks(args);
        return exitCode == 0
            ? (true, "Đã tạo lịch dọn cache ngầm (Chủ nhật 09:00 hàng tuần).")
            : (false, $"Tạo lịch thất bại (mã {exitCode}): {output.Trim()}");
    }

    public (bool Success, string Message) DeleteWeeklyCleanupTask()
    {
        var (exitCode, output) = RunSchtasks($"/Delete /F /TN \"{ScheduledTaskName}\"");
        return exitCode == 0
            ? (true, "Đã xóa lịch tự dọn cache hàng tuần.")
            : (false, $"Xóa lịch thất bại (mã {exitCode}): {output.Trim()}");
    }

    public static string FormatSize(double bytes)
    {
        if (bytes >= 1073741824.0) return $"{bytes / 1073741824.0:N2} GB";
        if (bytes >= 1048576.0) return $"{bytes / 1048576.0:N1} MB";
        if (bytes >= 1024.0) return $"{bytes / 1024.0:N0} KB";
        return $"{bytes:N0} B";
    }

    private static (int ExitCode, string Output) RunSchtasks(string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo("schtasks.exe", arguments)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            using var proc = Process.Start(psi);
            if (proc == null) return (-1, "Không khởi động được schtasks.exe");
            string stdout = proc.StandardOutput.ReadToEnd();
            string stderr = proc.StandardError.ReadToEnd();
            proc.WaitForExit(5000);
            return (proc.ExitCode, string.IsNullOrWhiteSpace(stderr) ? stdout : stderr);
        }
        catch (Exception ex) { return (-1, ex.Message); }
    }

    private static List<Process> GetMatchingProcesses(BrowserTarget b)
    {
        var matched = new List<Process>();
        var procs = Process.GetProcessesByName(b.ProcessName);
        foreach (var p in procs)
        {
            if (string.IsNullOrEmpty(b.ProcessPathFilter) && string.IsNullOrEmpty(b.ProcessPathExclude))
            {
                matched.Add(p);
                continue;
            }
            try
            {
                string fileName = p.MainModule?.FileName ?? string.Empty;
                if (MatchesFilter(b, fileName)) matched.Add(p);
                else p.Dispose();
            }
            catch { p.Dispose(); }
        }
        return matched;
    }

    private static bool MatchesFilter(BrowserTarget b, string filePath)
    {
        if (string.IsNullOrEmpty(filePath)) return false;
        if (!string.IsNullOrEmpty(b.ProcessPathFilter) &&
            !filePath.Contains(b.ProcessPathFilter, StringComparison.OrdinalIgnoreCase)) return false;
        if (!string.IsNullOrEmpty(b.ProcessPathExclude) &&
            filePath.Contains(b.ProcessPathExclude, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    private static (int Count, double RamMB, string PriorityText) ReadProcessStats(BrowserTarget b)
    {
        var procs = GetMatchingProcesses(b);
        int count = procs.Count;
        double totalBytes = 0;
        int lowCount = 0;
        foreach (var p in procs)
        {
            try
            {
                totalBytes += p.WorkingSet64;
                if (p.PriorityClass == ProcessPriorityClass.BelowNormal || p.PriorityClass == ProcessPriorityClass.Idle)
                    lowCount++;
            }
            catch { }
            finally { p.Dispose(); }
        }
        string prioText = count == 0 ? "-" : (lowCount > 0 ? "THẤP" : "TB");
        return (count, count > 0 ? Math.Round(totalBytes / 1048576.0, 0) : 0, prioText);
    }

    private static IEnumerable<string> GetProfileDirectories(BrowserTarget b)
    {
        if (!Directory.Exists(b.UserDataDir)) return Enumerable.Empty<string>();
        try
        {
            var found = Directory.GetDirectories(b.UserDataDir)
                .Where(d =>
                {
                    var name = Path.GetFileName(d);
                    return name.Equals("Default", StringComparison.OrdinalIgnoreCase) ||
                           name.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase);
                }).ToList();

            if (found.Count == 0 && b.IsSingleProfileRoot)
                found.Add(b.UserDataDir);

            return found;
        }
        catch { return Enumerable.Empty<string>(); }
    }

    private static double GetCacheSize(BrowserTarget b)
    {
        double total = 0;
        if (Directory.Exists(b.UserDataDir))
        {
            foreach (var profileDir in GetProfileDirectories(b))
            {
                foreach (var sub in CacheSubPaths)
                    total += GetDirectorySize(Path.Combine(profileDir, sub));
            }
            foreach (var extra in ExtraRootCaches)
                total += GetDirectorySize(Path.Combine(b.UserDataDir, extra));
        }
        if (!string.IsNullOrWhiteSpace(b.ExtraLocalCacheDir) && Directory.Exists(b.ExtraLocalCacheDir))
        {
            foreach (var sub in CacheSubPaths)
                total += GetDirectorySize(Path.Combine(b.ExtraLocalCacheDir, sub));
            foreach (var extra in ExtraRootCaches)
                total += GetDirectorySize(Path.Combine(b.ExtraLocalCacheDir, extra));
        }
        return total;
    }

    private static double GetDirectorySize(string path)
    {
        if (!Directory.Exists(path)) return 0;
        double sum = 0;
        try
        {
            foreach (var file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
                try { sum += new FileInfo(file).Length; } catch { }
        }
        catch { }
        return sum;
    }

    private static double DeleteDirectoryContentsAccurate(string path)
    {
        if (!Directory.Exists(path)) return 0;
        double freed = 0;
        try
        {
            foreach (var file in Directory.GetFiles(path))
            {
                try
                {
                    long len = new FileInfo(file).Length;
                    File.Delete(file);
                    freed += len;
                }
                catch { }
            }
            foreach (var dir in Directory.GetDirectories(path))
            {
                freed += DeleteDirectoryContentsAccurate(dir);
                try { Directory.Delete(dir, false); } catch { }
            }
        }
        catch { }
        return freed;
    }

    private static int? ReadDword(string subPath, string valueName)
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(subPath, false);
            var val = key?.GetValue(valueName);
            return val is int i ? i : null;
        }
        catch { return null; }
    }
}
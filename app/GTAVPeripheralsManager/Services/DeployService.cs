using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using GTAVPeripheralsManager.Models;
using Microsoft.Win32;

namespace GTAVPeripheralsManager.Services;

public sealed class PackageEntryInfo
{
    public string ZipEntryPath { get; init; } = "";
    public string SourcePath { get; init; } = "";
    public string Category { get; init; } = "";
    public bool Exists { get; init; }
    public long SizeBytes { get; init; }
    public string StatusText => Exists ? $"{SizeBytes:N0} B" : "MISSING";
}

public sealed class DeployService
{
    public string ProjectRoot { get; }
    public bool IsStandaloneMode { get; }
    public string ActiveConfigDir { get; }

    public string PeripheralsIniPath => Path.Combine(ActiveConfigDir, "GTAV_Peripherals.ini");
    public string HotasIniPath => Path.Combine(ActiveConfigDir, "GTAV_HOTAS.ini");
    public string ManualTransmissionConfigDir => Path.Combine(ActiveConfigDir, "ManualTransmission");
    public string AppSettingsPath => Path.Combine(ActiveConfigDir, "app_settings.json");

    public string PeripheralsAsiPath { get; }
    public string HotasTesterPath { get; }
    public string HotasBuildBat => Path.Combine(ProjectRoot, "mods", "hotas", "build.bat");
    public string GearsAssetsDir { get; }
    public string GearsBuildBat => Path.Combine(ProjectRoot, "mods", "wheel", "build_gears.bat");
    public string OpenXrBuildBat => Path.Combine(ProjectRoot, "mods", "openxr_recenter", "build_recenter_layer.bat");
    public string OpenXrDllPath { get; }
    public string OpenXrJsonPath { get; }
    public string PublishSingleExeBat => Path.Combine(ProjectRoot, "publish_single_exe.bat");
    public string StandaloneExePath => Path.Combine(DistDir, "GTAV_Peripherals_Setup.exe");
    public string DistDir => IsStandaloneMode ? Path.Combine(AppContext.BaseDirectory, "dist") : Path.Combine(ProjectRoot, "dist");

    public DeployService()
    {
        string? repoRoot = TryFindRepoRoot();
        if (repoRoot != null)
        {
            IsStandaloneMode = false;
            ProjectRoot = repoRoot;
            ActiveConfigDir = Path.Combine(repoRoot, "config");
            PeripheralsAsiPath = Path.Combine(repoRoot, "mods", "peripherals", "GTAV_Peripherals.asi");
            HotasTesterPath = Path.Combine(repoRoot, "mods", "hotas", "build", "HOTAS_InputTester.exe");
            GearsAssetsDir = Path.Combine(repoRoot, "mods", "wheel", "assets", "ManualTransmission");
            OpenXrDllPath = Path.Combine(repoRoot, "mods", "openxr_recenter", "build", "gtavxr_wheel_recenter.dll");
            OpenXrJsonPath = Path.Combine(repoRoot, "mods", "openxr_recenter", "build", "gtavxr_wheel_recenter.json");
        }
        else
        {
            IsStandaloneMode = true;
            ProjectRoot = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string payloadDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GTAV_Peripherals", "payload_cache");
            Directory.CreateDirectory(payloadDir);
            ExtractEmbeddedResources(payloadDir);

            // Writable folder for the user's generated INIs (prefer beside the standalone EXE if writable)
            ActiveConfigDir = ChooseWritableConfigDir();
            SeedMissingUserConfigs(ActiveConfigDir, Path.Combine(payloadDir, "defaults"));

            PeripheralsAsiPath = Path.Combine(payloadDir, "asi", "GTAV_Peripherals.asi");
            HotasTesterPath = Path.Combine(payloadDir, "asi", "HOTAS_InputTester.exe");
            GearsAssetsDir = Path.Combine(payloadDir, "mtassets");
            OpenXrDllPath = Path.Combine(payloadDir, "openxr", "gtavxr_wheel_recenter.dll");
            OpenXrJsonPath = Path.Combine(payloadDir, "openxr", "gtavxr_wheel_recenter.json");
        }
    }

    private static string? TryFindRepoRoot()
    {
        foreach (string seed in new[] { AppContext.BaseDirectory, Environment.CurrentDirectory })
        {
            if (string.IsNullOrWhiteSpace(seed)) continue;
            var dir = new DirectoryInfo(Path.GetFullPath(seed));
            while (dir != null)
            {
                if ((File.Exists(Path.Combine(dir.FullName, "config", "GTAV_Peripherals.ini")) ||
                     File.Exists(Path.Combine(dir.FullName, "config", "GTAV_HOTAS.ini"))) &&
                    Directory.Exists(Path.Combine(dir.FullName, "mods", "hotas")))
                {
                    return dir.FullName;
                }
                dir = dir.Parent;
            }
        }
        return null;
    }

    private static string ChooseWritableConfigDir()
    {
        string localCandidate = Path.Combine(AppContext.BaseDirectory, "GTAV_Peripherals_Config");
        try
        {
            Directory.CreateDirectory(localCandidate);
            string probe = Path.Combine(localCandidate, ".write_test");
            File.WriteAllText(probe, "ok");
            File.Delete(probe);
            return localCandidate;
        }
        catch
        {
            string fallback = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "GTAV_Peripherals", "Config");
            Directory.CreateDirectory(fallback);
            return fallback;
        }
    }

    private static void ExtractEmbeddedResources(string destRoot)
    {
        var asm = Assembly.GetExecutingAssembly();
        const string prefix = "EmbeddedPayload/";
        foreach (string rawName in asm.GetManifestResourceNames())
        {
            string norm = rawName.Replace('\\', '/');
            if (!norm.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
            string rel = norm[prefix.Length..].TrimStart('/');
            if (string.IsNullOrWhiteSpace(rel)) continue;

            string outPath = Path.Combine(destRoot, rel.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);

            using Stream? s = asm.GetManifestResourceStream(rawName);
            if (s == null) continue;
            using var fs = new FileStream(outPath, FileMode.Create, FileAccess.Write, FileShare.None);
            s.CopyTo(fs);
        }
    }

    private static void SeedMissingUserConfigs(string configDir, string defaultsDir)
    {
        if (!Directory.Exists(defaultsDir)) return;
        Directory.CreateDirectory(configDir);
        Directory.CreateDirectory(Path.Combine(configDir, "ManualTransmission"));

        foreach (string src in Directory.EnumerateFiles(defaultsDir, "*", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(defaultsDir, src);
            string dst = Path.Combine(configDir, rel);
            if (!File.Exists(dst))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                File.Copy(src, dst, overwrite: false);
            }
        }
    }

    public List<PackageEntryInfo> BuildManifest()
    {
        var list = new List<PackageEntryInfo>();

        void Add(string entry, string src, string cat)
        {
            bool exists = File.Exists(src);
            long len = exists ? new FileInfo(src).Length : 0;
            list.Add(new PackageEntryInfo
            {
                ZipEntryPath = entry.Replace('\\', '/'),
                SourcePath = src,
                Category = cat,
                Exists = exists,
                SizeBytes = len
            });
        }

        Add("GTAV_Peripherals.asi", PeripheralsAsiPath, "Unified ASI");
        Add("GTAV_Peripherals.ini", PeripheralsIniPath, "Unified Config");

        string[] mtInis = { "settings_wheel.ini", "settings_general.ini", "settings_controls.ini", "settings_menu.ini" };
        foreach (string ini in mtInis)
            Add($"ManualTransmission/{ini}", Path.Combine(ManualTransmissionConfigDir, ini), "Wheel Config");

        if (Directory.Exists(GearsAssetsDir))
        {
            foreach (string file in Directory.EnumerateFiles(GearsAssetsDir, "*", SearchOption.AllDirectories).OrderBy(p => p))
            {
                string ext = Path.GetExtension(file).ToLowerInvariant();
                if (ext is ".ini" or ".log") continue;
                string rel = Path.GetRelativePath(GearsAssetsDir, file).Replace('\\', '/');
                Add($"ManualTransmission/{rel}", file, "Wheel Assets");
            }
        }

        return list;
    }

    public (bool Ok, string OutputZipPath, string Summary) PackageAndDeploy(AppSettings settings, Action<string>? log = null)
    {
        var manifest = BuildManifest();
        var missing = manifest.Where(m => !m.Exists).ToList();
        if (missing.Count > 0)
        {
            foreach (var m in missing)
                log?.Invoke($"MISSING: {m.ZipEntryPath} ({m.SourcePath})");
            return (false, "", $"Cannot package: {missing.Count} required file(s) missing.");
        }

        string zipName = string.IsNullOrWhiteSpace(settings.ZipFileName) ? "GTAV_Peripherals.zip" : settings.ZipFileName.Trim();
        if (!zipName.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) zipName += ".zip";

        string deployDir = string.IsNullOrWhiteSpace(settings.DeployFolder)
            ? AppSettings.DefaultDeployFolder
            : settings.DeployFolder.Trim();

        Directory.CreateDirectory(deployDir);
        Directory.CreateDirectory(DistDir);

        string distZip = Path.Combine(DistDir, zipName);
        string deployZip = Path.Combine(deployDir, zipName);
        string tempZip = distZip + ".tmp";

        if (File.Exists(tempZip)) File.Delete(tempZip);
        using (var fs = new FileStream(tempZip, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (var item in manifest)
                zip.CreateEntryFromFile(item.SourcePath, item.ZipEntryPath, CompressionLevel.Optimal);
        }

        File.Move(tempZip, distZip, overwrite: true);
        if (!string.Equals(Path.GetFullPath(distZip), Path.GetFullPath(deployZip), StringComparison.OrdinalIgnoreCase))
            File.Copy(distZip, deployZip, overwrite: true);

        long zipBytes = new FileInfo(deployZip).Length;
        log?.Invoke($"Packaged {manifest.Count} files -> {deployZip} ({zipBytes:N0} bytes)");
        if (!string.Equals(Path.GetFullPath(distZip), Path.GetFullPath(deployZip), StringComparison.OrdinalIgnoreCase))
            log?.Invoke($"Mirrored copy -> {distZip}");

        SyncOpenXrAndProfile(settings, log);

        return (true, deployZip, $"Deployed {manifest.Count} files ({zipBytes:N0} B) to {deployZip}");
    }

    public (bool Ok, string Summary) InstallDirectlyToFolder(string targetFolder, AppSettings settings, Action<string>? log = null)
    {
        if (string.IsNullOrWhiteSpace(targetFolder))
            return (false, "Target installation folder cannot be empty.");

        var manifest = BuildManifest();
        var missing = manifest.Where(m => !m.Exists).ToList();
        if (missing.Count > 0)
        {
            foreach (var m in missing)
                log?.Invoke($"MISSING: {m.ZipEntryPath} ({m.SourcePath})");
            return (false, $"Cannot install: {missing.Count} required file(s) missing.");
        }

        Directory.CreateDirectory(targetFolder);
        foreach (string legacy in new[] { "Gears.asi", "GTAV_HOTAS.asi" })
        {
            string oldPath = Path.Combine(targetFolder, legacy);
            if (File.Exists(oldPath))
            {
                try
                {
                    File.Delete(oldPath);
                    log?.Invoke($"Removed deprecated legacy ASI: {oldPath}");
                }
                catch (Exception ex)
                {
                    log?.Invoke($"WARN: Could not remove deprecated {legacy}: {ex.Message}");
                }
            }
        }

        int copied = 0;
        foreach (var item in manifest)
        {
            string dst = Path.Combine(targetFolder, item.ZipEntryPath.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
            File.Copy(item.SourcePath, dst, overwrite: true);
            copied++;
        }

        log?.Invoke($"Installed {copied} files (ASIs + generated INIs + assets) -> {targetFolder}");
        SyncOpenXrAndProfile(settings, log);
        return (true, $"Installed {copied} files directly into {targetFolder}");
    }

    public static string? AutoDetectGtaVFolder()
    {
        var candidates = new List<string>
        {
            @"C:\Program Files (x86)\Steam\steamapps\common\Grand Theft Auto V",
            @"C:\Program Files\Epic Games\GTAV",
            @"D:\Epic Games\GTAV",
            @"C:\Program Files\Rockstar Games\Grand Theft Auto V",
            @"D:\Program Files\Rockstar Games\Grand Theft Auto V",
            @"D:\Games\GTAV",
            @"D:\SteamLibrary\steamapps\common\Grand Theft Auto V",
            @"E:\SteamLibrary\steamapps\common\Grand Theft Auto V",
        };

        try
        {
            using var rk = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Rockstar Games\Grand Theft Auto V");
            if (rk?.GetValue("InstallFolder") is string s && !string.IsNullOrWhiteSpace(s))
                candidates.Insert(0, s);
            using var steam = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
            if (steam?.GetValue("InstallPath") is string sp && !string.IsNullOrWhiteSpace(sp))
                candidates.Insert(0, Path.Combine(sp, "steamapps", "common", "Grand Theft Auto V"));
        }
        catch
        {
            // Ignore registry lookup issues
        }

        foreach (string dir in candidates)
        {
            if (Directory.Exists(dir) && File.Exists(Path.Combine(dir, "GTA5.exe")))
                return dir;
        }
        return null;
    }

    private void SyncOpenXrAndProfile(AppSettings settings, Action<string>? log)
    {
        bool isFlatScreen = settings.PlayMode.Contains("Flat", StringComparison.OrdinalIgnoreCase);
        if (!isFlatScreen && File.Exists(OpenXrDllPath) && File.Exists(OpenXrJsonPath))
        {
            string distOxr = Path.Combine(DistDir, "OpenXR_Layer");
            Directory.CreateDirectory(distOxr);
            File.Copy(OpenXrDllPath, Path.Combine(distOxr, "gtavxr_wheel_recenter.dll"), overwrite: true);
            File.Copy(OpenXrJsonPath, Path.Combine(distOxr, "gtavxr_wheel_recenter.json"), overwrite: true);

            // Install to permanent per-user OpenXR folder and register in HKCU (no admin required)
            try
            {
                string userOxrDir = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "GTAV_Peripherals", "OpenXR");
                Directory.CreateDirectory(userOxrDir);
                string dstDll = Path.Combine(userOxrDir, "gtavxr_wheel_recenter.dll");
                string dstJson = Path.Combine(userOxrDir, "gtavxr_wheel_recenter.json");
                File.Copy(OpenXrDllPath, dstDll, overwrite: true);
                File.Copy(OpenXrJsonPath, dstJson, overwrite: true);

                using var key = Registry.CurrentUser.CreateSubKey(@"SOFTWARE\Khronos\OpenXR\1\ApiLayers\Implicit");
                if (key != null)
                {
                    foreach (string name in key.GetValueNames())
                    {
                        if (name.EndsWith("gtavxr_wheel_recenter.json", StringComparison.OrdinalIgnoreCase) &&
                            !string.Equals(name, dstJson, StringComparison.OrdinalIgnoreCase) &&
                            !File.Exists(name))
                        {
                            key.DeleteValue(name, throwOnMissingValue: false);
                        }
                    }
                    key.SetValue(dstJson, 0, RegistryValueKind.DWord);
                    log?.Invoke($"Registered OpenXR HUD + Recenter + Camera Layer -> {dstJson} (HKCU)");
                }
            }
            catch (Exception ex)
            {
                log?.Invoke($"WARN: Could not register per-user OpenXR Layer: {ex.Message}");
            }

            if (settings.SyncOpenXrLayer && !string.IsNullOrWhiteSpace(settings.OpenXrLayerFolder))
            {
                try
                {
                    string oxrDir = settings.OpenXrLayerFolder.Trim();
                    Directory.CreateDirectory(oxrDir);
                    File.Copy(OpenXrDllPath, Path.Combine(oxrDir, "gtavxr_wheel_recenter.dll"), overwrite: true);
                    File.Copy(OpenXrJsonPath, Path.Combine(oxrDir, "gtavxr_wheel_recenter.json"), overwrite: true);
                    log?.Invoke($"Synced OpenXR R3+L3 Recenter Layer -> {oxrDir}");
                }
                catch (Exception ex)
                {
                    log?.Invoke($"WARN: Could not sync OpenXR Layer folder (may be in use by game): {ex.Message}");
                }
            }
        }
        else if (isFlatScreen)
        {
            log?.Invoke("Flat-Screen Mode active: skipping OpenXR R3+L3 layer sync.");
        }

        if (settings.SyncProfileIni && !string.IsNullOrWhiteSpace(settings.ProfileIniFolder))
        {
            string profDir = settings.ProfileIniFolder.Trim();
            string profMtDir = Path.Combine(profDir, "ManualTransmission");
            Directory.CreateDirectory(profDir);
            Directory.CreateDirectory(profMtDir);

            if (File.Exists(PeripheralsIniPath))
                File.Copy(PeripheralsIniPath, Path.Combine(profDir, "GTAV_Peripherals.ini"), overwrite: true);
            foreach (string ini in new[] { "settings_wheel.ini", "settings_general.ini", "settings_controls.ini", "settings_menu.ini" })
            {
                string src = Path.Combine(ManualTransmissionConfigDir, ini);
                if (File.Exists(src)) File.Copy(src, Path.Combine(profMtDir, ini), overwrite: true);
            }
            log?.Invoke($"Synced live INI files -> {profDir}");
        }
    }

    public static async Task<int> RunBatchAsync(string batPath, Action<string> onLine)
    {
        if (!File.Exists(batPath))
        {
            onLine($"ERROR: Batch file not found: {batPath}");
            return 1;
        }

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"\"{batPath}\"\"",
            WorkingDirectory = Path.GetDirectoryName(batPath)!,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using var proc = new Process { StartInfo = psi };
        proc.OutputDataReceived += (_, e) => { if (e.Data != null) onLine(e.Data); };
        proc.ErrorDataReceived += (_, e) => { if (e.Data != null) onLine($"[ERR] {e.Data}"); };

        onLine($"> {batPath}");
        proc.Start();
        proc.BeginOutputReadLine();
        proc.BeginErrorReadLine();
        await proc.WaitForExitAsync();
        onLine($"Exit code: {proc.ExitCode}");
        return proc.ExitCode;
    }
}

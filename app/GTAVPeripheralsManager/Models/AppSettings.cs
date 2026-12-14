using System;
using System.IO;
using System.Text.Json;

namespace GTAVPeripheralsManager.Models;

public sealed class AppSettings : ObservableObject
{
    public static string[] PlayModeOptions { get; } = { "VR (GTAVXR)", "Flat-Screen (Non-VR)" };

    public static string DefaultDeployFolder => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);

    private string _playMode = "VR (GTAVXR)";
    public string PlayMode { get => _playMode; set => SetField(ref _playMode, value); }

    private string _gtaVGameFolder = "";
    public string GtaVGameFolder { get => _gtaVGameFolder; set => SetField(ref _gtaVGameFolder, value); }

    private string _deployFolder = DefaultDeployFolder;
    public string DeployFolder { get => _deployFolder; set => SetField(ref _deployFolder, value); }

    private string _zipFileName = "GTAV_Peripherals.zip";
    public string ZipFileName { get => _zipFileName; set => SetField(ref _zipFileName, value); }

    private bool _syncProfileIni;
    public bool SyncProfileIni { get => _syncProfileIni; set => SetField(ref _syncProfileIni, value); }

    private string _profileIniFolder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GTAVXR", "Suite", "profiles", "263a6250e4234bbc", "asi");
    public string ProfileIniFolder { get => _profileIniFolder; set => SetField(ref _profileIniFolder, value); }

    private bool _syncOpenXrLayer = false;
    public bool SyncOpenXrLayer { get => _syncOpenXrLayer; set => SetField(ref _syncOpenXrLayer, value); }

    private string _openXrLayerFolder = "";
    public string OpenXrLayerFolder { get => _openXrLayerFolder; set => SetField(ref _openXrLayerFolder, value); }

    private bool _firstRunCompleted;
    public bool FirstRunCompleted { get => _firstRunCompleted; set => SetField(ref _firstRunCompleted, value); }

    private string _lastDeviceSignature = "";
    public string LastDeviceSignature { get => _lastDeviceSignature; set => SetField(ref _lastDeviceSignature, value); }

    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    public static AppSettings Load(string path)
    {
        if (File.Exists(path))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), JsonOpts);
                if (loaded != null)
                {
                    if (string.IsNullOrWhiteSpace(loaded.DeployFolder))
                        loaded.DeployFolder = DefaultDeployFolder;
                    return loaded;
                }
            }
            catch
            {
                // Fall back to defaults if JSON is malformed
            }
        }
        return new AppSettings();
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, JsonOpts));
    }
}

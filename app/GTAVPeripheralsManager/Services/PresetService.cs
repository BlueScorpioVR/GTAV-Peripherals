using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace GTAVPeripheralsManager.Services;

public sealed class HardwarePresetDto
{
    public string Name { get; set; } = "";
    public string CreatedUtc { get; set; } = "";
    public string PlayMode { get; set; } = "VR (GTAVXR)";
    public Dictionary<string, string> Files { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class PresetService
{
    private static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };

    private static IEnumerable<(string Key, string Path)> EnumerateIniFiles(DeployService deploy)
    {
        yield return ("GTAV_Peripherals.ini", deploy.PeripheralsIniPath);
        yield return ("GTAV_HOTAS.ini", deploy.HotasIniPath);
        yield return ("ManualTransmission/settings_wheel.ini", Path.Combine(deploy.ManualTransmissionConfigDir, "settings_wheel.ini"));
        yield return ("ManualTransmission/settings_general.ini", Path.Combine(deploy.ManualTransmissionConfigDir, "settings_general.ini"));
        yield return ("ManualTransmission/settings_controls.ini", Path.Combine(deploy.ManualTransmissionConfigDir, "settings_controls.ini"));
        yield return ("ManualTransmission/settings_menu.ini", Path.Combine(deploy.ManualTransmissionConfigDir, "settings_menu.ini"));
    }

    public static void ExportPreset(string path, DeployService deploy, string playMode)
    {
        var dto = new HardwarePresetDto
        {
            Name = Path.GetFileNameWithoutExtension(path),
            CreatedUtc = DateTime.UtcNow.ToString("O"),
            PlayMode = playMode
        };

        foreach (var (key, filePath) in EnumerateIniFiles(deploy))
        {
            if (File.Exists(filePath))
                dto.Files[key] = File.ReadAllText(filePath);
        }

        string json = JsonSerializer.Serialize(dto, JsonOpts);
        File.WriteAllText(path, json);
    }

    public static string? ImportPreset(string path, DeployService deploy)
    {
        string json = File.ReadAllText(path);
        var dto = JsonSerializer.Deserialize<HardwarePresetDto>(json, JsonOpts)
            ?? throw new InvalidDataException("Invalid preset JSON file.");

        if (dto.Files == null || dto.Files.Count == 0)
            throw new InvalidDataException("Preset does not contain any configuration files.");

        Directory.CreateDirectory(deploy.ActiveConfigDir);
        Directory.CreateDirectory(deploy.ManualTransmissionConfigDir);

        foreach (var (key, filePath) in EnumerateIniFiles(deploy))
        {
            if (dto.Files.TryGetValue(key, out string? content) && !string.IsNullOrWhiteSpace(content))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
                File.WriteAllText(filePath, content);
            }
        }

        return string.IsNullOrWhiteSpace(dto.PlayMode) ? null : dto.PlayMode;
    }
}

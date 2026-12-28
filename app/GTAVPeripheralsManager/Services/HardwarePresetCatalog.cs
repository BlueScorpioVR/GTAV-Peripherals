using System;
using System.Collections.Generic;
using System.Linq;
using GTAVPeripheralsManager.Models;

namespace GTAVPeripheralsManager.Services;

public enum RigSetupMode
{
    WheelAndHotas = 0,
    WheelOnly = 1,
    HotasOnly = 2
}

public sealed record HardwarePresetInfo(
    string Id,
    string Category, // "Wheel" or "HOTAS"
    string Title,
    string Badge,    // "Verified" or "Researched"
    string Subtitle,
    string[] MatchKeywords);

public static class HardwarePresetCatalog
{
    public static IReadOnlyList<HardwarePresetInfo> WheelPresets { get; } = new List<HardwarePresetInfo>
    {
        new(
            "wheel_keep",
            "Wheel",
            "(Keep Current Wheel Settings)",
            "Current",
            "Do not overwrite current D1 wheel bindings",
            Array.Empty<string>()),
        new(
            "g920",
            "Wheel",
            "Logitech G920 / G29 / G923",
            "Verified",
            "900° lock · 3-pedal set (X / Y / RZ / SLIDER0) · Paddles · FFB on lX",
            new[] { "G920", "G29", "G923" }),
        new(
            "dfgt",
            "Wheel",
            "Logitech Driving Force GT (DFGT)",
            "Researched",
            "900° lock · 2-pedal set (no clutch -> Automatic) · Back paddles + Sequential stick + Red dial · FFB on lX",
            new[] { "Driving Force GT", "DFGT" }),
        new(
            "thrustmaster_t300",
            "Wheel",
            "Thrustmaster T300RS / TX / T248 / T150 / TMX",
            "Researched",
            "900° lock · Separate pedals (Gas RZ, Brake Y, Clutch SLIDER0) · Paddles · FFB on lX",
            new[] { "T300", "T248", "T150", "TMX", "Thrustmaster TX", "TS-PC", "T-GT" }),
        new(
            "fanatec_dd",
            "Wheel",
            "Fanatec CSL DD / GT DD Pro / ClubSport",
            "Researched",
            "900° lock · CSL Pedals (X / Y / RZ / SLIDER0) · Paddles · Direct Drive FFB on lX",
            new[] { "FANATEC", "CSL DD", "GT DD", "ClubSport" }),
        new(
            "moza_dd",
            "Wheel",
            "Moza R3 / R5 / R9 / R12 Direct Drive",
            "Researched",
            "900° lock · SR-P Pedals (0..65535 ascending) · Paddles · Direct Drive FFB on lX",
            new[] { "MOZA", "R5", "R9", "R12", "R3" }),
    };

    public static IReadOnlyList<HardwarePresetInfo> HotasPresets { get; } = new List<HardwarePresetInfo>
    {
        new(
            "hotas_keep",
            "HOTAS",
            "(Keep Current Flight / HOTAS Settings)",
            "Current",
            "Do not overwrite current D0 flight bindings",
            Array.Empty<string>()),
        new(
            "tflight",
            "HOTAS",
            "Thrustmaster T.Flight HOTAS One / X / 4",
            "Verified",
            "Single-USB stick + throttle (X / Y / Twist RZ / Lever Z / Rocker SLIDER0)",
            new[] { "T.Flight", "Hotas One", "Hotas X", "Hotas 4" }),
        new(
            "t16000m_twcs",
            "HOTAS",
            "Thrustmaster T.16000M FCS + TWCS Throttle",
            "Researched",
            "Dual-USB: D0 T.16000M Stick (X / Y / RZ) + D2 TWCS Throttle (Z + Paddle RZ)",
            new[] { "T.16000M", "TWCS" }),
        new(
            "logitech_x52_x56",
            "HOTAS",
            "Logitech / Saitek X52 / X52 Pro / X56",
            "Researched",
            "Stick (X / Y / Twist RZ) + Detented Throttle (Z) + Rotary & Hat switches",
            new[] { "X52", "X56", "Saitek" }),
        new(
            "extreme_3d_pro",
            "HOTAS",
            "Logitech Extreme 3D Pro Joystick",
            "Researched",
            "Single-USB stick (X / Y / Twist RZ) + Base Throttle Lever (SLIDER0) + 12 buttons",
            new[] { "Extreme 3D" }),
        new(
            "vkb_gladiator",
            "HOTAS",
            "VKB Gladiator NXT EVO",
            "Researched",
            "Precision stick (X / Y / Twist RZ) + Base Throttle Wheel (Z) + Dual-stage trigger",
            new[] { "VKB", "Gladiator" }),
    };

    public static HardwarePresetInfo? DetectMatchingWheelPreset(IEnumerable<string> connectedNames)
    {
        var names = connectedNames.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
        foreach (var preset in WheelPresets.Where(p => p.MatchKeywords.Length > 0))
        {
            if (names.Any(n => preset.MatchKeywords.Any(k => n.Contains(k, StringComparison.OrdinalIgnoreCase))))
                return preset;
        }
        return null;
    }

    public static HardwarePresetInfo? DetectMatchingHotasPreset(IEnumerable<string> connectedNames)
    {
        var names = connectedNames.Where(n => !string.IsNullOrWhiteSpace(n)).ToList();
        foreach (var preset in HotasPresets.Where(p => p.MatchKeywords.Length > 0))
        {
            if (names.Any(n => preset.MatchKeywords.Any(k => n.Contains(k, StringComparison.OrdinalIgnoreCase))))
                return preset;
        }
        return null;
    }

    public static void ApplyRigMode(PeripheralsConfig cfg, RigSetupMode mode)
    {
        switch (mode)
        {
            case RigSetupMode.WheelAndHotas:
                foreach (var vp in cfg.Vehicles.Values)
                    vp.Enabled = true;
                break;

            case RigSetupMode.WheelOnly:
                cfg.Vehicles[VehicleKind.Car].Enabled = true;
                cfg.Vehicles[VehicleKind.Motorcycle].Enabled = true;
                cfg.Vehicles[VehicleKind.Bicycle].Enabled = true;
                cfg.Vehicles[VehicleKind.Boat].Enabled = true;
                cfg.Vehicles[VehicleKind.FlyingHybrid].Enabled = true;
                cfg.Vehicles[VehicleKind.Submarine].Enabled = true;
                cfg.Vehicles[VehicleKind.Plane].Enabled = false;
                cfg.Vehicles[VehicleKind.Helicopter].Enabled = false;
                break;

            case RigSetupMode.HotasOnly:
                cfg.Vehicles[VehicleKind.Plane].Enabled = true;
                cfg.Vehicles[VehicleKind.Helicopter].Enabled = true;
                cfg.Vehicles[VehicleKind.FlyingHybrid].Enabled = true;
                cfg.Vehicles[VehicleKind.Boat].Enabled = true;
                cfg.Vehicles[VehicleKind.Submarine].Enabled = true;
                cfg.Vehicles[VehicleKind.Car].Enabled = false;
                cfg.Vehicles[VehicleKind.Motorcycle].Enabled = false;
                cfg.Vehicles[VehicleKind.Bicycle].Enabled = false;
                break;
        }
    }

    public static bool ApplyWheelPreset(
        PeripheralsConfig cfg,
        string presetId,
        IReadOnlyList<(string Name, string Guid, bool HasFfb)>? connectedDevices = null)
    {
        if (string.IsNullOrWhiteSpace(presetId) || presetId == "wheel_keep")
            return false;

        // Match connected hardware name/GUID if plugged in; store a portable substring (e.g. "G920")
        // so matching succeeds whether Logitech G HUB virtual HID or raw Windows USB HID is active.
        var preset = WheelPresets.FirstOrDefault(p => p.Id == presetId);
        string fallbackName = preset?.MatchKeywords.FirstOrDefault() ?? "Wheel";
        string rawHitName = fallbackName;
        string portableName = fallbackName;
        string resolvedGuid = "";

        if (connectedDevices != null && preset != null)
        {
            var hit = connectedDevices.FirstOrDefault(d =>
                preset.MatchKeywords.Any(k => d.Name.Contains(k, StringComparison.OrdinalIgnoreCase)));
            if (!string.IsNullOrWhiteSpace(hit.Name))
            {
                rawHitName = hit.Name;
                string? matchedKw = preset.MatchKeywords.FirstOrDefault(k =>
                    hit.Name.Contains(k, StringComparison.OrdinalIgnoreCase));
                portableName = !string.IsNullOrWhiteSpace(matchedKw) ? matchedKw : hit.Name;
                resolvedGuid = hit.Guid;
            }
        }

        cfg.Devices[1].Name = portableName;
        cfg.Devices[1].Guid = resolvedGuid;
        cfg.HardwareWheelLockDegrees = 900.0f;
        cfg.FfbAxis = "lX";
        cfg.FfbInvert = false;
        cfg.FfbDeviceName = portableName;
        cfg.FfbDeviceGuid = resolvedGuid;

        static void SetAx(VehicleProfileModel vp, string key, int dev, string ax, int mn, int mx, string state = "Always")
        {
            var r = vp.GetAxis(key);
            if (r == null) return;
            r.DeviceSlot = dev;
            r.AxisName = ax;
            r.MinRaw = mn;
            r.MaxRaw = mx;
            r.Invert = false;
            r.Deadzone = 0f;
            r.Curve = 1f;
            r.Sensitivity = 1f;
            r.MaxOutput = 1f;
            r.StateMode = state;
        }

        static void ClearD1Axis(VehicleProfileModel vp, string key)
        {
            var r = vp.GetAxis(key);
            if (r != null && r.DeviceSlot == 1)
                r.Clear();
        }

        static void ReplaceD1Buttons(VehicleProfileModel vp, string actionKey, string newD1Tokens)
        {
            var act = vp.GetAction(actionKey);
            if (act == null) return;
            // Preserve non-D1 bindings (e.g., D0 HOTAS fire/exit/pause bindings)
            var kept = PeripheralsConfig.SplitChords(act.ChordText)
                .Where(c => !c.Contains("D1:", StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (!string.IsNullOrWhiteSpace(newD1Tokens))
            {
                foreach (string tok in newD1Tokens.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    kept.Insert(0, tok);
            }
            act.ChordText = string.Join(", ", kept);
        }

        var roadKinds = new[] { VehicleKind.Car, VehicleKind.Motorcycle, VehicleKind.Bicycle, VehicleKind.FlyingHybrid, VehicleKind.Boat, VehicleKind.Submarine };

        switch (presetId)
        {
            case "g920":
            {
                int brakeMax = rawHitName.Contains("G920", StringComparison.OrdinalIgnoreCase) ? 49672 : 0;
                foreach (var vk in roadKinds)
                {
                    var vp = cfg.Vehicles[vk];
                    string st = vk == VehicleKind.Submarine ? "Ground" : "Always";
                    SetAx(vp, "Steer", 1, "X", 0, 65535, st);
                    SetAx(vp, "Throttle", 1, "Y", 65535, 0, st);
                    SetAx(vp, "Brake", 1, "RZ", 65535, brakeMax, st);
                    if (vk is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.FlyingHybrid or VehicleKind.Submarine)
                        SetAx(vp, "Handbrake", 1, "SLIDER0", 65535, 0, st);
                }
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalRight", 1, "Y", 65535, 0);
                cfg.Vehicles[VehicleKind.Bicycle].BicyclePumpMode = true;
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalRight", 1, "Y", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalRight", 1, "Y", 65535, 0);

                ApplyStandardWheelButtons(cfg, ReplaceD1Buttons,
                    horn: "D1:1", fire: "D1:2", boost: "D1:3", exit: "D1:4",
                    shiftUp: "D1:5", shiftDown: "D1:6",
                    pause: "D1:7", vrRecenter: "D1:8",
                    indRight: "D1:9", indLeft: "D1:10", hazard: "D1:10+D1:9",
                    camera: "D1:11");
                return true;
            }

            case "dfgt":
            {
                // Logitech Driving Force GT: 900° lock, 2-pedal set (Gas = Y, Brake = RZ, NO Clutch pedal)
                cfg.Vehicles[VehicleKind.Car].DriveMode = DriveMode.Automatic;
                cfg.Vehicles[VehicleKind.FlyingHybrid].DriveMode = DriveMode.Automatic;

                foreach (var vk in roadKinds)
                {
                    var vp = cfg.Vehicles[vk];
                    string st = vk == VehicleKind.Submarine ? "Ground" : "Always";
                    SetAx(vp, "Steer", 1, "X", 0, 65535, st);
                    SetAx(vp, "Throttle", 1, "Y", 65535, 0, st);
                    SetAx(vp, "Brake", 1, "RZ", 65535, 0, st);
                    ClearD1Axis(vp, "Clutch");
                    ClearD1Axis(vp, "Handbrake");
                }

                // 2-pedal set: use Gas/Brake normally on Bicycle (disable 3-pedal clutch pump) & rudder via Gas/Brake if desired
                ClearD1Axis(cfg.Vehicles[VehicleKind.Bicycle], "PedalLeft");
                ClearD1Axis(cfg.Vehicles[VehicleKind.Bicycle], "PedalRight");
                cfg.Vehicles[VehicleKind.Bicycle].BicyclePumpMode = false;
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalLeft", 1, "RZ", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalRight", 1, "Y", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalLeft", 1, "RZ", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalRight", 1, "Y", 65535, 0);

                // DFGT buttons: Center Horn (20) + Cross (1), Square (2), Circle (3), Triangle (4),
                // Back paddles (5/6) + Sequential Stick (13/14), R2 (7) Handbrake, Select (9), Start (10),
                // R3/L3 (11/12) + Red Dial CW/CCW (18/19), Red Dial Enter (15) Hazard, PS Button (21) Camera
                ApplyStandardWheelButtons(cfg, ReplaceD1Buttons,
                    horn: "D1:20, D1:1",
                    fire: "D1:3",
                    boost: "D1:2, D1:8",
                    exit: "D1:4",
                    shiftUp: "D1:5, D1:13",
                    shiftDown: "D1:6, D1:14",
                    pause: "D1:10",
                    vrRecenter: "D1:9",
                    indRight: "D1:11, D1:18",
                    indLeft: "D1:12, D1:19",
                    hazard: "D1:15",
                    camera: "D1:21",
                    digitalHandbrake: "D1:7");
                return true;
            }

            case "thrustmaster_t300":
            {
                // Thrustmaster Separate Pedals: Steer = X, Brake = Y, Gas = RZ, Clutch = SLIDER0
                foreach (var vk in roadKinds)
                {
                    var vp = cfg.Vehicles[vk];
                    string st = vk == VehicleKind.Submarine ? "Ground" : "Always";
                    SetAx(vp, "Steer", 1, "X", 0, 65535, st);
                    SetAx(vp, "Throttle", 1, "RZ", 65535, 0, st);
                    SetAx(vp, "Brake", 1, "Y", 65535, 0, st);
                    if (vk is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.FlyingHybrid or VehicleKind.Submarine)
                        SetAx(vp, "Handbrake", 1, "SLIDER0", 65535, 0, st);
                }
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalRight", 1, "RZ", 65535, 0);
                cfg.Vehicles[VehicleKind.Bicycle].BicyclePumpMode = true;
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalRight", 1, "RZ", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalRight", 1, "RZ", 65535, 0);

                // Thrustmaster paddles: 1 = Left Paddle, 2 = Right Paddle
                ApplyStandardWheelButtons(cfg, ReplaceD1Buttons,
                    horn: "D1:3", fire: "D1:4", boost: "D1:5", exit: "D1:6",
                    shiftUp: "D1:2", shiftDown: "D1:1",
                    pause: "D1:10", vrRecenter: "D1:9",
                    indRight: "D1:8", indLeft: "D1:7", hazard: "D1:7+D1:8",
                    camera: "D1:13");
                return true;
            }

            case "fanatec_dd":
            {
                foreach (var vk in roadKinds)
                {
                    var vp = cfg.Vehicles[vk];
                    string st = vk == VehicleKind.Submarine ? "Ground" : "Always";
                    SetAx(vp, "Steer", 1, "X", 0, 65535, st);
                    SetAx(vp, "Throttle", 1, "Y", 65535, 0, st);
                    SetAx(vp, "Brake", 1, "RZ", 65535, 0, st);
                    if (vk is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.FlyingHybrid or VehicleKind.Submarine)
                        SetAx(vp, "Handbrake", 1, "SLIDER0", 65535, 0, st);
                }
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalRight", 1, "Y", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalRight", 1, "Y", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalLeft", 1, "SLIDER0", 65535, 0);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalRight", 1, "Y", 65535, 0);

                ApplyStandardWheelButtons(cfg, ReplaceD1Buttons,
                    horn: "D1:1", fire: "D1:2", boost: "D1:3", exit: "D1:4",
                    shiftUp: "D1:5", shiftDown: "D1:6",
                    pause: "D1:8", vrRecenter: "D1:7",
                    indRight: "D1:10", indLeft: "D1:9", hazard: "D1:9+D1:10",
                    camera: "D1:11");
                return true;
            }

            case "moza_dd":
            {
                // Moza Pit House DirectInput: 0 -> 65535 ascending on Gas (Y), Brake (RZ), Clutch (Z)
                foreach (var vk in roadKinds)
                {
                    var vp = cfg.Vehicles[vk];
                    string st = vk == VehicleKind.Submarine ? "Ground" : "Always";
                    SetAx(vp, "Steer", 1, "X", 0, 65535, st);
                    SetAx(vp, "Throttle", 1, "Y", 0, 65535, st);
                    SetAx(vp, "Brake", 1, "RZ", 0, 65535, st);
                    if (vk is VehicleKind.Car or VehicleKind.Motorcycle or VehicleKind.FlyingHybrid or VehicleKind.Submarine)
                        SetAx(vp, "Handbrake", 1, "Z", 0, 65535, st);
                }
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalLeft", 1, "Z", 0, 65535);
                SetAx(cfg.Vehicles[VehicleKind.Bicycle], "PedalRight", 1, "Y", 0, 65535);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalLeft", 1, "Z", 0, 65535);
                SetAx(cfg.Vehicles[VehicleKind.Plane], "PedalRight", 1, "Y", 0, 65535);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalLeft", 1, "Z", 0, 65535);
                SetAx(cfg.Vehicles[VehicleKind.Helicopter], "PedalRight", 1, "Y", 0, 65535);

                ApplyStandardWheelButtons(cfg, ReplaceD1Buttons,
                    horn: "D1:1", fire: "D1:2", boost: "D1:3", exit: "D1:4",
                    shiftUp: "D1:14", shiftDown: "D1:13",
                    pause: "D1:8", vrRecenter: "D1:7",
                    indRight: "D1:10", indLeft: "D1:9", hazard: "D1:9+D1:10",
                    camera: "D1:11");
                return true;
            }
        }

        return false;
    }

    private static void ApplyStandardWheelButtons(
        PeripheralsConfig cfg,
        Action<VehicleProfileModel, string, string> setD1,
        string horn, string fire, string boost, string exit,
        string shiftUp, string shiftDown,
        string pause, string vrRecenter,
        string indRight, string indLeft, string hazard,
        string camera, string digitalHandbrake = "")
    {
        foreach (var vp in cfg.Vehicles.Values)
        {
            setD1(vp, "ExitVehicle", exit);
            setD1(vp, "PauseMenu", pause);
            setD1(vp, "VRRecenter", vrRecenter);
            setD1(vp, "CycleCamera", camera);
        }

        foreach (var vk in new[] { VehicleKind.Car, VehicleKind.Motorcycle, VehicleKind.FlyingHybrid, VehicleKind.Boat, VehicleKind.Submarine })
        {
            var vp = cfg.Vehicles[vk];
            setD1(vp, "Horn", horn);
            setD1(vp, "Fire", fire);
            setD1(vp, "Headlights", "D1:POV0_Right");
            setD1(vp, "RadioNext", "D1:POV0_Left");
        }

        foreach (var vk in new[] { VehicleKind.Car, VehicleKind.Motorcycle, VehicleKind.FlyingHybrid, VehicleKind.Submarine })
            setD1(cfg.Vehicles[vk], "RocketBoost", boost);

        foreach (var vk in new[] { VehicleKind.Car, VehicleKind.FlyingHybrid })
        {
            var vp = cfg.Vehicles[vk];
            setD1(vp, "ShiftUp", shiftUp);
            setD1(vp, "ShiftDown", shiftDown);
            if (!string.IsNullOrEmpty(digitalHandbrake))
                setD1(vp, "Handbrake", digitalHandbrake);
        }

        foreach (var vk in new[] { VehicleKind.Car, VehicleKind.Motorcycle })
        {
            var vp = cfg.Vehicles[vk];
            setD1(vp, "IndRight", indRight);
            setD1(vp, "IndLeft", indLeft);
            setD1(vp, "IndHazard", hazard);
        }

        setD1(cfg.Vehicles[VehicleKind.Car], "Roof", "D1:POV0_Up");
        setD1(cfg.Vehicles[VehicleKind.Car], "Siren", "D1:POV0_Down");
        setD1(cfg.Vehicles[VehicleKind.FlyingHybrid], "VehicleTransform", "D1:POV0_Up");
        setD1(cfg.Vehicles[VehicleKind.Submarine], "VehicleTransform", "D1:POV0_Up");

        // 2-Wheelers: paddles control Front/Rear brakes
        setD1(cfg.Vehicles[VehicleKind.Motorcycle], "FrontBrake", shiftDown);
        setD1(cfg.Vehicles[VehicleKind.Motorcycle], "RearBrake", shiftUp);
        setD1(cfg.Vehicles[VehicleKind.Motorcycle], "PitchUp", "D1:POV0_Down");
        setD1(cfg.Vehicles[VehicleKind.Motorcycle], "PitchDown", "D1:POV0_Up");

        setD1(cfg.Vehicles[VehicleKind.Bicycle], "FrontBrake", shiftDown);
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "RearBrake", shiftUp);
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "Jump", horn.Split(',')[0].Trim());
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "Handbrake", string.IsNullOrEmpty(digitalHandbrake) ? boost.Split(',')[0].Trim() : digitalHandbrake);
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "PitchUp", "D1:POV0_Down");
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "PitchDown", "D1:POV0_Up");
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "Headlights", "D1:POV0_Right");
        setD1(cfg.Vehicles[VehicleKind.Bicycle], "RadioNext", "D1:POV0_Left");
    }

    public static bool ApplyHotasPreset(
        PeripheralsConfig cfg,
        string presetId,
        IReadOnlyList<(string Name, string Guid, bool HasFfb)>? connectedDevices = null)
    {
        if (string.IsNullOrWhiteSpace(presetId) || presetId == "hotas_keep")
            return false;

        var preset = HotasPresets.FirstOrDefault(p => p.Id == presetId);
        string fallbackName = preset?.MatchKeywords.FirstOrDefault() ?? "T.Flight";
        string portableName = fallbackName;
        string resolvedGuid = "";

        if (connectedDevices != null && preset != null)
        {
            var hit = connectedDevices.FirstOrDefault(d =>
                preset.MatchKeywords.Any(k => d.Name.Contains(k, StringComparison.OrdinalIgnoreCase)));
            if (!string.IsNullOrWhiteSpace(hit.Name))
            {
                string? matchedKw = preset.MatchKeywords.FirstOrDefault(k =>
                    hit.Name.Contains(k, StringComparison.OrdinalIgnoreCase));
                portableName = !string.IsNullOrWhiteSpace(matchedKw) ? matchedKw : hit.Name;
                resolvedGuid = hit.Guid;
            }
        }

        cfg.Devices[0].Name = portableName;
        cfg.Devices[0].Guid = resolvedGuid;

        static void SetFlightAx(VehicleProfileModel vp, string key, int dev, string ax, bool inv, float dz, float cv, string st)
        {
            var r = vp.GetAxis(key);
            if (r == null) return;
            r.DeviceSlot = dev;
            r.AxisName = ax;
            r.MinRaw = 0;
            r.MaxRaw = 65535;
            r.Invert = inv;
            r.Deadzone = dz;
            r.Curve = cv;
            r.Sensitivity = 1f;
            r.MaxOutput = 1f;
            r.StateMode = st;
        }

        int throttleDev = 0;
        string throttleAxis = "Z";
        int subRockerDev = 0;
        string subRockerAxis = "SLIDER0";

        switch (presetId)
        {
            case "tflight":
                cfg.Devices[2].Name = "";
                cfg.Devices[2].Guid = "";
                throttleDev = 0;
                throttleAxis = "Z";
                subRockerDev = 0;
                subRockerAxis = "SLIDER0";
                break;

            case "t16000m_twcs":
                cfg.Devices[0].Name = "T.16000M";
                cfg.Devices[0].Guid = "";
                cfg.Devices[2].Name = "TWCS";
                cfg.Devices[2].Guid = "";
                if (connectedDevices != null)
                {
                    var stick = connectedDevices.FirstOrDefault(d => d.Name.Contains("16000", StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrWhiteSpace(stick.Name)) { cfg.Devices[0].Name = stick.Name; cfg.Devices[0].Guid = stick.Guid; }
                    var twcs = connectedDevices.FirstOrDefault(d => d.Name.Contains("TWCS", StringComparison.OrdinalIgnoreCase));
                    if (!string.IsNullOrWhiteSpace(twcs.Name)) { cfg.Devices[2].Name = twcs.Name; cfg.Devices[2].Guid = twcs.Guid; }
                }
                throttleDev = 2;
                throttleAxis = "Z";
                subRockerDev = 2;
                subRockerAxis = "RZ";
                break;

            case "logitech_x52_x56":
                cfg.Devices[2].Name = "";
                cfg.Devices[2].Guid = "";
                throttleDev = 0;
                throttleAxis = "Z";
                subRockerDev = 0;
                subRockerAxis = "RZ";
                break;

            case "extreme_3d_pro":
                cfg.Devices[2].Name = "";
                cfg.Devices[2].Guid = "";
                throttleDev = 0;
                throttleAxis = "SLIDER0";
                subRockerDev = 0;
                subRockerAxis = "RZ";
                break;

            case "vkb_gladiator":
                cfg.Devices[2].Name = "";
                cfg.Devices[2].Guid = "";
                throttleDev = 0;
                throttleAxis = "Z";
                subRockerDev = 0;
                subRockerAxis = "RZ";
                break;

            default:
                return false;
        }

        // Plane & Helicopter flight axes
        foreach (var vk in new[] { VehicleKind.Plane, VehicleKind.Helicopter })
        {
            var vp = cfg.Vehicles[vk];
            SetFlightAx(vp, "Pitch", 0, "Y", false, 0.05f, 1.5f, "Always");
            SetFlightAx(vp, "Roll", 0, "X", false, 0.05f, 1.5f, "Always");
            SetFlightAx(vp, "Yaw", 0, "RZ", false, 0.10f, 1.5f, "Always");
            SetFlightAx(vp, "FlightThrottle", throttleDev, throttleAxis, true, 0f, 1.0f, "Always");
        }

        // Car mid-air control + utility arm
        SetFlightAx(cfg.Vehicles[VehicleKind.Car], "Pitch", 0, "Y", false, 0.05f, 1.5f, "Air");
        SetFlightAx(cfg.Vehicles[VehicleKind.Car], "Roll", 0, "X", false, 0.05f, 1.5f, "Air");
        SetFlightAx(cfg.Vehicles[VehicleKind.Car], "UtilityPitch", throttleDev, throttleAxis, false, 0.05f, 1.0f, "Ground");

        // 2-Wheeler lean pitch
        SetFlightAx(cfg.Vehicles[VehicleKind.Motorcycle], "LeanPitch", 0, "Y", false, 0.05f, 1.5f, "Always");
        SetFlightAx(cfg.Vehicles[VehicleKind.Bicycle], "LeanPitch", 0, "Y", false, 0.05f, 1.4f, "Always");

        // Flying Hybrid hover pitch & vertical ascend/descend lever
        SetFlightAx(cfg.Vehicles[VehicleKind.FlyingHybrid], "Pitch", 0, "Y", false, 0.05f, 1.5f, "Air");
        SetFlightAx(cfg.Vehicles[VehicleKind.FlyingHybrid], "FlightThrottle", throttleDev, throttleAxis, true, 0f, 1.0f, "Air");

        // Boat marine throttle + bow trim
        SetFlightAx(cfg.Vehicles[VehicleKind.Boat], "FlightThrottle", throttleDev, throttleAxis, true, 0f, 1.0f, "Always");
        SetFlightAx(cfg.Vehicles[VehicleKind.Boat], "BowTrim", 0, "Y", false, 0.05f, 1.4f, "Always");

        // Submarine underwater flight + rocker yaw + thruster
        SetFlightAx(cfg.Vehicles[VehicleKind.Submarine], "Pitch", 0, "Y", false, 0.05f, 1.5f, "Underwater");
        SetFlightAx(cfg.Vehicles[VehicleKind.Submarine], "Roll", 0, "X", false, 0.05f, 1.5f, "Underwater");
        SetFlightAx(cfg.Vehicles[VehicleKind.Submarine], "Yaw", subRockerDev, subRockerAxis, false, 0.08f, 1.2f, "Underwater");
        SetFlightAx(cfg.Vehicles[VehicleKind.Submarine], "FlightThrottle", throttleDev, throttleAxis, true, 0f, 1.0f, "Underwater");

        cfg.RecomputeConflicts();
        return true;
    }
}

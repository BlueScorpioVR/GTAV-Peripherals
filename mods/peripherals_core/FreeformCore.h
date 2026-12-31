// ============================================================================
// FreeformCore.h
// ============================================================================
// Header-only DirectInput8 + INI + Multi-Vehicle Axis/Chord Evaluator + HUD IPC
// core shared by BOTH:
//   - GTAV_Peripherals.asi (in-game ScriptHookV runtime)
//   - PeripheralsDI.dll    (WPF Manager app live tester & visualizers)
//
// Sharing this single header guarantees that axis curves, deadzones, steering
// locks, bicycle 2-pedal pump cadence, and chord/POV evaluation behave
// identically in the Manager visualizers and in GTA V.
// ============================================================================
#pragma once

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#ifndef DIRECTINPUT_VERSION
#define DIRECTINPUT_VERSION 0x0800
#endif
#include <windows.h>
#include <dinput.h>

#include <algorithm>
#include <cctype>
#include <cmath>
#include <cstdint>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <map>
#include <string>
#include <unordered_set>
#include <vector>

namespace gp {

// ============================================================================
// Shared HUD IPC (GTAV_Peripherals.asi -> gtavxr_wheel_recenter.dll)
// ============================================================================
struct PeripheralsHudState {
    uint32_t magic;             // 0x47504855 ('GPHU')
    uint32_t version;           // 1
    uint32_t seq;               // incremented whenever visible text/progress changes
    uint32_t reserved;
    uint64_t tickMs;            // GetTickCount64()
    uint8_t  exitVisible;       // 0/1
    uint8_t  exitState;         // 0=none, 1=holding, 2=earlyHint, 3=completed
    uint8_t  toastVisible;      // 0/1
    uint8_t  vrOverlayEnabled;  // 0/1
    float    exitProgress;      // 0..1
    float    exitHoldSec;       // configured hold seconds
    float    hudVerticalPos;    // normalized vertical position (default 0.48 center vision)
    float    hudScale;          // 0.6..1.8 (default 1.0)
    uint32_t toastAccentRgb;    // 0xRRGGBB
    char     exitTitle[64];
    char     exitSub[64];
    char     toastTitle[64];
    char     toastValue[64];
};
constexpr uint32_t kHudMagic = 0x47504855u;
constexpr const char* kHudMapName = "Local\\GTAV_Peripherals_Hud";

// ============================================================================
// String & Numeric Helpers
// ============================================================================
inline std::string Trim(const std::string& s) {
    size_t b = 0, e = s.size();
    while (b < e && std::isspace(static_cast<unsigned char>(s[b]))) ++b;
    while (e > b && std::isspace(static_cast<unsigned char>(s[e - 1]))) --e;
    return s.substr(b, e - b);
}

inline std::string Lower(std::string s) {
    for (auto& c : s) c = static_cast<char>(std::tolower(static_cast<unsigned char>(c)));
    return s;
}

inline std::string Upper(std::string s) {
    for (auto& c : s) c = static_cast<char>(std::toupper(static_cast<unsigned char>(c)));
    return s;
}

inline bool ContainsCI(const std::string& hay, const std::string& needle) {
    if (needle.empty()) return false;
    return Lower(hay).find(Lower(needle)) != std::string::npos;
}

inline std::string FormatGuidUpper(const GUID& g) {
    char buf[64];
    std::snprintf(buf, sizeof(buf), "{%08lX-%04X-%04X-%02X%02X-%02X%02X%02X%02X%02X%02X}",
                  g.Data1, g.Data2, g.Data3,
                  g.Data4[0], g.Data4[1], g.Data4[2], g.Data4[3],
                  g.Data4[4], g.Data4[5], g.Data4[6], g.Data4[7]);
    return buf;
}

inline bool ParseInt(const std::string& s, int& out) {
    std::string t = Trim(s);
    if (t.empty()) return false;
    char* end = nullptr;
    long v = std::strtol(t.c_str(), &end, 0);
    if (!end || *Trim(end).c_str() != '\0') return false;
    out = static_cast<int>(v);
    return true;
}

inline bool ParseFloat(const std::string& s, float& out) {
    std::string t = Trim(s);
    if (t.empty()) return false;
    char* end = nullptr;
    float v = std::strtof(t.c_str(), &end);
    if (!end || *Trim(end).c_str() != '\0' || !std::isfinite(v)) return false;
    out = v;
    return true;
}

inline bool ParseBool(const std::string& s, bool def) {
    std::string t = Lower(Trim(s));
    if (t == "1" || t == "true" || t == "yes" || t == "on") return true;
    if (t == "0" || t == "false" || t == "no" || t == "off") return false;
    return def;
}

inline float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }

inline std::vector<std::string> SplitChar(const std::string& s, char sep) {
    std::vector<std::string> out;
    std::string cur;
    for (char c : s) {
        if (c == sep) {
            out.push_back(Trim(cur));
            cur.clear();
        } else {
            cur.push_back(c);
        }
    }
    out.push_back(Trim(cur));
    return out;
}

inline std::vector<std::string> SplitAlternatives(const std::string& s) {
    std::vector<std::string> out;
    std::string cur;
    for (char c : s) {
        if (c == ',' || c == '|') {
            std::string t = Trim(cur);
            if (!t.empty()) out.push_back(t);
            cur.clear();
        } else {
            cur.push_back(c);
        }
    }
    std::string t = Trim(cur);
    if (!t.empty()) out.push_back(t);
    return out;
}

inline std::vector<int> ParseIntList(const std::string& s) {
    std::vector<int> out;
    std::string cur;
    for (char c : s) {
        if (c == ',' || c == '|' || std::isspace(static_cast<unsigned char>(c))) {
            int v = -1;
            if (!cur.empty() && ParseInt(cur, v) && v >= 0) out.push_back(v);
            cur.clear();
        } else {
            cur.push_back(c);
        }
    }
    int v = -1;
    if (!cur.empty() && ParseInt(cur, v) && v >= 0) out.push_back(v);
    return out;
}

// ============================================================================
// INI Reader
// ============================================================================
class IniDoc {
public:
    bool Load(const std::string& path) {
        sec_.clear();
        std::ifstream f(path);
        if (!f.is_open()) return false;
        std::string cur, line;
        while (std::getline(f, line)) {
            if (!line.empty() && line.back() == '\r') line.pop_back();
            std::string t = Trim(line);
            if (t.empty() || t[0] == ';' || t[0] == '#') continue;
            if (t.front() == '[' && t.back() == ']') {
                cur = Lower(Trim(t.substr(1, t.size() - 2)));
                continue;
            }
            size_t eq = t.find('=');
            if (eq == std::string::npos) continue;
            std::string key = Lower(Trim(t.substr(0, eq)));
            std::string val = t.substr(eq + 1);
            // Strip inline ';' comments outside quoted strings
            size_t sc = val.find(';');
            if (sc != std::string::npos) val.resize(sc);
            sec_[cur][key] = Trim(val);
        }
        return true;
    }

    bool HasSection(const std::string& s) const {
        return sec_.find(Lower(s)) != sec_.end();
    }

    bool Has(const std::string& s, const std::string& k) const {
        auto it = sec_.find(Lower(s));
        if (it == sec_.end()) return false;
        return it->second.find(Lower(k)) != it->second.end();
    }

    std::string Get(const std::string& s, const std::string& k, const std::string& def = "") const {
        auto it = sec_.find(Lower(s));
        if (it == sec_.end()) return def;
        auto jt = it->second.find(Lower(k));
        return jt == it->second.end() ? def : jt->second;
    }

    bool GetBool(const std::string& s, const std::string& k, bool def) const {
        return ParseBool(Get(s, k, ""), def);
    }

    int GetInt(const std::string& s, const std::string& k, int def) const {
        int v = def;
        ParseInt(Get(s, k, ""), v);
        return v;
    }

    float GetFloat(const std::string& s, const std::string& k, float def) const {
        float v = def;
        ParseFloat(Get(s, k, ""), v);
        return v;
    }

    const std::map<std::string, std::string>* SectionMap(const std::string& s) const {
        auto it = sec_.find(Lower(s));
        return it == sec_.end() ? nullptr : &it->second;
    }

private:
    std::map<std::string, std::map<std::string, std::string>> sec_;
};

// ============================================================================
// DirectInput Axes & POV Hat Enums
// ============================================================================
constexpr int kMaxDevices = 16;

enum class Axis { X = 0, Y, Z, RX, RY, RZ, Slider0, Slider1, None, Count = 8 };

inline Axis ParseAxis(const std::string& raw) {
    std::string s = Lower(Trim(raw));
    if (s == "x" || s == "lx") return Axis::X;
    if (s == "y" || s == "ly") return Axis::Y;
    if (s == "z" || s == "lz") return Axis::Z;
    if (s == "rx" || s == "lrx") return Axis::RX;
    if (s == "ry" || s == "lry") return Axis::RY;
    if (s == "rz" || s == "lrz") return Axis::RZ;
    if (s == "slider0" || s == "s0" || s == "u") return Axis::Slider0;
    if (s == "slider1" || s == "s1" || s == "v") return Axis::Slider1;
    return Axis::None;
}

inline const char* AxisName(Axis a) {
    switch (a) {
        case Axis::X: return "X";
        case Axis::Y: return "Y";
        case Axis::Z: return "Z";
        case Axis::RX: return "RX";
        case Axis::RY: return "RY";
        case Axis::RZ: return "RZ";
        case Axis::Slider0: return "SLIDER0";
        case Axis::Slider1: return "SLIDER1";
        default: return "NONE";
    }
}

inline int ReadAxisRaw65k(const DIJOYSTATE2& js, Axis a) {
    switch (a) {
        case Axis::X: return static_cast<int>(js.lX);
        case Axis::Y: return static_cast<int>(js.lY);
        case Axis::Z: return static_cast<int>(js.lZ);
        case Axis::RX: return static_cast<int>(js.lRx);
        case Axis::RY: return static_cast<int>(js.lRy);
        case Axis::RZ: return static_cast<int>(js.lRz);
        case Axis::Slider0: return static_cast<int>(js.rglSlider[0]);
        case Axis::Slider1: return static_cast<int>(js.rglSlider[1]);
        default: return 32767;
    }
}

enum HatDir { H_Up = 0, H_UpRight, H_Right, H_DownRight, H_Down, H_DownLeft, H_Left, H_UpLeft, H_Count };

inline int PovToDir(DWORD pov) {
    if (LOWORD(pov) == 0xFFFF || pov >= 36000) return -1;
    return static_cast<int>(((pov + 2250) / 4500) % 8);
}

inline int ParsePovDirToken(const std::string& raw) {
    std::string k;
    for (char c : Lower(raw)) {
        if (c != ' ' && c != '_' && c != '-') k.push_back(c);
    }
    if (k == "up" || k == "u" || k == "n") return H_Up;
    if (k == "upright" || k == "ur" || k == "ne") return H_UpRight;
    if (k == "right" || k == "r" || k == "e") return H_Right;
    if (k == "downright" || k == "dr" || k == "se") return H_DownRight;
    if (k == "down" || k == "d" || k == "s") return H_Down;
    if (k == "downleft" || k == "dl" || k == "sw") return H_DownLeft;
    if (k == "left" || k == "l" || k == "w") return H_Left;
    if (k == "upleft" || k == "ul" || k == "nw") return H_UpLeft;
    return -1;
}

// ============================================================================
// Unified Freeform Button / POV Token & Chords
//   Token examples: D0:1  D1:14  D0:POV0_Up  D0:POV1_Right  D1:HatDown
// ============================================================================
struct InputToken {
    int devSlot = 0;   // D0..D15
    bool isPov = false;
    int povIdx = 0;    // 0..3
    int code = 0;      // 1..128 if button, 0..7 HatDir if POV

    bool operator==(const InputToken& o) const {
        return devSlot == o.devSlot && isPov == o.isPov && povIdx == o.povIdx && code == o.code;
    }
};

using Chord = std::vector<InputToken>;

inline bool ParseInputToken(const std::string& raw, InputToken& out) {
    std::string t = Trim(raw);
    if (t.empty() || t == "-1" || Lower(t) == "none") return false;

    out = InputToken{};
    size_t colon = t.find(':');
    std::string part = t;
    if (colon != std::string::npos) {
        std::string dev = Lower(Trim(t.substr(0, colon)));
        part = Trim(t.substr(colon + 1));
        if (dev == "t") out.devSlot = 1;
        else if (dev == "p") out.devSlot = 2;
        else if (!dev.empty() && dev[0] == 'd') {
            int d = -1;
            if (!ParseInt(dev.substr(1), d) || d < 0 || d >= kMaxDevices) return false;
            out.devSlot = d;
        } else {
            return false;
        }
    }

    int btn = -1;
    if (ParseInt(part, btn)) {
        if (btn < 1 || btn > 128) return false;
        out.isPov = false;
        out.code = btn;
        return true;
    }

    std::string lp = Lower(part);
    if (lp.rfind("pov", 0) == 0 && lp.size() >= 4 && std::isdigit(static_cast<unsigned char>(lp[3]))) {
        int pi = lp[3] - '0';
        if (pi < 0 || pi > 3) return false;
        std::string dirStr = lp.substr(4);
        int dir = ParsePovDirToken(dirStr);
        if (dir < 0) return false;
        out.isPov = true;
        out.povIdx = pi;
        out.code = dir;
        return true;
    }
    if (lp.rfind("hat", 0) == 0) {
        int dir = ParsePovDirToken(lp.substr(3));
        if (dir < 0) return false;
        out.isPov = true;
        out.povIdx = 0;
        out.code = dir;
        return true;
    }
    int dir = ParsePovDirToken(lp);
    if (dir >= 0) {
        out.isPov = true;
        out.povIdx = 0;
        out.code = dir;
        return true;
    }
    return false;
}

inline std::vector<Chord> ParseChordList(const std::string& raw) {
    std::vector<Chord> out;
    for (const auto& alt : SplitAlternatives(raw)) {
        Chord ch;
        std::string cur;
        for (char c : alt) {
            if (c == '+' || c == '&') {
                InputToken tk;
                if (ParseInputToken(cur, tk)) ch.push_back(tk);
                cur.clear();
            } else {
                cur.push_back(c);
            }
        }
        InputToken tk;
        if (ParseInputToken(cur, tk)) ch.push_back(tk);
        if (!ch.empty()) out.push_back(std::move(ch));
    }
    return out;
}

struct DeviceSnapshot {
    bool valid = false;
    DIJOYSTATE2 state{};
};

inline bool IsTokenDown(const DeviceSnapshot* devs, int devCount, const InputToken& tk,
                        bool diagTriggersCardinals = true) {
    if (tk.devSlot < 0 || tk.devSlot >= devCount) return false;
    const auto& ds = devs[tk.devSlot];
    if (!ds.valid) return false;
    if (!tk.isPov) {
        int idx = tk.code - 1;
        return idx >= 0 && idx < 128 && (ds.state.rgbButtons[idx] & 0x80) != 0;
    }
    if (tk.povIdx < 0 || tk.povIdx >= 4) return false;
    int cur = PovToDir(ds.state.rgdwPOV[tk.povIdx]);
    if (cur < 0) return false;
    if (cur == tk.code) return true;
    if (diagTriggersCardinals && (cur % 2) == 1 && (tk.code % 2) == 0) {
        if ((cur + 7) % 8 == tk.code || (cur + 1) % 8 == tk.code) return true;
    }
    return false;
}

inline bool IsChordDown(const DeviceSnapshot* devs, int devCount, const Chord& ch,
                        bool diagTriggersCardinals = true) {
    if (ch.empty()) return false;
    for (const auto& tk : ch) {
        if (!IsTokenDown(devs, devCount, tk, diagTriggersCardinals)) return false;
    }
    return true;
}

// Evaluates a list of action chord lists with chord-length suppression:
// if any pressed chord has length >= 2, tokens belonging to that chord won't fire 1-button actions simultaneously.
inline void EvaluateActionChords(const DeviceSnapshot* devs, int devCount,
                                 const std::vector<Chord>* actionChords, bool* outDown, int count,
                                 bool diagTriggersCardinals = true) {
    std::vector<InputToken> suppressed;
    for (int i = 0; i < count; ++i) {
        for (const auto& ch : actionChords[i]) {
            if (ch.size() > 1 && IsChordDown(devs, devCount, ch, diagTriggersCardinals)) {
                for (const auto& tk : ch) suppressed.push_back(tk);
            }
        }
    }
    auto isSuppressed = [&](const InputToken& tk) {
        for (const auto& s : suppressed) if (s == tk) return true;
        return false;
    };

    for (int i = 0; i < count; ++i) {
        bool down = false;
        for (const auto& ch : actionChords[i]) {
            if (!IsChordDown(devs, devCount, ch, diagTriggersCardinals)) continue;
            if (ch.size() == 1 && isSuppressed(ch[0])) continue;
            down = true;
            break;
        }
        outDown[i] = down;
    }
}

// ============================================================================
// 8 Freeform Vehicle Types & Axis State Modes
// ============================================================================
enum class VehicleKind {
    Car = 0,
    Motorcycle = 1,
    Bicycle = 2,
    Plane = 3,
    Helicopter = 4,
    FlyingHybrid = 5,
    Boat = 6,
    Submarine = 7,
    Count = 8
};

inline const char* VehicleSectionName(VehicleKind k) {
    switch (k) {
        case VehicleKind::Car: return "Vehicle.Car";
        case VehicleKind::Motorcycle: return "Vehicle.Motorcycle";
        case VehicleKind::Bicycle: return "Vehicle.Bicycle";
        case VehicleKind::Plane: return "Vehicle.Plane";
        case VehicleKind::Helicopter: return "Vehicle.Helicopter";
        case VehicleKind::FlyingHybrid: return "Vehicle.FlyingHybrid";
        case VehicleKind::Boat: return "Vehicle.Boat";
        case VehicleKind::Submarine: return "Vehicle.Submarine";
        default: return "Vehicle.Car";
    }
}

enum class AxisStateMode { Always = 0, Ground = 1, Air = 2, Underwater = 3 };

enum class DriveMode { Arcade = 0, Automatic = 1, Manual = 2 };

inline DriveMode ParseDriveMode(const std::string& raw, DriveMode def) {
    std::string s = Lower(Trim(raw));
    if (s == "arcade" || s == "0") return DriveMode::Arcade;
    if (s == "automatic" || s == "auto" || s == "1") return DriveMode::Automatic;
    if (s == "manual" || s == "seq" || s == "sequential" || s == "hpattern" || s == "2") return DriveMode::Manual;
    return def;
}

inline DriveMode DefaultDriveMode(VehicleKind vk) {
    switch (vk) {
        case VehicleKind::Car:
        case VehicleKind::FlyingHybrid:
            return DriveMode::Automatic;
        case VehicleKind::Motorcycle:
        case VehicleKind::Submarine:
        default:
            return DriveMode::Arcade;
    }
}

inline AxisStateMode ParseAxisStateMode(const std::string& raw) {
    std::string s = Lower(Trim(raw));
    if (s == "ground" || s == "road" || s == "surface") return AxisStateMode::Ground;
    if (s == "air" || s == "flight" || s == "mid-air" || s == "hover") return AxisStateMode::Air;
    if (s == "underwater" || s == "sub" || s == "water") return AxisStateMode::Underwater;
    return AxisStateMode::Always;
}

inline int ParseDevSlotAlias(const std::string& raw) {
    std::string s = Lower(Trim(raw));
    if (s.empty() || s == "none" || s == "-1") return -1;
    if (s[0] == 'd') s = s.substr(1);
    int v = -1;
    if (!ParseInt(s, v) || v < 0 || v >= kMaxDevices) return -1;
    return v;
}

struct AxisBinding {
    std::string slotKey;
    int devSlot = -1;
    Axis axis = Axis::None;
    int minRaw = 0;
    int maxRaw = 65535;
    bool invert = false;
    float deadzone = 0.0f;
    float curve = 1.0f;
    float sensitivity = 1.0f;
    float maxOutput = 1.0f;
    AxisStateMode stateMode = AxisStateMode::Always;

    bool IsBound() const { return devSlot >= 0 && axis != Axis::None; }

    bool IsActiveFor(AxisStateMode curState) const {
        if (!IsBound()) return false;
        if (stateMode == AxisStateMode::Always) return true;
        return stateMode == curState;
    }

    static AxisBinding Parse(const std::string& slotKey, const std::string& val, AxisStateMode defaultMode) {
        AxisBinding b;
        b.slotKey = slotKey;
        b.stateMode = defaultMode;
        auto parts = SplitChar(val, '|');
        if (parts.size() >= 1) b.devSlot = ParseDevSlotAlias(parts[0]);
        if (parts.size() >= 2) b.axis = ParseAxis(parts[1]);
        if (parts.size() >= 3) ParseInt(parts[2], b.minRaw);
        if (parts.size() >= 4) ParseInt(parts[3], b.maxRaw);
        if (parts.size() >= 5) b.invert = ParseBool(parts[4], false);
        if (parts.size() >= 6) ParseFloat(parts[5], b.deadzone);
        if (parts.size() >= 7) ParseFloat(parts[6], b.curve);
        if (parts.size() >= 8) ParseFloat(parts[7], b.sensitivity);
        if (parts.size() >= 9) ParseFloat(parts[8], b.maxOutput);
        if (parts.size() >= 10) b.stateMode = ParseAxisStateMode(parts[9]);
        b.deadzone = Clamp(b.deadzone, 0.f, 0.90f);
        b.curve = Clamp(b.curve, 0.10f, 5.0f);
        b.sensitivity = Clamp(b.sensitivity, 0.05f, 4.0f);
        b.maxOutput = Clamp(b.maxOutput, 0.05f, 2.0f);
        return b;
    }
};

// All standard per-vehicle axis slot keys
inline const char* AxisSlotKey(int i) {
    static const char* k[] = {
        "Steer", "Throttle", "Brake", "Clutch", "Handbrake",
        "Pitch", "Roll", "Yaw", "FlightThrottle", "PedalLeft", "PedalRight",
        "LeanPitch", "BowTrim", "SubAscend", "SubDescend", "UtilityPitch"
    };
    return (i >= 0 && i < 16) ? k[i] : "";
}
enum AxisSlotId {
    AS_Steer = 0, AS_Throttle, AS_Brake, AS_Clutch, AS_Handbrake,
    AS_Pitch, AS_Roll, AS_Yaw, AS_FlightThrottle, AS_PedalLeft, AS_PedalRight,
    AS_LeanPitch, AS_BowTrim, AS_SubAscend, AS_SubDescend, AS_UtilityPitch,
    AS_Count
};

// Freeform Action Keys (all assignable to any device/button/POV/chord)
enum ActionId {
    A_Fire = 0,
    A_Aim,
    A_WeaponNext,
    A_WeaponPrev,
    A_Countermeasures,
    A_BombBay,
    A_DropBomb,
    A_GrapplingHook,
    A_StealthMode,
    A_RocketBoost,
    A_Jump,
    A_Parachute,
    A_Hydraulics,
    A_VehicleTransform,
    A_VtolToggle,
    A_LandingGear,
    A_Roof,
    A_Siren,
    A_TrailerDetach,
    A_Horn,
    A_Headlights,
    A_HighBeamFlash,
    A_IndLeft,
    A_IndRight,
    A_IndHazard,
    A_Duck,
    A_ShuffleSeat,
    A_Handbrake,
    A_Engine,
    A_ShiftUp,
    A_ShiftDown,
    A_AutoP,
    A_AutoR,
    A_AutoN,
    A_AutoD,
    A_HPattern0, A_HPattern1, A_HPattern2, A_HPattern3, A_HPattern4, A_HPattern5,
    A_HPattern6, A_HPattern7, A_HPattern8, A_HPattern9, A_HPattern10,
    A_LookLeft,
    A_LookRight,
    A_LookUp,
    A_LookDown,
    A_LookBehind,
    A_ExitVehicle,
    A_PitchUp,
    A_PitchDown,
    A_SubAscend,
    A_SubDescend,
    A_MeleeLeft,
    A_MeleeRight,
    A_RadioNext,
    A_RadioPrev,
    A_RadioNextTrack,
    A_RadioPrevTrack,
    A_RadioWheel,
    A_TargetCamera,
    A_CinematicCamera,
    A_CycleCamera,
    A_TargetLeft,
    A_TargetRight,
    A_ContextAction,
    A_SpecialAbility,
    A_ExpandRadar,
    A_OpenPhone,
    A_InteractionMenu,
    A_CharWheel,
    A_CycleAssists,
    A_ToggleABS,
    A_ToggleESC,
    A_ToggleTCS,
    A_PauseMenu,
    A_VRRecenter,
    A_Custom1,
    A_Custom2,
    A_FrontBrake,
    A_RearBrake,
    A_Count
};

inline const char* ActionKey(int a) {
    static const char* k[A_Count] = {
        "Fire", "Aim", "WeaponNext", "WeaponPrev", "Countermeasures",
        "BombBay", "DropBomb", "GrapplingHook", "StealthMode", "RocketBoost",
        "Jump", "Parachute", "Hydraulics", "VehicleTransform", "VtolToggle",
        "LandingGear", "Roof", "Siren", "TrailerDetach", "Horn",
        "Headlights", "HighBeamFlash", "IndLeft", "IndRight", "IndHazard",
        "Duck", "ShuffleSeat", "Handbrake", "Engine", "ShiftUp", "ShiftDown",
        "AutoP", "AutoR", "AutoN", "AutoD",
        "HPattern0", "HPattern1", "HPattern2", "HPattern3", "HPattern4", "HPattern5",
        "HPattern6", "HPattern7", "HPattern8", "HPattern9", "HPattern10",
        "LookLeft", "LookRight", "LookUp", "LookDown", "LookBehind",
        "ExitVehicle", "PitchUp", "PitchDown", "SubAscend", "SubDescend",
        "MeleeLeft", "MeleeRight", "RadioNext", "RadioPrev", "RadioNextTrack",
        "RadioPrevTrack", "RadioWheel", "TargetCamera", "CinematicCamera", "CycleCamera",
        "TargetLeft", "TargetRight", "ContextAction", "SpecialAbility", "ExpandRadar",
        "OpenPhone", "InteractionMenu", "CharWheel", "CycleAssists", "ToggleABS",
        "ToggleESC", "ToggleTCS", "PauseMenu", "VRRecenter", "Custom1", "Custom2",
        "FrontBrake", "RearBrake"
    };
    return (a >= 0 && a < A_Count) ? k[a] : "";
}

enum PauseActionId {
    PA_Accept = 0, PA_Cancel, PA_X, PA_Y, PA_LB, PA_RB, PA_LT, PA_RT,
    PA_Up, PA_Down, PA_Left, PA_Right, PA_MapPOI, PA_Delete, PA_Count
};

inline const char* PauseActionKey(int p) {
    static const char* k[PA_Count] = {
        "Accept", "Cancel", "X", "Y", "LB", "RB", "LT", "RT",
        "Up", "Down", "Left", "Right", "MapPOI", "Delete"
    };
    return (p >= 0 && p < PA_Count) ? k[p] : "";
}

// ============================================================================
// Master Freeform Configuration
// ============================================================================
struct DeviceSlotCfg {
    std::string name;
    std::string guid;
};

// Per-category Force Feedback tuning (Overall Intensity + Advanced Action Multipliers, 0.0 .. 2.0)
struct VehicleFfbCfg {
    bool  enabled    = true;
    float intensity  = 1.00f;  // Overall category FFB scale (0..2 = 0%..200%)
    bool  advanced   = false;  // UI state: show/hide advanced action sliders
    float grip       = 1.00f;  // Cornering SAT / Rudder drag / Aero G-load / Cyclic load
    float skid       = 1.00f;  // Tire skidding slip vibration / Air turbulence & stall buffeting
    float idle       = 1.00f;  // Stationary engine idle thrum
    float rev        = 1.00f;  // Engine revving harmonic / Jet thrust hum / Rotor RPM vibration
    float shiftKick  = 1.00f;  // Gear-shift torque kick & rev-limiter bounce (Cars & Motorcycles)
    float detail     = 1.00f;  // Road & suspension detail / Waves lapping chop (Boats) / Water breach (Subs)
    float crash      = 1.00f;  // Crashing, wake slam & collision impacts
    float damper     = 1.00f;  // Steering wheel weight / friction damper
};

inline VehicleFfbCfg DefaultVehicleFfb(VehicleKind vk) {
    VehicleFfbCfg f{};
    switch (vk) {
        case VehicleKind::Car:          f.intensity = 1.25f; break;
        case VehicleKind::Motorcycle:   f.intensity = 1.35f; break;
        case VehicleKind::Bicycle:      f.intensity = 0.75f; break;
        case VehicleKind::Plane:        f.intensity = 1.25f; break;
        case VehicleKind::Helicopter:   f.intensity = 1.25f; break;
        case VehicleKind::FlyingHybrid: f.intensity = 1.20f; break;
        case VehicleKind::Boat:         f.intensity = 1.35f; break;
        case VehicleKind::Submarine:
            f.intensity = 1.20f;
            f.grip = 0.00f;     // Zero continuous underwater drag by default
            f.damper = 0.00f;
            f.rev = 0.40f;      // Subtle rocket-boost / propeller thruster rumble
            f.detail = 1.25f;   // Water surface breach & plunge splash
            f.crash = 1.25f;    // Underwater hull collisions
            break;
        default: break;
    }
    return f;
}

struct VehicleProfileCfg {
    bool enabled = true;
    bool blockOtherControllers = true;
    VehicleFfbCfg ffb{};
    std::vector<AxisBinding> axes[AS_Count];
    std::vector<Chord> buttons[A_Count];
    bool vtolUseHeliCurves = true;
    float vtolNozzleThreshold = 0.50f;

    // Per-vehicle transmission drive mode (Arcade / Automatic / Manual) & steering lock (degrees)
    DriveMode driveMode = DriveMode::Arcade;
    float steerLockDeg = 720.0f;

    // Per-vehicle Single-Axis Combined Throttle + Brake/Reverse (e.g. HOTAS Thruster for all vehicles)
    float singleAxisCenter = 0.50f;
    float singleAxisDeadband = 0.04f;
    float singleAxisFwdCurve = 1.00f;
    bool  singleAxisRevEnabled = true;
    float singleAxisRevCurve = 1.00f;
    float singleAxisRevMax = 1.00f;

    // Bicycle 2-Pedal Alternating Pump-to-Accelerate
    bool  bicyclePumpMode = false;
    float bicyclePumpThreshold = 0.28f;
    float bicyclePumpSprintCadence = 2.60f;
    float bicyclePumpDecaySeconds = 0.85f;
};

struct PeripheralsConfig {
    bool enabled = true;
    bool vrMode = true;
    bool restoreCameraOnExit = true;
    bool autoCameraOnControllerLoss = true;
    bool requireDriverSeat = true;
    bool fireOnlyIfArmed = true;
    bool povDiagonalsTriggerCardinals = true;
    bool enableBlimps = true;
    int pollIntervalMs = 4;
    int rescanSeconds = 3;
    float hardwareWheelLockDeg = 900.0f;
    bool ffbInvert = false;
    std::string ffbAxis = "lX";
    std::string ffbDeviceName;
    std::string ffbDeviceGuid;

    // [Hud] Center-Vision HUD & All-Feature Toggle Notifications
    bool showExitTimerHud = true;
    float exitHoldSeconds = 0.60f;
    float exitPulseSeconds = 0.30f;
    float exitHudStaySeconds = 2.50f;
    bool showFeatureNotifications = true;
    float featureNotifySeconds = 2.00f;
    float hudVerticalPos = 0.48f;
    float hudScale = 1.00f;
    bool useOpenXrVrOverlay = true;
    bool useNativeSubtitleFallback = true;

    // [ThrottleCurves]
    float planeIdleThreshold = 0.50f;
    float planeIdleBand = 0.03f;
    float planeThrustCurve = 1.0f;
    bool planeAirbrakeEnabled = true;
    float planeAirbrakeCurve = 1.0f;
    float planeAirbrakeMax = 1.0f;
    float heliHoverCenter = 0.50f;
    float heliHoverDeadzone = 0.06f;
    float heliCollectiveCurve = 1.0f;

    // [Devices] D0..D15
    DeviceSlotCfg devices[kMaxDevices];

    // [PauseMenu]
    std::vector<Chord> pauseButtons[PA_Count];

    // 8 independent vehicle profiles
    VehicleProfileCfg vehicles[static_cast<int>(VehicleKind::Count)];
};

inline float DefaultSteerLockDeg(VehicleKind vk) {
    switch (vk) {
        case VehicleKind::Car: return 720.0f;
        case VehicleKind::Motorcycle: return 180.0f;
        case VehicleKind::Bicycle: return 180.0f;
        case VehicleKind::Plane: return 360.0f;
        case VehicleKind::Helicopter: return 360.0f;
        case VehicleKind::FlyingHybrid: return 720.0f;
        case VehicleKind::Boat: return 360.0f;
        case VehicleKind::Submarine: return 720.0f;
        default: return 720.0f;
    }
}

inline AxisStateMode DefaultSlotStateMode(VehicleKind vk, int slotId) {
    if (vk == VehicleKind::Car && (slotId == AS_Pitch || slotId == AS_Roll)) return AxisStateMode::Air;
    if (vk == VehicleKind::FlyingHybrid) {
        if (slotId == AS_Steer || slotId == AS_Throttle || slotId == AS_Brake ||
            slotId == AS_Clutch || slotId == AS_Handbrake)
            return AxisStateMode::Ground;
        if (slotId == AS_Pitch || slotId == AS_Roll || slotId == AS_Yaw || slotId == AS_FlightThrottle ||
            slotId == AS_PedalLeft || slotId == AS_PedalRight)
            return AxisStateMode::Air;
    }
    if (vk == VehicleKind::Submarine) {
        if (slotId == AS_Steer || slotId == AS_Throttle || slotId == AS_Brake ||
            slotId == AS_Clutch || slotId == AS_Handbrake)
            return AxisStateMode::Ground;
        if (slotId == AS_Pitch || slotId == AS_Roll || slotId == AS_Yaw || slotId == AS_FlightThrottle ||
            slotId == AS_SubAscend || slotId == AS_SubDescend ||
            slotId == AS_PedalLeft || slotId == AS_PedalRight)
            return AxisStateMode::Underwater;
    }
    return AxisStateMode::Always;
}

inline bool LoadPeripheralsConfig(const std::string& path, PeripheralsConfig& out) {
    IniDoc ini;
    if (!ini.Load(path)) return false;

    PeripheralsConfig c{};
    c.enabled = ini.GetBool("General", "Enabled", c.enabled);
    c.vrMode = ini.GetBool("General", "VrMode", c.vrMode);
    c.restoreCameraOnExit = ini.GetBool("General", "RestoreCameraOnExit", c.restoreCameraOnExit);
    c.autoCameraOnControllerLoss = ini.GetBool("General", "AutoCameraOnControllerLoss", c.autoCameraOnControllerLoss);
    c.requireDriverSeat = ini.GetBool("General", "RequireDriverSeat", c.requireDriverSeat);
    c.fireOnlyIfArmed = ini.GetBool("General", "FireOnlyIfArmed", c.fireOnlyIfArmed);
    c.povDiagonalsTriggerCardinals = ini.GetBool("General", "PovDiagonalsTriggerCardinals", c.povDiagonalsTriggerCardinals);
    c.enableBlimps = ini.GetBool("General", "EnableBlimps", c.enableBlimps);
    c.pollIntervalMs = (std::max)(1, (std::min)(50, ini.GetInt("General", "PollIntervalMs", c.pollIntervalMs)));
    c.rescanSeconds = (std::max)(1, (std::min)(30, ini.GetInt("General", "RescanSeconds", c.rescanSeconds)));
    c.hardwareWheelLockDeg = Clamp(ini.GetFloat("General", "HardwareWheelLockDegrees", c.hardwareWheelLockDeg), 180.f, 1080.f);
    c.ffbInvert = ini.GetBool("General", "FfbInvert", c.ffbInvert);
    c.ffbAxis = ini.Get("General", "FfbAxis", c.ffbAxis);
    c.ffbDeviceName = ini.Get("General", "FfbDeviceName", "");
    c.ffbDeviceGuid = ini.Get("General", "FfbDeviceGuid", "");

    c.showExitTimerHud = ini.GetBool("Hud", "ShowExitTimerHud", c.showExitTimerHud);
    c.exitHoldSeconds = Clamp(ini.GetFloat("Hud", "ExitHoldSeconds", c.exitHoldSeconds), 0.f, 10.f);
    c.exitPulseSeconds = Clamp(ini.GetFloat("Hud", "ExitPulseSeconds", c.exitPulseSeconds), 0.05f, 3.f);
    c.exitHudStaySeconds = Clamp(ini.GetFloat("Hud", "ExitHudStaySeconds", c.exitHudStaySeconds), 0.2f, 10.f);
    c.showFeatureNotifications = ini.GetBool("Hud", "ShowFeatureNotifications", c.showFeatureNotifications);
    c.featureNotifySeconds = Clamp(ini.GetFloat("Hud", "FeatureNotifySeconds", c.featureNotifySeconds), 0.2f, 10.f);
    c.hudVerticalPos = Clamp(ini.GetFloat("Hud", "HudVerticalPos", c.hudVerticalPos), 0.15f, 0.85f);
    c.hudScale = Clamp(ini.GetFloat("Hud", "HudScale", c.hudScale), 0.5f, 2.0f);
    c.useOpenXrVrOverlay = ini.GetBool("Hud", "UseOpenXrVrOverlay", c.useOpenXrVrOverlay);
    c.useNativeSubtitleFallback = ini.GetBool("Hud", "UseNativeSubtitleFallback", c.useNativeSubtitleFallback);

    c.planeIdleThreshold = Clamp(ini.GetFloat("ThrottleCurves", "PlaneIdleThreshold", c.planeIdleThreshold), 0.05f, 0.95f);
    c.planeIdleBand = Clamp(ini.GetFloat("ThrottleCurves", "PlaneIdleBand", c.planeIdleBand), 0.f, 0.25f);
    c.planeThrustCurve = Clamp(ini.GetFloat("ThrottleCurves", "PlaneThrustCurve", c.planeThrustCurve), 0.1f, 5.f);
    c.planeAirbrakeEnabled = ini.GetBool("ThrottleCurves", "PlaneAirbrakeEnabled", c.planeAirbrakeEnabled);
    c.planeAirbrakeCurve = Clamp(ini.GetFloat("ThrottleCurves", "PlaneAirbrakeCurve", c.planeAirbrakeCurve), 0.1f, 5.f);
    c.planeAirbrakeMax = Clamp(ini.GetFloat("ThrottleCurves", "PlaneAirbrakeMax", c.planeAirbrakeMax), 0.f, 1.f);
    c.heliHoverCenter = Clamp(ini.GetFloat("ThrottleCurves", "HeliHoverCenter", c.heliHoverCenter), 0.1f, 0.9f);
    c.heliHoverDeadzone = Clamp(ini.GetFloat("ThrottleCurves", "HeliHoverDeadzone", c.heliHoverDeadzone), 0.f, 0.3f);
    c.heliCollectiveCurve = Clamp(ini.GetFloat("ThrottleCurves", "HeliCollectiveCurve", c.heliCollectiveCurve), 0.1f, 5.f);

    for (int i = 0; i < kMaxDevices; ++i) {
        char nk[32], gk[32];
        std::snprintf(nk, sizeof(nk), "D%d_Name", i);
        std::snprintf(gk, sizeof(gk), "D%d_Guid", i);
        c.devices[i].name = ini.Get("Devices", nk, "");
        c.devices[i].guid = ini.Get("Devices", gk, "");
    }

    for (int p = 0; p < PA_Count; ++p) {
        std::string v = ini.Get("PauseMenu", PauseActionKey(p), "");
        if (!v.empty()) c.pauseButtons[p] = ParseChordList(v);
    }

    for (int vkIdx = 0; vkIdx < static_cast<int>(VehicleKind::Count); ++vkIdx) {
        VehicleKind vk = static_cast<VehicleKind>(vkIdx);
        const char* sec = VehicleSectionName(vk);
        VehicleProfileCfg& vp = c.vehicles[vkIdx];
        vp.enabled = ini.GetBool(sec, "Enabled", true);
        vp.blockOtherControllers = ini.GetBool(sec, "BlockOtherControllers", true);
        VehicleFfbCfg defFfb = DefaultVehicleFfb(vk);
        vp.ffb.enabled   = ini.GetBool(sec, "FfbEnabled", defFfb.enabled);
        vp.ffb.intensity = Clamp(ini.GetFloat(sec, "FfbIntensity", defFfb.intensity), 0.0f, 2.0f);
        vp.ffb.advanced  = ini.GetBool(sec, "FfbAdvanced", defFfb.advanced);
        vp.ffb.grip      = Clamp(ini.GetFloat(sec, "FfbGrip", defFfb.grip), 0.0f, 2.0f);
        vp.ffb.skid      = Clamp(ini.GetFloat(sec, "FfbSkid", defFfb.skid), 0.0f, 2.0f);
        vp.ffb.idle      = Clamp(ini.GetFloat(sec, "FfbIdle", defFfb.idle), 0.0f, 2.0f);
        vp.ffb.rev       = Clamp(ini.GetFloat(sec, "FfbRev", defFfb.rev), 0.0f, 2.0f);
        vp.ffb.shiftKick = Clamp(ini.GetFloat(sec, "FfbShiftKick", defFfb.shiftKick), 0.0f, 2.0f);
        vp.ffb.detail    = Clamp(ini.GetFloat(sec, "FfbDetail", defFfb.detail), 0.0f, 2.0f);
        vp.ffb.crash     = Clamp(ini.GetFloat(sec, "FfbCrash", defFfb.crash), 0.0f, 2.0f);
        vp.ffb.damper    = Clamp(ini.GetFloat(sec, "FfbDamper", defFfb.damper), 0.0f, 2.0f);
        vp.vtolUseHeliCurves = ini.GetBool(sec, "VtolUseHeliCurves", vp.vtolUseHeliCurves);
        vp.vtolNozzleThreshold = Clamp(ini.GetFloat(sec, "VtolNozzleThreshold", vp.vtolNozzleThreshold), 0.05f, 1.0f);
        vp.driveMode = ParseDriveMode(ini.Get(sec, "DriveMode", ""), DefaultDriveMode(vk));
        vp.steerLockDeg = Clamp(ini.GetFloat(sec, "SteerLockDegrees", DefaultSteerLockDeg(vk)), 60.f, 1080.f);

        // Single-axis combined thruster defaults (falling back cleanly to legacy [ThrottleCurves] for Plane/Heli)
        float defCenter = (vk == VehicleKind::Plane) ? c.planeIdleThreshold : ((vk == VehicleKind::Helicopter) ? c.heliHoverCenter : 0.50f);
        float defBand = (vk == VehicleKind::Plane) ? c.planeIdleBand : ((vk == VehicleKind::Helicopter) ? c.heliHoverDeadzone : ((vk == VehicleKind::FlyingHybrid) ? 0.08f : 0.04f));
        float defFwdCurve = (vk == VehicleKind::Plane) ? c.planeThrustCurve : ((vk == VehicleKind::Helicopter) ? c.heliCollectiveCurve : 1.00f);
        bool  defRevEn = (vk == VehicleKind::Plane) ? c.planeAirbrakeEnabled : true;
        float defRevCurve = (vk == VehicleKind::Plane) ? c.planeAirbrakeCurve : ((vk == VehicleKind::Helicopter) ? c.heliCollectiveCurve : 1.00f);
        float defRevMax = (vk == VehicleKind::Plane) ? c.planeAirbrakeMax : 1.00f;

        vp.singleAxisCenter = Clamp(ini.GetFloat(sec, "SingleAxisCenter", defCenter), 0.05f, 0.95f);
        vp.singleAxisDeadband = Clamp(ini.GetFloat(sec, "SingleAxisDeadband", defBand), 0.f, 0.30f);
        vp.singleAxisFwdCurve = Clamp(ini.GetFloat(sec, "SingleAxisFwdCurve", defFwdCurve), 0.1f, 5.0f);
        vp.singleAxisRevEnabled = ini.GetBool(sec, "SingleAxisRevEnabled", defRevEn);
        vp.singleAxisRevCurve = Clamp(ini.GetFloat(sec, "SingleAxisRevCurve", defRevCurve), 0.1f, 5.0f);
        vp.singleAxisRevMax = Clamp(ini.GetFloat(sec, "SingleAxisRevMax", defRevMax), 0.f, 1.0f);

        vp.bicyclePumpMode = ini.GetBool(sec, "BicyclePumpMode", vk == VehicleKind::Bicycle);
        vp.bicyclePumpThreshold = Clamp(ini.GetFloat(sec, "BicyclePumpThreshold", 0.28f), 0.08f, 0.85f);
        vp.bicyclePumpSprintCadence = Clamp(ini.GetFloat(sec, "BicyclePumpSprintCadence", 2.60f), 0.8f, 6.0f);
        vp.bicyclePumpDecaySeconds = Clamp(ini.GetFloat(sec, "BicyclePumpDecaySeconds", 0.85f), 0.2f, 3.0f);

        for (int s = 0; s < AS_Count; ++s) {
            const char* slotKey = AxisSlotKey(s);
            AxisStateMode defMode = DefaultSlotStateMode(vk, s);
            std::string key = std::string("Axis.") + slotKey;
            if (ini.Has(sec, key)) {
                AxisBinding primary = AxisBinding::Parse(slotKey, ini.Get(sec, key, ""), defMode);
                if (primary.IsBound()) vp.axes[s].push_back(std::move(primary));
            }
            for (int alt = 2; alt <= 8; ++alt) {
                std::string altKey = key + "." + std::to_string(alt);
                if (ini.Has(sec, altKey)) {
                    AxisBinding extra = AxisBinding::Parse(slotKey, ini.Get(sec, altKey, ""), defMode);
                    if (extra.IsBound()) vp.axes[s].push_back(std::move(extra));
                }
            }
        }
        for (int a = 0; a < A_Count; ++a) {
            std::string key = std::string("Btn.") + ActionKey(a);
            if (ini.Has(sec, key)) {
                vp.buttons[a] = ParseChordList(ini.Get(sec, key, ""));
            }
        }
    }

    out = std::move(c);
    return true;
}

// ============================================================================
// Axis Evaluation (Matches GTA V gameplay & WPF Visualizers 1:1)
// ============================================================================
inline float EvalUnipolar(const DeviceSnapshot* devs, int devCount, const AxisBinding& b, AxisStateMode curState, bool* hasOut = nullptr) {
    if (!b.IsActiveFor(curState) || b.devSlot >= devCount || !devs[b.devSlot].valid) {
        if (hasOut) *hasOut = false;
        return 0.f;
    }
    if (hasOut) *hasOut = true;
    int raw = ReadAxisRaw65k(devs[b.devSlot].state, b.axis);
    int span = b.maxRaw - b.minRaw;
    float t = (span != 0) ? (static_cast<float>(raw - b.minRaw) / static_cast<float>(span)) : 0.f;
    t = Clamp(t, 0.f, 1.f);
    if (b.invert) t = 1.f - t;
    if (t <= b.deadzone) return 0.f;
    float scaled = (b.deadzone < 0.99f) ? ((t - b.deadzone) / (1.f - b.deadzone)) : 0.f;
    scaled = std::pow(Clamp(scaled, 0.f, 1.f), b.curve) * b.sensitivity;
    return Clamp(scaled, 0.f, b.maxOutput);
}

inline float EvalBipolar(const DeviceSnapshot* devs, int devCount, const AxisBinding& b, AxisStateMode curState, bool* hasOut = nullptr) {
    if (!b.IsActiveFor(curState) || b.devSlot >= devCount || !devs[b.devSlot].valid) {
        if (hasOut) *hasOut = false;
        return 0.f;
    }
    if (hasOut) *hasOut = true;
    int raw = ReadAxisRaw65k(devs[b.devSlot].state, b.axis);
    int span = b.maxRaw - b.minRaw;
    float t = (span != 0) ? (static_cast<float>(raw - b.minRaw) / static_cast<float>(span)) : 0.5f;
    t = Clamp(t * 2.f - 1.f, -1.f, 1.f);
    if (b.invert) t = -t;
    float mag = std::fabs(t);
    if (mag <= b.deadzone) return 0.f;
    float scaled = (b.deadzone < 0.99f) ? ((mag - b.deadzone) / (1.f - b.deadzone)) : 0.f;
    scaled = std::pow(Clamp(scaled, 0.f, 1.f), b.curve) * b.sensitivity;
    return Clamp((t < 0.f ? -scaled : scaled), -b.maxOutput, b.maxOutput);
}

inline float EvalUnipolarList(const DeviceSnapshot* devs, int devCount, const std::vector<AxisBinding>& list, AxisStateMode curState, bool* hasOut = nullptr) {
    float best = 0.f;
    bool any = false;
    for (const auto& b : list) {
        bool h = false;
        float v = EvalUnipolar(devs, devCount, b, curState, &h);
        if (h) {
            any = true;
            if (v > best) best = v;
        }
    }
    if (hasOut) *hasOut = any;
    return best;
}

inline float EvalBipolarList(const DeviceSnapshot* devs, int devCount, const std::vector<AxisBinding>& list, AxisStateMode curState, bool* hasOut = nullptr) {
    float sum = 0.f;
    bool any = false;
    for (const auto& b : list) {
        bool h = false;
        float v = EvalBipolar(devs, devCount, b, curState, &h);
        if (h) {
            any = true;
            sum += v;
        }
    }
    if (hasOut) *hasOut = any;
    return Clamp(sum, -1.f, 1.f);
}

inline float EvalFlightLeverList(const DeviceSnapshot* devs, int devCount, const std::vector<AxisBinding>& list, AxisStateMode curState, float centerRef, bool* hasOut = nullptr) {
    float bestVal = 0.f;
    float bestDist = -1.f;
    bool any = false;
    for (const auto& b : list) {
        bool h = false;
        float v = EvalUnipolar(devs, devCount, b, curState, &h);
        if (h) {
            any = true;
            float dist = std::fabs(v - centerRef);
            if (dist > bestDist) {
                bestDist = dist;
                bestVal = v;
            }
        }
    }
    if (hasOut) *hasOut = any;
    return bestVal;
}

struct BicyclePumpTracker {
    int lastFoot = 0; // -1 = left, +1 = right, 0 = none yet
    bool leftLatched = false;
    bool rightLatched = false;
    float leftPeak = 0.f;
    float rightPeak = 0.f;
    float leftValley = 0.f;
    float rightValley = 0.f;
    uint64_t strokes[16] = {};
    int strokeHead = 0;
    int strokeCount = 0;
    uint64_t lastStrokeMs = 0;
    float pedalOut = 0.f;
    float cadenceHz = 0.f;
    bool sprint = false;

    void Reset() {
        lastFoot = 0;
        leftLatched = false;
        rightLatched = false;
        leftPeak = 0.f;
        rightPeak = 0.f;
        leftValley = 0.f;
        rightValley = 0.f;
        strokeHead = 0;
        strokeCount = 0;
        lastStrokeMs = 0;
        pedalOut = 0.f;
        cadenceHz = 0.f;
        sprint = false;
    }

    void RecordStroke(uint64_t nowMs) {
        strokes[strokeHead] = nowMs;
        strokeHead = (strokeHead + 1) % 16;
        if (strokeCount < 16) ++strokeCount;
        lastStrokeMs = nowMs;
    }

    void Update(float leftVal, float rightVal, float brakeVal, uint64_t nowMs, const VehicleProfileCfg& vp) {
        if (brakeVal > 0.25f) {
            Reset();
            return;
        }
        float th = vp.bicyclePumpThreshold;
        float rel = th * 0.72f;
        const float dropRel = 0.14f;
        const float rePressDelta = 0.10f;
        uint64_t idleMs = static_cast<uint64_t>(vp.bicyclePumpDecaySeconds * 1000.f);
        bool leftTriggered = false;
        bool rightTriggered = false;

        if (!leftLatched) {
            leftValley = (std::min)(leftValley, leftVal);
            if (leftVal >= th && (leftValley <= rel || leftVal >= leftValley + rePressDelta)) {
                leftLatched = true;
                leftPeak = leftVal;
                if (lastFoot != -1 || lastStrokeMs == 0 || (nowMs - lastStrokeMs) > idleMs) {
                    lastFoot = -1;
                    RecordStroke(nowMs);
                    leftTriggered = true;
                }
            }
        } else {
            leftPeak = (std::max)(leftPeak, leftVal);
            if (leftVal <= rel || leftVal <= (leftPeak - dropRel)) {
                leftLatched = false;
                leftValley = leftVal;
            }
        }

        if (!rightLatched) {
            rightValley = (std::min)(rightValley, rightVal);
            if (rightVal >= th && (rightValley <= rel || rightVal >= rightValley + rePressDelta)) {
                rightLatched = true;
                rightPeak = rightVal;
                if (lastFoot != 1 || lastStrokeMs == 0 || (nowMs - lastStrokeMs) > idleMs) {
                    lastFoot = 1;
                    RecordStroke(nowMs);
                    rightTriggered = true;
                }
            }
        } else {
            rightPeak = (std::max)(rightPeak, rightVal);
            if (rightVal <= rel || rightVal <= (rightPeak - dropRel)) {
                rightLatched = false;
                rightValley = rightVal;
            }
        }

        // Cross-foot re-arm on overlap so fast partial lifts never drop strokes
        if (rightTriggered && leftLatched && leftVal < 0.90f) {
            leftLatched = false;
            leftValley = leftVal;
        }
        if (leftTriggered && rightLatched && rightVal < 0.90f) {
            rightLatched = false;
            rightValley = rightVal;
        }

        if (lastStrokeMs == 0) {
            pedalOut = 0.f;
            cadenceHz = 0.f;
            sprint = false;
            return;
        }

        uint64_t ageMs = nowMs >= lastStrokeMs ? (nowMs - lastStrokeMs) : 0;
        uint64_t decayMs = static_cast<uint64_t>((std::max)(0.2f, vp.bicyclePumpDecaySeconds) * 1000.f);
        if (ageMs > decayMs) {
            pedalOut = 0.f;
            cadenceHz = 0.f;
            sprint = false;
            return;
        }

        int recent = 0;
        uint64_t newest = 0, oldest = UINT64_MAX;
        for (int i = 0; i < strokeCount; ++i) {
            uint64_t ts = strokes[i];
            if (ts > 0 && nowMs >= ts && (nowMs - ts) <= 1500) {
                ++recent;
                if (ts > newest) newest = ts;
                if (ts < oldest) oldest = ts;
            }
        }
        if (recent >= 2 && newest > oldest) {
            float spanSec = static_cast<float>(newest - oldest) / 1000.f;
            cadenceHz = static_cast<float>(recent - 1) / (std::max)(0.12f, spanSec);
        } else {
            cadenceHz = 0.85f;
        }

        float decayFactor = 1.0f;
        if (ageMs > 240 && decayMs > 240) {
            decayFactor = Clamp(1.0f - static_cast<float>(ageMs - 240) / static_cast<float>(decayMs - 240), 0.f, 1.f);
        }
        float normCad = Clamp(cadenceHz / (std::max)(0.8f, vp.bicyclePumpSprintCadence), 0.f, 1.f);
        pedalOut = Clamp((0.30f + 0.70f * normCad) * decayFactor, 0.f, 1.f);
        sprint = (cadenceHz >= vp.bicyclePumpSprintCadence) && (decayFactor > 0.75f);
    }
};

struct VehicleEval {
    bool hasSteer = false;
    bool hasThrottle = false;
    bool hasBrake = false;
    bool hasClutch = false;
    bool hasHandbrake = false;
    bool hasPitch = false;
    bool hasRoll = false;
    bool hasYaw = false;
    bool hasFlightThrottle = false;
    bool hasLean = false;
    bool hasBowTrim = false;
    bool hasDepth = false;
    bool hasUtilityPitch = false;

    float steer = 0.f;          // lock-scaled -1..+1
    float steerRaw = 0.f;       // unscaled -1..+1
    float throttle = 0.f;       // 0..1
    float brake = 0.f;          // 0..1
    float clutch = 0.f;         // 0..1
    float handbrake = 0.f;      // 0..1
    float pitch = 0.f;          // -1..+1
    float roll = 0.f;           // -1..+1
    float yaw = 0.f;            // -1..+1
    float flightLever = 0.f;    // 0..1
    float thrustUp = 0.f;       // 0..1 (forward thrust / ascend collective)
    float brakeDown = 0.f;      // 0..1 (airbrake / reverse / descend collective)
    float leanPitch = 0.f;      // -1..+1
    float bowTrim = 0.f;        // -1..+1
    float subAscend = 0.f;      // 0..1
    float subDescend = 0.f;     // 0..1
    float utilityPitch = 0.f;   // -1..+1
    float pumpLeftVal = 0.f;
    float pumpRightVal = 0.f;
    float pumpPedalOut = 0.f;
    float pumpCadenceHz = 0.f;
    bool  pumpSprint = false;
    float slots[AS_Count] = {}; // shaped slot values for UI live readout
};

inline void EvaluateVehicle(const PeripheralsConfig& cfg, VehicleKind kind, AxisStateMode curState, bool vtolHover,
                            const DeviceSnapshot* devs, int devCount, VehicleEval& o,
                            BicyclePumpTracker* bikePump = nullptr, uint64_t nowMs = 0, float extraDigitalBrake = 0.f) {
    o = VehicleEval{};
    const auto& vp = cfg.vehicles[static_cast<int>(kind)];

    o.steerRaw = EvalBipolarList(devs, devCount, vp.axes[AS_Steer], curState, &o.hasSteer);
    float steerScale = cfg.hardwareWheelLockDeg / (std::max)(30.f, vp.steerLockDeg);
    o.steer = o.hasSteer ? Clamp(o.steerRaw * steerScale, -1.f, 1.f) : 0.f;
    o.throttle = EvalUnipolarList(devs, devCount, vp.axes[AS_Throttle], curState, &o.hasThrottle);
    o.brake = EvalUnipolarList(devs, devCount, vp.axes[AS_Brake], curState, &o.hasBrake);
    o.clutch = EvalUnipolarList(devs, devCount, vp.axes[AS_Clutch], curState, &o.hasClutch);
    o.handbrake = EvalUnipolarList(devs, devCount, vp.axes[AS_Handbrake], curState, &o.hasHandbrake);

    o.pitch = EvalBipolarList(devs, devCount, vp.axes[AS_Pitch], curState, &o.hasPitch);
    o.roll = EvalBipolarList(devs, devCount, vp.axes[AS_Roll], curState, &o.hasRoll);
    o.yaw = EvalBipolarList(devs, devCount, vp.axes[AS_Yaw], curState, &o.hasYaw);

    bool hasPedL = false, hasPedR = false;
    float pedL = EvalUnipolarList(devs, devCount, vp.axes[AS_PedalLeft], curState, &hasPedL);
    float pedR = EvalUnipolarList(devs, devCount, vp.axes[AS_PedalRight], curState, &hasPedR);
    if (kind != VehicleKind::Bicycle && (hasPedL || hasPedR)) {
        float diff = pedR - pedL;
        o.yaw = Clamp(o.yaw + diff, -1.f, 1.f);
        o.hasYaw = true;
    }

    float leverCenter = (kind == VehicleKind::Plane && vtolHover && vp.vtolUseHeliCurves) ? cfg.heliHoverCenter : vp.singleAxisCenter;
    o.flightLever = EvalFlightLeverList(devs, devCount, vp.axes[AS_FlightThrottle], curState, leverCenter, &o.hasFlightThrottle);
    if (o.hasFlightThrottle) {
        if (kind == VehicleKind::Plane && vtolHover && vp.vtolUseHeliCurves) {
            float lo = cfg.heliHoverCenter - cfg.heliHoverDeadzone;
            float hi = cfg.heliHoverCenter + cfg.heliHoverDeadzone;
            if (o.flightLever > hi && hi < 1.f)
                o.thrustUp = std::pow((o.flightLever - hi) / (1.f - hi), cfg.heliCollectiveCurve);
            else if (o.flightLever < lo && lo > 0.f)
                o.brakeDown = std::pow((lo - o.flightLever) / lo, cfg.heliCollectiveCurve);
        } else {
            float lo = (std::max)(0.f, vp.singleAxisCenter - vp.singleAxisDeadband);
            float hi = (std::min)(0.99f, vp.singleAxisCenter + vp.singleAxisDeadband);
            if (o.flightLever > hi)
                o.thrustUp = std::pow((o.flightLever - hi) / (1.f - hi), vp.singleAxisFwdCurve);
            else if (o.flightLever < lo && lo > 0.f && vp.singleAxisRevEnabled)
                o.brakeDown = std::pow((lo - o.flightLever) / lo, vp.singleAxisRevCurve) * vp.singleAxisRevMax;
        }

        // For surface / road / bicycle / ground hybrid vehicles, route Single-Axis Thruster into Gas & Brake/Reverse!
        bool mergeSurface = (kind == VehicleKind::Car || kind == VehicleKind::Motorcycle ||
                             kind == VehicleKind::Bicycle || kind == VehicleKind::Boat ||
                             ((kind == VehicleKind::FlyingHybrid || kind == VehicleKind::Submarine) &&
                              curState == AxisStateMode::Ground));
        if (mergeSurface) {
            o.throttle = (std::max)(o.throttle, o.thrustUp);
            o.hasThrottle = true;
            o.brake = (std::max)(o.brake, o.brakeDown);
            o.hasBrake = true;
        }
    }

    o.leanPitch = EvalBipolarList(devs, devCount, vp.axes[AS_LeanPitch], curState, &o.hasLean);
    o.bowTrim = EvalBipolarList(devs, devCount, vp.axes[AS_BowTrim], curState, &o.hasBowTrim);
    bool hasAsc = false, hasDesc = false;
    o.subAscend = EvalUnipolarList(devs, devCount, vp.axes[AS_SubAscend], curState, &hasAsc);
    o.subDescend = EvalUnipolarList(devs, devCount, vp.axes[AS_SubDescend], curState, &hasDesc);
    o.hasDepth = hasAsc || hasDesc;
    o.utilityPitch = EvalBipolarList(devs, devCount, vp.axes[AS_UtilityPitch], curState, &o.hasUtilityPitch);

    if (kind == VehicleKind::Bicycle && vp.bicyclePumpMode) {
        o.pumpLeftVal = hasPedL ? pedL : o.clutch;
        o.pumpRightVal = hasPedR ? pedR : o.throttle;
        if (bikePump) {
            bikePump->Update(o.pumpLeftVal, o.pumpRightVal, (std::max)(o.brake, extraDigitalBrake), nowMs, vp);
            o.pumpPedalOut = bikePump->pedalOut;
            o.pumpCadenceHz = bikePump->cadenceHz;
            o.pumpSprint = bikePump->sprint;
        }
    }

    o.slots[AS_Steer] = o.steer;
    o.slots[AS_Throttle] = o.throttle;
    o.slots[AS_Brake] = o.brake;
    o.slots[AS_Clutch] = o.clutch;
    o.slots[AS_Handbrake] = o.handbrake;
    o.slots[AS_Pitch] = o.pitch;
    o.slots[AS_Roll] = o.roll;
    o.slots[AS_Yaw] = o.yaw;
    o.slots[AS_FlightThrottle] = o.flightLever;
    o.slots[AS_PedalLeft] = pedL;
    o.slots[AS_PedalRight] = pedR;
    o.slots[AS_LeanPitch] = o.leanPitch;
    o.slots[AS_BowTrim] = o.bowTrim;
    o.slots[AS_SubAscend] = o.subAscend;
    o.slots[AS_SubDescend] = o.subDescend;
    o.slots[AS_UtilityPitch] = o.utilityPitch;
}

// ============================================================================
// DirectInput Dynamic Device Manager (Opens all connected controllers 0..65535)
// ============================================================================
struct ManagedDIDev {
    IDirectInputDevice8A* dev = nullptr;
    DIDEVICEINSTANCEA inst{};
    bool connected = false;
    bool valid = false;
    bool isDriving = false;
    bool hasFfb = false;
    DIJOYSTATE2 state{};
    DWORD numButtons = 0;
    DWORD numPovs = 0;
    bool hasAxis[static_cast<int>(Axis::Count)] = {};
};

inline BOOL CALLBACK FreeformEnumObjCb(LPCDIDEVICEOBJECTINSTANCEA obj, LPVOID ctx) {
    auto* m = static_cast<ManagedDIDev*>(ctx);
    if ((obj->dwType & DIDFT_FFACTUATOR) != 0) m->hasFfb = true;
    if (obj->guidType == GUID_XAxis) m->hasAxis[static_cast<int>(Axis::X)] = true;
    else if (obj->guidType == GUID_YAxis) m->hasAxis[static_cast<int>(Axis::Y)] = true;
    else if (obj->guidType == GUID_ZAxis) m->hasAxis[static_cast<int>(Axis::Z)] = true;
    else if (obj->guidType == GUID_RxAxis) m->hasAxis[static_cast<int>(Axis::RX)] = true;
    else if (obj->guidType == GUID_RyAxis) m->hasAxis[static_cast<int>(Axis::RY)] = true;
    else if (obj->guidType == GUID_RzAxis) m->hasAxis[static_cast<int>(Axis::RZ)] = true;
    else if (obj->guidType == GUID_Slider) {
        if (!m->hasAxis[static_cast<int>(Axis::Slider0)]) m->hasAxis[static_cast<int>(Axis::Slider0)] = true;
        else m->hasAxis[static_cast<int>(Axis::Slider1)] = true;
    }
    return DIENUM_CONTINUE;
}

inline BOOL CALLBACK FreeformEnumDevCb(LPCDIDEVICEINSTANCEA inst, LPVOID ctx) {
    static_cast<std::vector<DIDEVICEINSTANCEA>*>(ctx)->push_back(*inst);
    return DIENUM_CONTINUE;
}

class FreeformDIManager {
public:
    bool Init(HINSTANCE hInst) {
        if (di_) return true;
        if (FAILED(DirectInput8Create(hInst, DIRECTINPUT_VERSION, IID_IDirectInput8A,
                                      reinterpret_cast<void**>(&di_), nullptr)))
            return false;
        WNDCLASSEXA wc{};
        wc.cbSize = sizeof(wc);
        wc.lpfnWndProc = DefWindowProcA;
        wc.hInstance = hInst;
        wc.lpszClassName = "GTAVPeripherals_HiddenDI";
        RegisterClassExA(&wc);
        hwnd_ = CreateWindowExA(WS_EX_TOOLWINDOW, wc.lpszClassName, "", WS_POPUP, 0, 0, 1, 1,
                                nullptr, nullptr, hInst, nullptr);
        Rescan();
        return true;
    }

    void Shutdown() {
        for (auto& d : rawDevs_) {
            if (d.dev) { d.dev->Unacquire(); d.dev->Release(); d.dev = nullptr; }
        }
        rawDevs_.clear();
        if (di_) { di_->Release(); di_ = nullptr; }
        if (hwnd_) { DestroyWindow(hwnd_); hwnd_ = nullptr; }
    }

    void Rescan() {
        if (!di_) return;
        std::vector<DIDEVICEINSTANCEA> attached;
        di_->EnumDevices(DI8DEVCLASS_GAMECTRL, FreeformEnumDevCb, &attached, DIEDFL_ATTACHEDONLY);

        for (auto& d : rawDevs_) d.connected = false;
        for (const auto& inst : attached) {
            bool found = false;
            for (auto& d : rawDevs_) {
                if (IsEqualGUID(d.inst.guidInstance, inst.guidInstance)) {
                    d.connected = true;
                    found = true;
                    break;
                }
            }
            if (!found) {
                ManagedDIDev m{};
                m.inst = inst;
                if (SUCCEEDED(di_->CreateDevice(inst.guidInstance, &m.dev, nullptr)) && m.dev) {
                    if (SUCCEEDED(m.dev->SetDataFormat(&c_dfDIJoystick2)) &&
                        SUCCEEDED(m.dev->SetCooperativeLevel(hwnd_, DISCL_NONEXCLUSIVE | DISCL_BACKGROUND))) {
                        DIPROPRANGE pr{};
                        pr.diph.dwSize = sizeof(DIPROPRANGE);
                        pr.diph.dwHeaderSize = sizeof(DIPROPHEADER);
                        pr.diph.dwHow = DIPH_DEVICE;
                        pr.lMin = 0;
                        pr.lMax = 65535;
                        m.dev->SetProperty(DIPROP_RANGE, &pr.diph);

                        DIPROPDWORD pd{};
                        pd.diph.dwSize = sizeof(DIPROPDWORD);
                        pd.diph.dwHeaderSize = sizeof(DIPROPHEADER);
                        pd.diph.dwHow = DIPH_DEVICE;
                        pd.dwData = 0;
                        m.dev->SetProperty(DIPROP_DEADZONE, &pd.diph);

                        DIDEVCAPS caps{};
                        caps.dwSize = sizeof(caps);
                        if (SUCCEEDED(m.dev->GetCapabilities(&caps))) {
                            m.numButtons = caps.dwButtons;
                            m.numPovs = caps.dwPOVs;
                            m.hasFfb = (caps.dwFlags & DIDC_FORCEFEEDBACK) != 0;
                        }
                        m.isDriving = (GET_DIDEVICE_TYPE(inst.dwDevType) == DI8DEVTYPE_DRIVING);
                        m.dev->EnumObjects(FreeformEnumObjCb, &m, DIDFT_AXIS);
                        m.dev->Acquire();
                        m.connected = true;
                        rawDevs_.push_back(m);
                    } else {
                        m.dev->Release();
                    }
                }
            }
        }
    }

    void PollAll() {
        for (auto& d : rawDevs_) {
            d.valid = false;
            if (!d.connected || !d.dev) continue;
            HRESULT hr = d.dev->Poll();
            if (hr == DIERR_INPUTLOST || hr == DIERR_NOTACQUIRED) {
                d.dev->Acquire();
                hr = d.dev->Poll();
            }
            if (SUCCEEDED(hr) && SUCCEEDED(d.dev->GetDeviceState(sizeof(DIJOYSTATE2), &d.state))) {
                d.valid = true;
            }
        }
    }

    // Maps config D0..D15 slots to connected raw DirectInput devices
    void BuildSnapshots(const PeripheralsConfig& cfg, DeviceSnapshot* outSnaps, int* outRawIndices = nullptr) const {
        for (int i = 0; i < kMaxDevices; ++i) {
            outSnaps[i] = DeviceSnapshot{};
            if (outRawIndices) outRawIndices[i] = -1;
        }
        std::vector<bool> used(rawDevs_.size(), false);
        for (int s = 0; s < kMaxDevices; ++s) {
            const std::string& g = Trim(cfg.devices[s].guid);
            const std::string& n = Trim(cfg.devices[s].name);
            if (g.empty() && n.empty()) continue;

            int match = -1;
            if (!g.empty()) {
                for (size_t i = 0; i < rawDevs_.size(); ++i) {
                    if (used[i] || !rawDevs_[i].connected) continue;
                    if (Lower(FormatGuidUpper(rawDevs_[i].inst.guidInstance)) == Lower(g)) {
                        match = static_cast<int>(i);
                        break;
                    }
                }
            }
            if (match < 0 && !n.empty()) {
                for (size_t i = 0; i < rawDevs_.size(); ++i) {
                    if (used[i] || !rawDevs_[i].connected) continue;
                    if (ContainsCI(rawDevs_[i].inst.tszProductName, n) ||
                        ContainsCI(rawDevs_[i].inst.tszInstanceName, n)) {
                        match = static_cast<int>(i);
                        break;
                    }
                }
            }
            if (match >= 0) {
                used[match] = true;
                outSnaps[s].valid = rawDevs_[match].valid;
                outSnaps[s].state = rawDevs_[match].state;
                if (outRawIndices) outRawIndices[s] = match;
            }
        }

        // Wheel-only / USB-rename fallback: determine which slot Car Steering is bound to (normally D1,
        // or D0 if user custom-bound their wheel to D0). If that wheel slot is still unmatched,
        // automatically map the first unused connected FFB or Driving DirectInput wheel to it.
        int wheelSlot = 1;
        const auto& carSteer = cfg.vehicles[static_cast<int>(VehicleKind::Car)].axes[AS_Steer];
        if (!carSteer.empty() && carSteer[0].devSlot >= 0 && carSteer[0].devSlot < kMaxDevices) {
            wheelSlot = carSteer[0].devSlot;
        }
        if (!outSnaps[wheelSlot].valid) {
            int fallback = -1;
            for (size_t i = 0; i < rawDevs_.size(); ++i) {
                if (used[i] || !rawDevs_[i].connected) continue;
                if (rawDevs_[i].hasFfb || rawDevs_[i].isDriving ||
                    ContainsCI(rawDevs_[i].inst.tszProductName, "Wheel") ||
                    ContainsCI(rawDevs_[i].inst.tszProductName, "G920") ||
                    ContainsCI(rawDevs_[i].inst.tszProductName, "G29") ||
                    ContainsCI(rawDevs_[i].inst.tszProductName, "G923") ||
                    ContainsCI(rawDevs_[i].inst.tszProductName, "Driving Force")) {
                    fallback = static_cast<int>(i);
                    break;
                }
            }
            if (fallback >= 0) {
                used[fallback] = true;
                outSnaps[wheelSlot].valid = rawDevs_[fallback].valid;
                outSnaps[wheelSlot].state = rawDevs_[fallback].state;
                if (outRawIndices) outRawIndices[wheelSlot] = fallback;
            }
        }
    }

    const std::vector<ManagedDIDev>& RawDevices() const { return rawDevs_; }

private:
    IDirectInput8A* di_ = nullptr;
    HWND hwnd_ = nullptr;
    std::vector<ManagedDIDev> rawDevs_;
};

}  // namespace gp

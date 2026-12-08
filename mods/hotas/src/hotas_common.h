// hotas_common.h - shared code for GTAV_HOTAS.asi, HOTAS_InputTester.exe, and PeripheralsDI.dll
// Config parsing, DirectInput8 device wrapper, axis shaping, button chords, and pause bindings.
#pragma once

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#ifndef NOMINMAX
#define NOMINMAX
#endif
#define DIRECTINPUT_VERSION 0x0800
#include <windows.h>
#include <dinput.h>

#include <algorithm>
#include <cctype>
#include <cstdarg>
#include <cmath>
#include <cstdio>
#include <cstdlib>
#include <cstring>
#include <fstream>
#include <map>
#include <string>
#include <unordered_set>
#include <vector>

namespace hotas {

// ----------------------------------------------------------------------------
// String helpers
// ----------------------------------------------------------------------------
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

inline bool ContainsCI(const std::string& hay, const std::string& needle) {
    if (needle.empty()) return false;
    return Lower(hay).find(Lower(needle)) != std::string::npos;
}

inline std::string FormatGuidUpper(const GUID& g) {
    char buf[64];
    snprintf(buf, sizeof(buf), "{%08lX-%04X-%04X-%02X%02X-%02X%02X%02X%02X%02X%02X}", g.Data1, g.Data2, g.Data3,
             g.Data4[0], g.Data4[1], g.Data4[2], g.Data4[3], g.Data4[4], g.Data4[5], g.Data4[6], g.Data4[7]);
    return buf;
}

inline bool InstanceMatches(const DIDEVICEINSTANCEA& inst, const std::string& substr) {
    return ContainsCI(inst.tszProductName, substr) || ContainsCI(inst.tszInstanceName, substr);
}

inline bool MatchesDeviceFilter(const DIDEVICEINSTANCEA& inst, const std::string& guidStr, const std::string& substr) {
    std::string tg = Trim(guidStr);
    if (!tg.empty()) return Lower(FormatGuidUpper(inst.guidInstance)) == Lower(tg);
    std::string ts = Trim(substr);
    if (!ts.empty()) return InstanceMatches(inst, ts);
    return false;
}

inline std::vector<std::string> SplitList(const std::string& s) {
    std::vector<std::string> out;
    std::string cur;
    for (char c : s) {
        if (c == ',' || c == '|' || c == '+' || std::isspace(static_cast<unsigned char>(c))) {
            if (!cur.empty()) out.push_back(cur);
            cur.clear();
        } else {
            cur.push_back(c);
        }
    }
    if (!cur.empty()) out.push_back(cur);
    return out;
}

// Splits a binding string by ',' or '|' (alternatives), preserving '+'/'&' inside each chord token
inline std::vector<std::string> SplitAlternatives(const std::string& s) {
    std::vector<std::string> out;
    std::string cur;
    for (size_t i = 0; i < s.size(); ++i) {
        char c = s[i];
        if (c == ',' || c == '|') {
            std::string t = Trim(cur);
            if (!t.empty()) out.push_back(t);
            cur.clear();
        } else if (std::isspace(static_cast<unsigned char>(c))) {
            // Whitespace separates alternatives UNLESS adjacent to '+' or '&' (e.g. "3 + 4")
            size_t prev = cur.size();
            while (prev > 0 && std::isspace(static_cast<unsigned char>(cur[prev - 1]))) --prev;
            size_t next = i + 1;
            while (next < s.size() && std::isspace(static_cast<unsigned char>(s[next]))) ++next;
            bool prevPlus = prev > 0 && (cur[prev - 1] == '+' || cur[prev - 1] == '&');
            bool nextPlus = next < s.size() && (s[next] == '+' || s[next] == '&');
            if (prevPlus || nextPlus) {
                i = next - 1;
            } else {
                std::string t = Trim(cur);
                if (!t.empty()) out.push_back(t);
                cur.clear();
            }
        } else {
            cur.push_back(c);
        }
    }
    std::string t = Trim(cur);
    if (!t.empty()) out.push_back(t);
    return out;
}

inline bool ParseInt(const std::string& s, int& out) {
    std::string t = Trim(s);
    if (t.empty()) return false;
    char* end = nullptr;
    long v = std::strtol(t.c_str(), &end, 0);  // base 0: accepts 0x78, 120, -1
    if (end == t.c_str()) return false;
    out = static_cast<int>(v);
    return true;
}

// ----------------------------------------------------------------------------
// Minimal INI parser (supports inline ';' and '#' comments, case-insensitive)
// ----------------------------------------------------------------------------
class IniFile {
public:
    bool Load(const std::string& path) {
        kv_.clear();
        std::ifstream f(path);
        if (!f.is_open()) return false;
        std::string line, section;
        while (std::getline(f, line)) {
            size_t c = line.find_first_of(";#");
            if (c != std::string::npos) line = line.substr(0, c);
            line = Trim(line);
            if (line.empty()) continue;
            if (line.front() == '[') {
                size_t e = line.find(']');
                section = Lower(Trim(line.substr(1, e == std::string::npos ? std::string::npos : e - 1)));
                continue;
            }
            size_t eq = line.find('=');
            if (eq == std::string::npos) continue;
            std::string key = Lower(Trim(line.substr(0, eq)));
            std::string val = Trim(line.substr(eq + 1));
            if (val.size() >= 2 && val.front() == '"' && val.back() == '"') val = val.substr(1, val.size() - 2);
            kv_[section + "." + key] = val;
        }
        return true;
    }

    bool Has(const char* sec, const char* key) const { return kv_.count(K(sec, key)) != 0; }

    std::string Get(const char* sec, const char* key, const std::string& def) const {
        auto it = kv_.find(K(sec, key));
        return it == kv_.end() ? def : it->second;
    }
    int GetInt(const char* sec, const char* key, int def) const {
        int v;
        return ParseInt(Get(sec, key, ""), v) ? v : def;
    }
    float GetFloat(const char* sec, const char* key, float def) const {
        std::string s = Get(sec, key, "");
        if (s.empty()) return def;
        char* end = nullptr;
        float v = std::strtof(s.c_str(), &end);
        return end == s.c_str() ? def : v;
    }
    bool GetBool(const char* sec, const char* key, bool def) const {
        std::string s = Lower(Get(sec, key, ""));
        if (s == "1" || s == "true" || s == "yes" || s == "on") return true;
        if (s == "0" || s == "false" || s == "no" || s == "off") return false;
        return def;
    }

private:
    static std::string K(const char* s, const char* k) { return Lower(s) + "." + Lower(k); }
    std::map<std::string, std::string> kv_;
};

// ----------------------------------------------------------------------------
// Axes
// ----------------------------------------------------------------------------
constexpr LONG kAxisRange = 10000;  // all axes are scaled to [-10000, 10000]

enum class Axis { None = -1, X = 0, Y, Z, RX, RY, RZ, Slider0, Slider1, Count };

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

inline Axis ParseAxis(const std::string& sIn, Axis def) {
    std::string s = Lower(Trim(sIn));
    if (s.empty()) return def;
    if (s == "-1" || s == "none" || s == "off") return Axis::None;
    if (s == "x" || s == "lx") return Axis::X;
    if (s == "y" || s == "ly") return Axis::Y;
    if (s == "z" || s == "lz") return Axis::Z;
    if (s == "rx" || s == "lrx") return Axis::RX;
    if (s == "ry" || s == "lry") return Axis::RY;
    if (s == "rz" || s == "lrz") return Axis::RZ;
    if (s == "slider0" || s == "slider" || s == "rglslider[0]" || s == "rglslider0" || s == "u") return Axis::Slider0;
    if (s == "slider1" || s == "rglslider[1]" || s == "rglslider1" || s == "v") return Axis::Slider1;
    return def;
}

inline DWORD AxisOffset(Axis a) {
    switch (a) {
        case Axis::X: return DIJOFS_X;
        case Axis::Y: return DIJOFS_Y;
        case Axis::Z: return DIJOFS_Z;
        case Axis::RX: return DIJOFS_RX;
        case Axis::RY: return DIJOFS_RY;
        case Axis::RZ: return DIJOFS_RZ;
        case Axis::Slider0: return DIJOFS_SLIDER(0);
        case Axis::Slider1: return DIJOFS_SLIDER(1);
        default: return 0;
    }
}

inline LONG ReadAxisRaw(const DIJOYSTATE2& js, Axis a) {
    switch (a) {
        case Axis::X: return js.lX;
        case Axis::Y: return js.lY;
        case Axis::Z: return js.lZ;
        case Axis::RX: return js.lRx;
        case Axis::RY: return js.lRy;
        case Axis::RZ: return js.lRz;
        case Axis::Slider0: return js.rglSlider[0];
        case Axis::Slider1: return js.rglSlider[1];
        default: return 0;
    }
}

inline float Clamp(float v, float lo, float hi) { return v < lo ? lo : (v > hi ? hi : v); }

// raw -> [-1, 1]
inline float NormAxis(LONG raw) { return Clamp(static_cast<float>(raw) / static_cast<float>(kAxisRange), -1.f, 1.f); }

struct AxisCfg {
    Axis axis = Axis::None;
    bool invert = false;
    float deadzone = 0.05f;
    float curve = 1.0f;        // response exponent: 1 = linear, >1 = softer centre
    float sensitivity = 1.0f;  // output multiplier (clamped afterwards)
    float maxOutput = 1.0f;    // authority cap [0, 1]
};

inline float ApplyCurve(float a, float curve) {
    if (curve < 0.1f) curve = 0.1f;
    return std::pow(Clamp(a, 0.f, 1.f), curve);
}

// Centred axis (stick, twist, rocker): output [-maxOutput, maxOutput]
inline float ShapeBipolar(float v, const AxisCfg& c) {
    if (c.invert) v = -v;
    float dz = Clamp(c.deadzone, 0.f, 0.95f);
    float a = std::fabs(v);
    if (a <= dz) return 0.f;
    a = (a - dz) / (1.f - dz);
    a = ApplyCurve(a, c.curve) * c.sensitivity;
    a = Clamp(a, 0.f, Clamp(c.maxOutput, 0.f, 1.f));
    return v < 0 ? -a : a;
}

// One-directional axis (pedal, throttle lever): output [0, maxOutput]
// norm is the raw axis in [-1,1]; -1 => 0%, +1 => 100% (before invert)
inline float ShapeUnipolar(float norm, const AxisCfg& c) {
    float v = (norm + 1.f) * 0.5f;
    if (c.invert) v = 1.f - v;
    float dz = Clamp(c.deadzone, 0.f, 0.95f);
    if (v <= dz) return 0.f;
    v = (v - dz) / (1.f - dz);
    v = ApplyCurve(v, c.curve) * c.sensitivity;
    return Clamp(v, 0.f, Clamp(c.maxOutput, 0.f, 1.f));
}

enum class FlightTarget { None = 0, Pitch, Roll, Yaw };

inline const char* TargetName(FlightTarget t) {
    switch (t) {
        case FlightTarget::Pitch: return "Pitch";
        case FlightTarget::Roll: return "Roll";
        case FlightTarget::Yaw: return "Yaw";
        default: return "None";
    }
}

inline FlightTarget ParseTarget(const std::string& sIn, FlightTarget def) {
    std::string s = Lower(Trim(sIn));
    if (s.empty()) return def;
    if (s == "-1" || s == "none" || s == "off" || s == "disabled") return FlightTarget::None;
    if (s == "pitch") return FlightTarget::Pitch;
    if (s == "roll" || s == "bank") return FlightTarget::Roll;
    if (s == "yaw" || s == "rudder") return FlightTarget::Yaw;
    return def;
}

enum class PedalsMode { Differential = 0, SingleAxis = 1 };

inline const char* PedalsModeName(PedalsMode m) {
    return m == PedalsMode::SingleAxis ? "SingleAxis" : "Differential";
}

inline PedalsMode ParsePedalsMode(const std::string& sIn, PedalsMode def) {
    std::string s = Lower(Trim(sIn));
    if (s.empty()) return def;
    if (s == "single" || s == "singleaxis" || s == "rudder" || s == "bipolar" || s == "1axis")
        return PedalsMode::SingleAxis;
    if (s == "diff" || s == "differential" || s == "dual" || s == "2pedal" || s == "2pedals")
        return PedalsMode::Differential;
    return def;
}

struct VehicleAxesCfg {
    AxisCfg pitch{Axis::Y, false, 0.05f, 1.5f, 1.0f, 1.0f};
    FlightTarget pitchTarget = FlightTarget::Pitch;

    AxisCfg stickX{Axis::X, false, 0.05f, 1.5f, 1.0f, 1.0f};
    FlightTarget stickXTarget = FlightTarget::Roll;

    AxisCfg twist{Axis::RZ, false, 0.10f, 1.5f, 1.0f, 1.0f};
    FlightTarget twistTarget = FlightTarget::Yaw;

    AxisCfg rocker{Axis::Slider0, false, 0.10f, 1.2f, 1.0f, 1.0f};
    FlightTarget rockerTarget = FlightTarget::Yaw;

    bool pedalsEnabled = false;
    FlightTarget pedalsTarget = FlightTarget::Yaw;
    PedalsMode pedalsMode = PedalsMode::Differential;
    bool pedalsSwap = false;
    float pedalsSensitivity = 1.0f;
    float pedalsMaxOutput = 1.0f;
    AxisCfg clutch{Axis::Slider0, true, 0.05f, 1.0f, 1.0f, 1.0f};
    AxisCfg gas{Axis::Y, true, 0.05f, 1.0f, 1.0f, 1.0f};
    AxisCfg rudder{Axis::RZ, false, 0.05f, 1.2f, 1.0f, 1.0f};
};

struct FlightAxesOut {
    float pitch = 0.f, roll = 0.f, yaw = 0.f;
    bool havePitch = false, haveRoll = false, haveYaw = false;
    float pitchSrc = 0.f, stickXSrc = 0.f, twistSrc = 0.f, rockerSrc = 0.f;
    float clutchSrc = 0.f, gasSrc = 0.f, pedalSrc = 0.f;
};

inline void AddToTarget(FlightTarget t, float val, FlightAxesOut& out) {
    switch (t) {
        case FlightTarget::Pitch:
            out.pitch += val;
            out.havePitch = true;
            break;
        case FlightTarget::Roll:
            out.roll += val;
            out.haveRoll = true;
            break;
        case FlightTarget::Yaw:
            out.yaw += val;
            out.haveYaw = true;
            break;
        default:
            break;
    }
}

inline FlightAxesOut ComputeFlightAxes(const VehicleAxesCfg& vc, bool stickValid, const DIJOYSTATE2& stick,
                                       bool throttleValid, const DIJOYSTATE2& throttle,
                                       bool pedalsValid, const DIJOYSTATE2& pedals) {
    FlightAxesOut o;
    if (stickValid) {
        if (vc.pitchTarget != FlightTarget::None && vc.pitch.axis != Axis::None) {
            o.pitchSrc = ShapeBipolar(NormAxis(ReadAxisRaw(stick, vc.pitch.axis)), vc.pitch);
            AddToTarget(vc.pitchTarget, o.pitchSrc, o);
        }
        if (vc.stickXTarget != FlightTarget::None && vc.stickX.axis != Axis::None) {
            o.stickXSrc = ShapeBipolar(NormAxis(ReadAxisRaw(stick, vc.stickX.axis)), vc.stickX);
            AddToTarget(vc.stickXTarget, o.stickXSrc, o);
        }
        if (vc.twistTarget != FlightTarget::None && vc.twist.axis != Axis::None) {
            o.twistSrc = ShapeBipolar(NormAxis(ReadAxisRaw(stick, vc.twist.axis)), vc.twist);
            AddToTarget(vc.twistTarget, o.twistSrc, o);
        }
    }
    if ((throttleValid || stickValid) && vc.rockerTarget != FlightTarget::None && vc.rocker.axis != Axis::None) {
        const DIJOYSTATE2& rockDev = throttleValid ? throttle : stick;
        o.rockerSrc = ShapeBipolar(NormAxis(ReadAxisRaw(rockDev, vc.rocker.axis)), vc.rocker);
        AddToTarget(vc.rockerTarget, o.rockerSrc, o);
    }
    if (pedalsValid && vc.pedalsEnabled && vc.pedalsTarget != FlightTarget::None) {
        float cap = Clamp(vc.pedalsMaxOutput, 0.f, 1.f);
        if (vc.pedalsMode == PedalsMode::SingleAxis) {
            if (vc.rudder.axis != Axis::None) {
                float rud = ShapeBipolar(NormAxis(ReadAxisRaw(pedals, vc.rudder.axis)), vc.rudder);
                if (vc.pedalsSwap) rud = -rud;
                o.pedalSrc = Clamp(rud * vc.pedalsSensitivity, -cap, cap);
                AddToTarget(vc.pedalsTarget, o.pedalSrc, o);
            }
        } else {
            o.clutchSrc = vc.clutch.axis != Axis::None ? ShapeUnipolar(NormAxis(ReadAxisRaw(pedals, vc.clutch.axis)), vc.clutch) : 0.f;
            o.gasSrc = vc.gas.axis != Axis::None ? ShapeUnipolar(NormAxis(ReadAxisRaw(pedals, vc.gas.axis)), vc.gas) : 0.f;
            float diff = vc.pedalsSwap ? (o.clutchSrc - o.gasSrc) : (o.gasSrc - o.clutchSrc);
            o.pedalSrc = Clamp(diff * vc.pedalsSensitivity, -cap, cap);
            AddToTarget(vc.pedalsTarget, o.pedalSrc, o);
        }
    }
    o.pitch = Clamp(o.pitch, -1.f, 1.f);
    o.roll = Clamp(o.roll, -1.f, 1.f);
    o.yaw = Clamp(o.yaw, -1.f, 1.f);
    return o;
}

inline FlightAxesOut ComputeFlightAxes(const VehicleAxesCfg& vc, bool hotasValid, const DIJOYSTATE2& hotas,
                                       bool wheelValid, const DIJOYSTATE2& wheel) {
    return ComputeFlightAxes(vc, hotasValid, hotas, false, hotas, wheelValid, wheel);
}

// ----------------------------------------------------------------------------
// Actions / bindings / chords / pause menu
// ----------------------------------------------------------------------------
enum HatDir { H_Up = 0, H_UpRight, H_Right, H_DownRight, H_Down, H_DownLeft, H_Left, H_UpLeft, H_Count };

inline const char* HatKey(int d) {
    static const char* k[H_Count] = {"HatUp", "HatUpRight", "HatRight", "HatDownRight",
                                     "HatDown", "HatDownLeft", "HatLeft", "HatUpLeft"};
    return (d >= 0 && d < H_Count) ? k[d] : "HatCentered";
}

inline const char* HatDefault(int d) {
    static const char* k[H_Count] = {"Headlights", "-1", "BombBay", "-1",
                                     "GrapplingHook", "-1", "RadioNext", "-1"};
    return k[d];
}

// POV value (hundredths of degrees, 0 = up, clockwise; 0xFFFF/-1 = centred) -> HatDir or -1
inline int PovToDir(DWORD pov) {
    if (LOWORD(pov) == 0xFFFF) return -1;
    if (pov >= 36000) return -1;
    return static_cast<int>(((pov + 2250) / 4500) % 8);
}

// A ButtonChord holds 1 or more input codes that must all be held simultaneously:
//   1..128        = 1-indexed Primary Stick / Single-USB HOTAS button
//   1001..1008    = Primary Stick POV hat direction (kHatCodeBase + HatDir)
//   2001..2128    = Separate Throttle button (T:1..T:128)
//   3001..3008    = Separate Throttle POV hat direction (T:HatUp..T:HatUpLeft)
//   4001..4128    = Pedals / Wheel button (P:1..P:128)
constexpr int kHatCodeBase = 1001;
constexpr int kThrottleBtnBase = 2001;
constexpr int kThrottleHatBase = 3001;
constexpr int kPedalsBtnBase = 4001;

inline bool IsStickButtonCode(int code) { return code >= 1 && code <= 128; }
inline bool IsHatCode(int code) { return code >= kHatCodeBase && code < kHatCodeBase + H_Count; }
inline bool IsThrottleButtonCode(int code) { return code >= kThrottleBtnBase && code < kThrottleBtnBase + 128; }
inline bool IsThrottleHatCode(int code) { return code >= kThrottleHatBase && code < kThrottleHatBase + H_Count; }
inline bool IsPedalsButtonCode(int code) { return code >= kPedalsBtnBase && code < kPedalsBtnBase + 128; }
inline bool IsAnyHatCode(int code) { return IsHatCode(code) || IsThrottleHatCode(code); }
inline int HatCodeToDir(int code) {
    if (IsHatCode(code)) return code - kHatCodeBase;
    if (IsThrottleHatCode(code)) return code - kThrottleHatBase;
    return -1;
}
inline int DirToHatCode(int dir) { return (dir >= 0 && dir < H_Count) ? (kHatCodeBase + dir) : -1; }

inline int ParseHatToken(const std::string& raw) {
    std::string k;
    for (char ch : Lower(raw)) {
        if (ch != ' ' && ch != '\t' && ch != '_' && ch != '-') k.push_back(ch);
    }
    if (k == "hatup" || k == "povup" || k == "pov0up" || k == "hatn" || k == "up") return H_Up;
    if (k == "hatupright" || k == "povupright" || k == "pov0upright" || k == "hatne") return H_UpRight;
    if (k == "hatright" || k == "povright" || k == "pov0right" || k == "hate" || k == "right") return H_Right;
    if (k == "hatdownright" || k == "povdownright" || k == "pov0downright" || k == "hatse") return H_DownRight;
    if (k == "hatdown" || k == "povdown" || k == "pov0down" || k == "hats" || k == "down") return H_Down;
    if (k == "hatdownleft" || k == "povdownleft" || k == "pov0downleft" || k == "hatsw") return H_DownLeft;
    if (k == "hatleft" || k == "povleft" || k == "pov0left" || k == "hatw" || k == "left") return H_Left;
    if (k == "hatupleft" || k == "povupleft" || k == "pov0upleft" || k == "hatnw") return H_UpLeft;
    return -1;
}

inline bool ParseInputToken(const std::string& tok, int& outCode) {
    std::string t = Trim(tok);
    if (t.empty()) return false;
    enum class DevPrefix { Stick, Throttle, Pedals } dev = DevPrefix::Stick;
    size_t colon = t.find(':');
    if (colon != std::string::npos) {
        std::string pfx = Lower(Trim(t.substr(0, colon)));
        t = Trim(t.substr(colon + 1));
        if (pfx == "t" || pfx == "thr" || pfx == "throttle") dev = DevPrefix::Throttle;
        else if (pfx == "p" || pfx == "ped" || pfx == "pedal" || pfx == "pedals" || pfx == "w" || pfx == "wheel")
            dev = DevPrefix::Pedals;
    }

    int dir = ParseHatToken(t);
    if (dir >= 0) {
        outCode = (dev == DevPrefix::Throttle ? kThrottleHatBase : kHatCodeBase) + dir;
        return true;
    }
    int v = 0;
    if (ParseInt(t, v) && v >= 1 && v <= 128) {
        if (dev == DevPrefix::Throttle) outCode = kThrottleBtnBase - 1 + v;
        else if (dev == DevPrefix::Pedals) outCode = kPedalsBtnBase - 1 + v;
        else outCode = v;
        return true;
    }
    return false;
}

using ButtonChord = std::vector<int>;

inline bool IsRawButtonDown(const DIJOYSTATE2& js, int code, int hatIndex = 0, bool diagTriggersCardinals = true) {
    if (code >= 1 && code <= 128) return (js.rgbButtons[code - 1] & 0x80) != 0;
    if (IsAnyHatCode(code)) {
        int hi = (hatIndex >= 0 && hatIndex < 4) ? hatIndex : 0;
        int actualDir = PovToDir(js.rgdwPOV[hi]);
        if (actualDir < 0) return false;
        int targetDir = HatCodeToDir(code);
        if (actualDir == targetDir) return true;
        if (diagTriggersCardinals && (actualDir % 2 == 1) && (targetDir % 2 == 0)) {
            return targetDir == ((actualDir + 7) % 8) || targetDir == ((actualDir + 1) % 8);
        }
    }
    return false;
}

inline bool IsCodeDownMulti(const DIJOYSTATE2& stick, bool stickValid,
                            const DIJOYSTATE2& throttle, bool throttleValid,
                            const DIJOYSTATE2& pedals, bool pedalsValid,
                            int code, int stickHatIdx = 0, int throttleHatIdx = 0, bool diagTriggersCardinals = true) {
    if (IsStickButtonCode(code) || IsHatCode(code))
        return stickValid && IsRawButtonDown(stick, code, stickHatIdx, diagTriggersCardinals);
    if (IsThrottleButtonCode(code))
        return throttleValid && IsRawButtonDown(throttle, code - kThrottleBtnBase + 1, throttleHatIdx, diagTriggersCardinals);
    if (IsThrottleHatCode(code))
        return throttleValid && IsRawButtonDown(throttle, code, throttleHatIdx, diagTriggersCardinals);
    if (IsPedalsButtonCode(code))
        return pedalsValid && IsRawButtonDown(pedals, code - kPedalsBtnBase + 1, 0, diagTriggersCardinals);
    return false;
}

inline bool IsChordDown(const DIJOYSTATE2& js, const ButtonChord& chord,
                        int hatIndex = 0, bool diagTriggersCardinals = true) {
    if (chord.empty()) return false;
    for (int code : chord) {
        if (!IsRawButtonDown(js, code, hatIndex, diagTriggersCardinals)) return false;
    }
    return true;
}

inline bool IsChordDownMulti(const DIJOYSTATE2& stick, bool stickValid,
                             const DIJOYSTATE2& throttle, bool throttleValid,
                             const DIJOYSTATE2& pedals, bool pedalsValid,
                             const ButtonChord& chord, int stickHatIdx = 0, int throttleHatIdx = 0,
                             bool diagTriggersCardinals = true) {
    if (chord.empty()) return false;
    for (int code : chord) {
        if (!IsCodeDownMulti(stick, stickValid, throttle, throttleValid, pedals, pedalsValid,
                             code, stickHatIdx, throttleHatIdx, diagTriggersCardinals))
            return false;
    }
    return true;
}

inline bool AnyChordDown(const DIJOYSTATE2& js, const std::vector<ButtonChord>& chords,
                         int hatIndex = 0, bool diagTriggersCardinals = true) {
    for (const auto& ch : chords) {
        if (IsChordDown(js, ch, hatIndex, diagTriggersCardinals)) return true;
    }
    return false;
}

inline bool AnyChordDownMulti(const DIJOYSTATE2& stick, bool stickValid,
                              const DIJOYSTATE2& throttle, bool throttleValid,
                              const DIJOYSTATE2& pedals, bool pedalsValid,
                              const std::vector<ButtonChord>& chords,
                              int stickHatIdx = 0, int throttleHatIdx = 0, bool diagTriggersCardinals = true) {
    for (const auto& ch : chords) {
        if (IsChordDownMulti(stick, stickValid, throttle, throttleValid, pedals, pedalsValid,
                             ch, stickHatIdx, throttleHatIdx, diagTriggersCardinals))
            return true;
    }
    return false;
}

inline std::string FormatInputCode(int code) {
    if (IsHatCode(code)) return HatKey(HatCodeToDir(code));
    if (IsThrottleButtonCode(code)) return "T:" + std::to_string(code - kThrottleBtnBase + 1);
    if (IsThrottleHatCode(code)) return std::string("T:") + HatKey(HatCodeToDir(code));
    if (IsPedalsButtonCode(code)) return "P:" + std::to_string(code - kPedalsBtnBase + 1);
    return std::to_string(code);
}

inline std::string FormatChord(const ButtonChord& ch) {
    std::string s;
    for (size_t i = 0; i < ch.size(); ++i) {
        if (i > 0) s += "+";
        s += FormatInputCode(ch[i]);
    }
    return s;
}

inline std::string FormatChordList(const std::vector<ButtonChord>& chords) {
    if (chords.empty()) return "-1";
    std::string s;
    for (size_t i = 0; i < chords.size(); ++i) {
        if (i > 0) s += ", ";
        s += FormatChord(chords[i]);
    }
    return s;
}

enum Action {
    A_FireMountedWeapons = 0,
    A_CycleWeaponNext,
    A_CycleWeaponPrev,
    A_Countermeasures,
    A_BombBay,
    A_DropBomb,
    A_GrapplingHook,
    A_StealthMode,
    A_RocketBoost,
    A_Horn,
    A_Headlights,
    A_AircraftDuck,
    A_LookBehind,
    A_ExitAircraft,
    A_LandingGear,
    A_VtolToggle,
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
    A_PauseMenu,
    A_VRRecenter,
    A_LookLeft,
    A_LookRight,
    A_LookUp,
    A_LookDown,
    A_VehicleTransform,
    A_SubAscend,
    A_SubDescend,
    A_CustomAction1,
    A_CustomAction2,
    A_Count
};

struct ActionInfo {
    const char* key;
    const char* defButtons;   // 1-indexed DirectInput buttons on the HOTAS (supports chords like 3+4)
    const char* defControls;  // GTA V control IDs injected while active
};

inline const ActionInfo* Actions() {
    static const ActionInfo kActions[A_Count] = {
        {"FireMountedWeapons", "1", "114,331"},   // INPUT_VEH_FLY_ATTACK, INPUT_VEH_FLY_ATTACK2
        {"CycleWeaponNext", "3", "99"},           // INPUT_VEH_SELECT_NEXT_WEAPON
        {"CycleWeaponPrev", "-1", "100"},         // INPUT_VEH_SELECT_PREV_WEAPON
        {"Countermeasures", "4", "356,355,103"},  // FLY_COUNTER, FLY_BOMB_BAY, GRAPPLING_HOOK (Cargobob)
        {"BombBay", "-1", "355"},                 // Dedicated INPUT_VEH_FLY_BOMB_BAY
        {"DropBomb", "2", "105,114"},             // INPUT_VEH_DROP_PROJECTILE / Drop Bomb
        {"GrapplingHook", "-1", "103"},           // Dedicated INPUT_VEH_GRAPPLING_HOOK (Cargobob)
        {"StealthMode", "9", "101,51"},           // Akula / Raiju / Annihilator Stealth (VEH_ROOF / CONTEXT)
        {"RocketBoost", "9", "351,352"},          // INPUT_VEH_ROCKET_BOOST / INPUT_VEH_FLY_BOOST
        {"Horn", "-1", "86"},                     // INPUT_VEH_HORN
        {"Headlights", "-1", "74"},               // INPUT_VEH_HEADLIGHT
        {"AircraftDuck", "-1", "120,73"},         // INPUT_VEH_FLY_DUCK / INPUT_VEH_DUCK
        {"LookBehind", "-1", "79"},               // INPUT_VEH_LOOK_BEHIND
        {"ExitAircraft", "8", "75"},              // INPUT_VEH_EXIT (hold-safety protected)
        {"LandingGear", "6", "113"},              // INPUT_VEH_FLY_UNDERCARRIAGE
        {"VtolToggle", "7", "119"},               // INPUT_VEH_FLY_VERTICAL_FLIGHT_MODE
        {"RadioNext", "14", "81"},                // INPUT_VEH_NEXT_RADIO
        {"RadioPrev", "13", "82"},                // INPUT_VEH_PREV_RADIO
        {"RadioNextTrack", "-1", "83"},           // INPUT_VEH_NEXT_RADIO_TRACK
        {"RadioPrevTrack", "-1", "84"},           // INPUT_VEH_PREV_RADIO_TRACK
        {"RadioWheel", "-1", "85"},               // INPUT_VEH_RADIO_WHEEL
        {"TargetCamera", "5", "121"},             // INPUT_VEH_FLY_ATTACK_CAMERA
        {"CinematicCamera", "-1", "80"},          // INPUT_VEH_CIN_CAM
        {"CycleCamera", "10", "0"},               // INPUT_NEXT_CAMERA
        {"TargetLeft", "-1", "117"},              // INPUT_VEH_FLY_SELECT_TARGET_LEFT
        {"TargetRight", "-1", "118"},             // INPUT_VEH_FLY_SELECT_TARGET_RIGHT
        {"ContextAction", "-1", "51"},            // INPUT_CONTEXT (Hangar / Searchlight / Prompt)
        {"SpecialAbility", "-1", "28,29,171"},    // INPUT_SPECIAL_ABILITY (+ PC secondary)
        {"ExpandRadar", "-1", "20,48"},           // INPUT_MULTIPLAYER_INFO / INPUT_HUD_SPECIAL
        {"PauseMenu", "12", "199"},               // INPUT_FRONTEND_PAUSE
        {"VRRecenter", "11, 15", ""},             // Native R3+L3 recenter shortcut (or Hotkey fallback)
        {"LookLeft", "-1", "5"},                  // Flat-screen cockpit look left (ControlLookLeftOnly)
        {"LookRight", "-1", "6"},                 // Flat-screen cockpit look right (ControlLookRightOnly)
        {"LookUp", "-1", "3"},                    // Flat-screen cockpit look up (ControlLookUpOnly)
        {"LookDown", "-1", "4"},                  // Flat-screen cockpit look down (ControlLookDownOnly)
        {"VehicleTransform", "-1", "357,354"},    // Deluxo hover / Stromberg-Toreador sub / Oppressor wings
        {"SubAscend", "-1", "131"},               // INPUT_VEH_SUB_ASCEND
        {"SubDescend", "-1", "132"},              // INPUT_VEH_SUB_DESCEND
        {"CustomAction1", "-1", "-1"},            // User-assignable GTA V control ID slot 1
        {"CustomAction2", "-1", "-1"},            // User-assignable GTA V control ID slot 2
    };
    return kActions;
}

inline int FindAction(const std::string& name) {
    std::string n = Lower(Trim(name));
    for (int i = 0; i < A_Count; ++i)
        if (Lower(Actions()[i].key) == n) return i;
    return -1;
}

enum PauseAction {
    PA_Accept = 0,
    PA_Cancel,
    PA_X,
    PA_Y,
    PA_LB,
    PA_RB,
    PA_LT,
    PA_RT,
    PA_Up,
    PA_Down,
    PA_Left,
    PA_Right,
    PA_MapPOI,
    PA_Delete,
    PA_Count
};

struct PauseActionInfo {
    const char* key;
    const char* defButtons;
    int frontendControl;
    bool hold;
};

inline const PauseActionInfo* PauseActions() {
    static const PauseActionInfo kPause[PA_Count] = {
        {"PauseAccept", "6, 1", 201, false},  // INPUT_FRONTEND_ACCEPT
        {"PauseCancel", "7, 2", 202, false},  // INPUT_FRONTEND_CANCEL
        {"PauseX", "5", 203, false},          // INPUT_FRONTEND_X
        {"PauseY", "8", 204, false},          // INPUT_FRONTEND_Y
        {"PauseLB", "13", 205, false},        // INPUT_FRONTEND_LB
        {"PauseRB", "14", 206, false},        // INPUT_FRONTEND_RB
        {"PauseLT", "9", 207, true},          // INPUT_FRONTEND_LT (map zoom out)
        {"PauseRT", "10", 208, true},         // INPUT_FRONTEND_RT (map zoom in)
        {"PauseUp", "HatUp", 188, true},      // INPUT_FRONTEND_UP
        {"PauseDown", "HatDown", 187, true},  // INPUT_FRONTEND_DOWN
        {"PauseLeft", "HatLeft", 189, true},  // INPUT_FRONTEND_LEFT
        {"PauseRight", "HatRight", 190, true},// INPUT_FRONTEND_RIGHT
        {"PauseMapPOI", "-1", 337, false},    // INPUT_MAP_POINT_OF_INTEREST (Map Marker / POI)
        {"PauseDelete", "-1", 214, false},    // INPUT_FRONTEND_DELETE
    };
    return kPause;
}

enum class RecenterMethod {
    R3L3 = 0,    // GTAVXR native R3+L3 recenter shortcut (OpenXR stick_click L+R + PAD L3+R3)
    Hotkey = 1   // Legacy SendInput keyboard hotkey
};

// ----------------------------------------------------------------------------
// Full configuration
// ----------------------------------------------------------------------------
struct Config {
    // [General]
    bool enabled = true;
    bool debugLog = false;
    bool showReloadNotification = true;
    bool requirePilotSeat = true;
    bool alwaysInjectAxes = true;
    bool fireOnlyIfArmed = true;
    bool vrMode = true;
    bool vtolHoverUsesHeli = true;
    bool vtolHoverUsesHeliAxes = true;
    float vtolNozzleThreshold = 0.5f;
    int pollIntervalMs = 4;
    int rescanSeconds = 3;

    // [Devices]
    std::string hotasName = "T.Flight";
    std::string hotasGuid;
    std::string throttleName;
    std::string throttleGuid;
    int throttlePovIndex = 0;
    std::string wheelName = "G920";
    std::string pedalsGuid;
    int hatIndex = 0;

    // [Pitch] [Roll]
    AxisCfg pitch{Axis::Y, false, 0.05f, 1.5f, 1.0f};
    AxisCfg roll{Axis::X, false, 0.05f, 1.5f, 1.0f};

    // [Yaw] (base defaults; overridden per vehicle type in [Plane] and [Heli])
    bool enableTwist = true;
    bool enableRocker = true;
    bool enableG920 = true;
    bool g920PedalsToRoll = true;   // false = Yaw (rudder), true = Roll
    PedalsMode pedalsMode = PedalsMode::Differential;
    AxisCfg twist{Axis::RZ, false, 0.10f, 1.5f, 1.0f, 1.0f};
    AxisCfg rocker{Axis::Slider0, false, 0.10f, 1.2f, 1.0f, 1.0f};
    AxisCfg clutch{Axis::Slider0, true, 0.05f, 1.0f, 1.0f, 1.0f};  // G920 clutch = LEFT
    AxisCfg gas{Axis::Y, true, 0.05f, 1.0f, 1.0f, 1.0f};           // G920 gas    = RIGHT
    AxisCfg rudder{Axis::RZ, false, 0.05f, 1.2f, 1.0f, 1.0f};      // Single-axis rudder pedals

    // [Plane] / [Heli] per-vehicle-type axis routing and fine tuning
    VehicleAxesCfg plane;
    VehicleAxesCfg heli;
    bool anyG920Enabled = true;   // true if G920 pedals are enabled for plane OR heli

    // [Throttle]
    AxisCfg throttle{Axis::Z, true, 0.0f, 1.0f, 1.0f};
    float planeIdleThreshold = 0.50f;
    float planeIdleBand = 0.03f;
    float planeThrustCurve = 1.0f;
    bool planeBrakeEnabled = true;
    float planeBrakeCurve = 1.0f;
    float planeBrakeMax = 1.0f;
    float heliCenter = 0.50f;
    float heliCenterDeadzone = 0.06f;
    float heliCurve = 1.0f;

    // [Buttons] [Hat] [ActionControls] [PauseMenuButtons]
    std::vector<ButtonChord> buttons[A_Count];
    std::vector<int> controls[A_Count];
    std::vector<int> hat[H_Count];  // action indices
    bool hatDiagonalsTriggerCardinals = true;
    std::vector<ButtonChord> pauseButtons[PA_Count];
    bool pauseUseStickAndHat = true;

    // [Timing]
    float exitHoldSeconds = 0.60f;
    float exitPulseSeconds = 0.30f;
    bool showExitTimerHud = true;

    // [Hotkeys]
    RecenterMethod recenterMethod = RecenterMethod::R3L3;
    int recenterVk = 0x7A;
    int recenterModVk = -1;
    int recenterModVk2 = -1;
    bool recenterOutsideAircraft = false;

    // [NicheVehicles] per-category peripheral routing
    enum class NicheMode { AutoHandoff = 0, AlwaysHotas = 1, AlwaysWheel = 2, Hybrid = 3 };
    NicheMode flyingCarMode = NicheMode::AutoHandoff;       // Deluxo, etc.
    NicheMode flyingBikeMode = NicheMode::AutoHandoff;      // Oppressor Mk I & Mk II
    NicheMode submarineMode = NicheMode::AlwaysHotas;       // Kraken, Submersible, Avisa, Kosatka
    NicheMode submersibleCarMode = NicheMode::AutoHandoff;  // Stromberg, Toreador
    NicheMode boatMode = NicheMode::AlwaysWheel;            // Boats & Jet Skis
    bool enableBlimps = true;                               // Blimp, Blimp2, Blimp3

    // Full Hybrid HOTAS Assist while driving/riding on Wheel
    bool carHotasAirControl = true;     // Mid-air car pitch & roll on HOTAS stick
    bool carHotasAuxPitch = false;      // Ground utility pitch (forklift/bulldozer/tow/hydraulics)
    bool bikeHotasLean = true;          // Continuous analog lean/wheelie on motorcycles & quads
    bool bicycleHotasLean = true;       // Continuous analog lean/wheelie on bicycles
    bool boatHotasTrim = true;          // Continuous analog bow trim on boats/jet skis
    bool boatHotasThrottle = false;     // Optional HOTAS throttle lever as marine boat throttle

    static NicheMode ParseNicheMode(const std::string& raw, NicheMode def) {
        std::string s = Lower(Trim(raw));
        if (s == "autohandoff" || s == "auto" || s == "handoff" || s == "0") return NicheMode::AutoHandoff;
        if (s == "hotas" || s == "alwayshotas" || s == "1") return NicheMode::AlwaysHotas;
        if (s == "wheel" || s == "alwayswheel" || s == "2") return NicheMode::AlwaysWheel;
        if (s == "hybrid" || s == "simultaneous" || s == "both" || s == "3") return NicheMode::Hybrid;
        return def;
    }

    Config() {
        ApplyBindingDefaults();
        ApplyVehicleProfileDefaults();
    }

    bool HasThrottleButtonBindings() const {
        auto hasThr = [](const std::vector<ButtonChord>& v) {
            for (const auto& ch : v)
                for (int c : ch)
                    if (IsThrottleButtonCode(c) || IsThrottleHatCode(c)) return true;
            return false;
        };
        for (int a = 0; a < A_Count; ++a) if (hasThr(buttons[a])) return true;
        for (int p = 0; p < PA_Count; ++p) if (hasThr(pauseButtons[p])) return true;
        return false;
    }

    bool HasPedalsButtonBindings() const {
        auto hasPed = [](const std::vector<ButtonChord>& v) {
            for (const auto& ch : v)
                for (int c : ch)
                    if (IsPedalsButtonCode(c)) return true;
            return false;
        };
        for (int a = 0; a < A_Count; ++a) if (hasPed(buttons[a])) return true;
        for (int p = 0; p < PA_Count; ++p) if (hasPed(pauseButtons[p])) return true;
        return false;
    }

    void ApplyVehicleProfileDefaults() {
        VehicleAxesCfg base;
        base.pitch = pitch;
        base.pitchTarget = FlightTarget::Pitch;
        base.stickX = roll;
        base.twist = twist;
        base.rocker = rocker;
        base.rockerTarget = FlightTarget::Yaw;
        base.pedalsEnabled = enableG920;
        base.pedalsMode = pedalsMode;
        base.clutch = clutch;
        base.gas = gas;
        base.rudder = rudder;

        plane = base;
        plane.stickXTarget = FlightTarget::Yaw;
        plane.twistTarget = FlightTarget::Roll;
        plane.pedalsTarget = FlightTarget::Roll;

        heli = base;
        heli.stickXTarget = FlightTarget::Roll;
        heli.twistTarget = FlightTarget::Yaw;
        heli.pedalsTarget = FlightTarget::Yaw;
    }

    void ApplyBindingDefaults() {
        for (int a = 0; a < A_Count; ++a) {
            buttons[a] = ChordList(Actions()[a].defButtons);
            controls[a] = IntList(Actions()[a].defControls);
        }
        for (int d = 0; d < H_Count; ++d) hat[d] = ActionList(HatDefault(d));
        for (int p = 0; p < PA_Count; ++p) pauseButtons[p] = ChordList(PauseActions()[p].defButtons);
    }

    static std::vector<int> IntList(const std::string& s) {
        std::vector<int> out;
        for (auto& t : SplitList(s)) {
            int v;
            if (ParseInt(t, v) && v >= 0) out.push_back(v);
        }
        return out;
    }

    static std::vector<ButtonChord> ChordList(const std::string& s) {
        std::vector<ButtonChord> out;
        for (auto& alt : SplitAlternatives(s)) {
            ButtonChord chord;
            std::string cur;
            for (char ch : alt) {
                if (ch == '+' || ch == '&') {
                    int v = 0;
                    if (ParseInputToken(cur, v)) chord.push_back(v);
                    cur.clear();
                } else {
                    cur.push_back(ch);
                }
            }
            int v = 0;
            if (ParseInputToken(cur, v)) chord.push_back(v);
            if (!chord.empty()) out.push_back(std::move(chord));
        }
        return out;
    }

    static std::vector<int> ActionList(const std::string& s) {
        std::vector<int> out;
        for (auto& t : SplitList(s)) {
            int a = FindAction(t);
            if (a >= 0) out.push_back(a);
        }
        return out;
    }
};

inline void ReadAxis(const IniFile& ini, const char* sec, const char* prefix, AxisCfg& c) {
    std::string p(prefix);
    c.axis = ParseAxis(ini.Get(sec, (p + "Axis").c_str(), ""), c.axis);
    c.invert = ini.GetBool(sec, (p + "Invert").c_str(), c.invert);
    c.deadzone = ini.GetFloat(sec, (p + "Deadzone").c_str(), c.deadzone);
    c.curve = ini.GetFloat(sec, (p + "Curve").c_str(), c.curve);
    c.sensitivity = ini.GetFloat(sec, (p + "Sensitivity").c_str(), c.sensitivity);
    c.maxOutput = Clamp(ini.GetFloat(sec, (p + "MaxOutput").c_str(), c.maxOutput), 0.f, 1.f);
}

inline void ReadVehicleAxes(const IniFile& ini, const char* sec, VehicleAxesCfg& v) {
    v.pitchTarget = ParseTarget(ini.Get(sec, "PitchTarget", ""), v.pitchTarget);
    ReadAxis(ini, sec, "Pitch", v.pitch);

    v.stickXTarget = ParseTarget(ini.Get(sec, "StickXTarget", ""), v.stickXTarget);
    ReadAxis(ini, sec, "StickX", v.stickX);

    v.twistTarget = ParseTarget(ini.Get(sec, "TwistTarget", ""), v.twistTarget);
    if (ini.Has(sec, "EnableStickTwist") && !ini.GetBool(sec, "EnableStickTwist", true))
        v.twistTarget = FlightTarget::None;
    ReadAxis(ini, sec, "Twist", v.twist);

    v.rockerTarget = ParseTarget(ini.Get(sec, "RockerTarget", ""), v.rockerTarget);
    if (ini.Has(sec, "EnableThrottleRocker") && !ini.GetBool(sec, "EnableThrottleRocker", true))
        v.rockerTarget = FlightTarget::None;
    ReadAxis(ini, sec, "Rocker", v.rocker);

    v.pedalsEnabled = ini.GetBool(sec, "EnableG920Pedals", v.pedalsEnabled);
    v.pedalsTarget = ParseTarget(ini.Get(sec, "PedalsTarget", ""), v.pedalsTarget);
    v.pedalsTarget = ParseTarget(ini.Get(sec, "G920PedalsTarget", ""), v.pedalsTarget);
    if (v.pedalsTarget == FlightTarget::None) v.pedalsEnabled = false;
    v.pedalsMode = ParsePedalsMode(ini.Get(sec, "PedalsMode", ""), v.pedalsMode);
    v.pedalsSwap = ini.GetBool(sec, "PedalsSwapLeftRight", v.pedalsSwap);
    v.pedalsSensitivity = ini.GetFloat(sec, "PedalsSensitivity", v.pedalsSensitivity);
    v.pedalsMaxOutput = Clamp(ini.GetFloat(sec, "PedalsMaxOutput", v.pedalsMaxOutput), 0.f, 1.f);
    ReadAxis(ini, sec, "Clutch", v.clutch);
    ReadAxis(ini, sec, "Gas", v.gas);
    ReadAxis(ini, sec, "Rudder", v.rudder);
}

inline bool LoadConfig(const std::string& path, Config& cfg) {
    IniFile ini;
    if (!ini.Load(path)) return false;
    Config c;  // start from defaults

    c.enabled = ini.GetBool("General", "Enabled", c.enabled);
    c.debugLog = ini.GetBool("General", "DebugLogInputs", c.debugLog);
    c.showReloadNotification = ini.GetBool("General", "ShowReloadNotification", c.showReloadNotification);
    c.requirePilotSeat = ini.GetBool("General", "RequirePilotSeat", c.requirePilotSeat);
    c.alwaysInjectAxes = ini.GetBool("General", "AlwaysInjectAxes", c.alwaysInjectAxes);
    c.fireOnlyIfArmed = ini.GetBool("General", "FireOnlyIfVehicleArmed", c.fireOnlyIfArmed);
    c.vrMode = ini.GetBool("General", "VrMode", c.vrMode);
    c.vtolHoverUsesHeli = ini.GetBool("General", "VtolHoverUsesHeliCollective", c.vtolHoverUsesHeli);
    c.vtolHoverUsesHeliAxes = ini.GetBool("General", "VtolHoverUsesHeliAxes", c.vtolHoverUsesHeliAxes);
    c.vtolNozzleThreshold = ini.GetFloat("General", "VtolNozzleThreshold", c.vtolNozzleThreshold);
    c.pollIntervalMs = std::max(1, std::min(50, ini.GetInt("General", "DevicePollIntervalMs", c.pollIntervalMs)));
    c.rescanSeconds = std::max(1, std::min(60, ini.GetInt("General", "DeviceRescanSeconds", c.rescanSeconds)));

    c.hotasName = ini.Get("Devices", "HotasNameSubstring", c.hotasName);
    c.hotasGuid = Trim(ini.Get("Devices", "HotasGuid", ""));
    c.throttleName = Trim(ini.Get("Devices", "ThrottleNameSubstring", ""));
    c.throttleGuid = Trim(ini.Get("Devices", "ThrottleGuid", ""));
    c.throttlePovIndex = std::max(0, std::min(3, ini.GetInt("Devices", "ThrottlePovIndex", c.throttlePovIndex)));
    std::string pSub = ini.Get("Devices", "PedalsNameSubstring", "");
    if (!pSub.empty()) c.wheelName = pSub;
    else c.wheelName = ini.Get("Devices", "G920NameSubstring", c.wheelName);
    c.pedalsGuid = Trim(ini.Get("Devices", "PedalsGuid", ""));
    c.hatIndex = std::max(0, std::min(3, ini.GetInt("Devices", "HotasPovIndex", c.hatIndex)));

    ReadAxis(ini, "Pitch", "", c.pitch);
    ReadAxis(ini, "Roll", "", c.roll);

    c.enableTwist = ini.GetBool("Yaw", "EnableStickTwist", c.enableTwist);
    c.enableRocker = ini.GetBool("Yaw", "EnableThrottleRocker", c.enableRocker);
    c.enableG920 = ini.GetBool("Yaw", "EnableG920Pedals", c.enableG920);
    c.g920PedalsToRoll = Lower(Trim(ini.Get("Yaw", "G920PedalsTarget", "roll"))) == "roll";
    c.pedalsMode = ParsePedalsMode(ini.Get("Yaw", "PedalsMode", ""), c.pedalsMode);
    ReadAxis(ini, "Yaw", "Twist", c.twist);
    ReadAxis(ini, "Yaw", "Rocker", c.rocker);
    ReadAxis(ini, "Yaw", "Clutch", c.clutch);
    ReadAxis(ini, "Yaw", "Gas", c.gas);
    ReadAxis(ini, "Yaw", "Rudder", c.rudder);

    VehicleAxesCfg base;
    base.pitch = c.pitch;
    base.pitchTarget = FlightTarget::Pitch;
    base.stickX = c.roll;
    base.stickXTarget = FlightTarget::Roll;
    base.twist = c.twist;
    base.twistTarget = c.enableTwist ? FlightTarget::Yaw : FlightTarget::None;
    base.rocker = c.rocker;
    base.rockerTarget = c.enableRocker ? FlightTarget::Yaw : FlightTarget::None;
    base.pedalsEnabled = c.enableG920;
    base.pedalsTarget = c.g920PedalsToRoll ? FlightTarget::Roll : FlightTarget::Yaw;
    base.pedalsMode = c.pedalsMode;
    base.clutch = c.clutch;
    base.gas = c.gas;
    base.rudder = c.rudder;

    c.plane = base;
    c.heli = base;
    ReadVehicleAxes(ini, "Plane", c.plane);
    ReadVehicleAxes(ini, "Heli", c.heli);
    c.anyG920Enabled = (c.plane.pedalsEnabled && c.plane.pedalsTarget != FlightTarget::None) ||
                       (c.heli.pedalsEnabled && c.heli.pedalsTarget != FlightTarget::None);

    ReadAxis(ini, "Throttle", "Throttle", c.throttle);
    c.planeIdleThreshold = Clamp(ini.GetFloat("Throttle", "PlaneIdleThreshold", c.planeIdleThreshold), 0.f, 0.9f);
    c.planeIdleBand = Clamp(ini.GetFloat("Throttle", "PlaneIdleBand", c.planeIdleBand), 0.f, 0.3f);
    c.planeThrustCurve = ini.GetFloat("Throttle", "PlaneThrustCurve", c.planeThrustCurve);
    c.planeBrakeEnabled = ini.GetBool("Throttle", "PlaneAirbrakeEnabled", c.planeBrakeEnabled);
    c.planeBrakeCurve = ini.GetFloat("Throttle", "PlaneAirbrakeCurve", c.planeBrakeCurve);
    c.planeBrakeMax = Clamp(ini.GetFloat("Throttle", "PlaneAirbrakeMax", c.planeBrakeMax), 0.f, 1.f);
    c.heliCenter = Clamp(ini.GetFloat("Throttle", "HeliHoverCenter", c.heliCenter), 0.1f, 0.9f);
    c.heliCenterDeadzone = Clamp(ini.GetFloat("Throttle", "HeliHoverDeadzone", c.heliCenterDeadzone), 0.f, 0.3f);
    c.heliCurve = ini.GetFloat("Throttle", "HeliCollectiveCurve", c.heliCurve);

    for (int a = 0; a < A_Count; ++a) {
        const char* key = Actions()[a].key;
        if (ini.Has("Buttons", key)) c.buttons[a] = Config::ChordList(ini.Get("Buttons", key, ""));
        if (ini.Has("ActionControls", key)) c.controls[a] = Config::IntList(ini.Get("ActionControls", key, ""));
    }
    for (int d = 0; d < H_Count; ++d) {
        if (ini.Has("Hat", HatKey(d))) c.hat[d] = Config::ActionList(ini.Get("Hat", HatKey(d), ""));
    }
    c.hatDiagonalsTriggerCardinals = ini.GetBool("Hat", "HatDiagonalsTriggerCardinals", c.hatDiagonalsTriggerCardinals);

    for (int p = 0; p < PA_Count; ++p) {
        const char* key = PauseActions()[p].key;
        if (ini.Has("PauseMenuButtons", key))
            c.pauseButtons[p] = Config::ChordList(ini.Get("PauseMenuButtons", key, ""));
    }
    c.pauseUseStickAndHat = ini.GetBool("PauseMenuButtons", "PauseUseStickAndHat", c.pauseUseStickAndHat);

    c.exitHoldSeconds = Clamp(ini.GetFloat("Timing", "ExitHoldSeconds", c.exitHoldSeconds), 0.f, 10.f);
    c.exitPulseSeconds = Clamp(ini.GetFloat("Timing", "ExitPulseSeconds", c.exitPulseSeconds), 0.05f, 3.f);
    c.showExitTimerHud = ini.GetBool("Timing", "ShowExitTimerHud", c.showExitTimerHud);

    std::string rm = Lower(Trim(ini.Get("Hotkeys", "RecenterMethod", "r3l3")));
    c.recenterMethod = (rm == "hotkey" || rm == "keyboard" || rm == "vk") ? RecenterMethod::Hotkey : RecenterMethod::R3L3;
    c.recenterVk = ini.GetInt("Hotkeys", "RecenterVirtualKey", c.recenterVk);
    c.recenterModVk = ini.GetInt("Hotkeys", "RecenterModifierKey", c.recenterModVk);
    c.recenterModVk2 = ini.GetInt("Hotkeys", "RecenterModifierKey2", c.recenterModVk2);
    c.recenterOutsideAircraft = ini.GetBool("Hotkeys", "RecenterWorksOutsideAircraft", c.recenterOutsideAircraft);

    c.flyingCarMode = Config::ParseNicheMode(ini.Get("NicheVehicles", "FlyingCarMode", "AutoHandoff"), c.flyingCarMode);
    c.flyingBikeMode = Config::ParseNicheMode(ini.Get("NicheVehicles", "FlyingBikeMode", "AutoHandoff"), c.flyingBikeMode);
    c.submarineMode = Config::ParseNicheMode(ini.Get("NicheVehicles", "SubmarineMode", "HOTAS"), c.submarineMode);
    c.submersibleCarMode = Config::ParseNicheMode(ini.Get("NicheVehicles", "SubmersibleCarMode", "AutoHandoff"), c.submersibleCarMode);
    c.boatMode = Config::ParseNicheMode(ini.Get("NicheVehicles", "BoatMode", "Wheel"), c.boatMode);
    c.enableBlimps = ini.GetBool("NicheVehicles", "EnableBlimps", c.enableBlimps);
    c.carHotasAirControl = ini.GetBool("NicheVehicles", "CarHotasAirControl", c.carHotasAirControl);
    c.carHotasAuxPitch = ini.GetBool("NicheVehicles", "CarHotasAuxPitch", c.carHotasAuxPitch);
    c.bikeHotasLean = ini.GetBool("NicheVehicles", "BikeHotasLean", c.bikeHotasLean);
    c.bicycleHotasLean = ini.GetBool("NicheVehicles", "BicycleHotasLean", c.bicycleHotasLean);
    c.boatHotasTrim = ini.GetBool("NicheVehicles", "BoatHotasTrim", c.boatHotasTrim);
    c.boatHotasThrottle = ini.GetBool("NicheVehicles", "BoatHotasThrottle", c.boatHotasThrottle);

    cfg = c;
    return true;
}

// Shared Win32 memory layout published by Gears.asi for exact hover/submerged handoff
struct PeripheralsHandoffState {
    uint32_t magic;       // 0x47545048 ('GTPH')
    uint32_t version;     // 1
    uint64_t tickMs;      // GetTickCount64()
    int32_t vehHandle;    // current player Vehicle handle
    int32_t modelType;    // VehicleExtensions::GetModelType(veh)
    float hoverRatio;     // VehicleExtensions::GetHoverTransformRatio(veh)
    float submergeLevel;  // ENTITY::GET_ENTITY_SUBMERGED_LEVEL(veh)
};
constexpr uint32_t kHandoffMagic = 0x47545048u;
constexpr const char* kHandoffMapName = "Local\\GTAV_Peripherals_Handoff";

// Which actions reference a given 1-indexed button (for diagnostics)
inline std::string ActionsForButton(const Config& c, int button1) {
    std::string s;
    for (int a = 0; a < A_Count; ++a) {
        for (const auto& ch : c.buttons[a]) {
            if (std::find(ch.begin(), ch.end(), button1) != ch.end()) {
                if (!s.empty()) s += ",";
                s += Actions()[a].key;
                if (ch.size() > 1) s += "(" + FormatChord(ch) + ")";
                break;
            }
        }
    }
    return s;
}

inline std::string ActionsForHat(const Config& c, int dir) {
    std::string s;
    if (dir < 0) return s;
    for (int a : c.hat[dir]) {
        if (!s.empty()) s += ",";
        s += Actions()[a].key;
    }
    return s;
}

// ----------------------------------------------------------------------------
// Module directory helper
// ----------------------------------------------------------------------------
inline std::string ModuleDir(HMODULE mod) {
    char buf[MAX_PATH * 2] = {0};
    DWORD n = GetModuleFileNameA(mod, buf, static_cast<DWORD>(sizeof(buf)));
    std::string p(buf, n);
    size_t s = p.find_last_of("\\/");
    return s == std::string::npos ? std::string(".") : p.substr(0, s);
}

// ----------------------------------------------------------------------------
// Hidden top-level window used as the DirectInput cooperative-level owner
// ----------------------------------------------------------------------------
inline HWND CreateHiddenDIWindow(HINSTANCE inst, const char* className) {
    WNDCLASSEXA wc{};
    wc.cbSize = sizeof(wc);
    wc.lpfnWndProc = DefWindowProcA;
    wc.hInstance = inst;
    wc.lpszClassName = className;
    RegisterClassExA(&wc);
    return CreateWindowExA(WS_EX_TOOLWINDOW, className, "", WS_POPUP, 0, 0, 1, 1, nullptr, nullptr, inst, nullptr);
}

// ----------------------------------------------------------------------------
// DirectInput8 device wrapper with hot-plug / re-acquire handling
// ----------------------------------------------------------------------------
struct EnumResult {
    std::vector<DIDEVICEINSTANCEA> devices;
};

inline BOOL CALLBACK EnumDevicesCb(LPCDIDEVICEINSTANCEA inst, LPVOID ctx) {
    static_cast<EnumResult*>(ctx)->devices.push_back(*inst);
    return DIENUM_CONTINUE;
}

inline std::vector<DIDEVICEINSTANCEA> EnumGameControllers(IDirectInput8A* di) {
    EnumResult r;
    if (di) di->EnumDevices(DI8DEVCLASS_GAMECTRL, EnumDevicesCb, &r, DIEDFL_ATTACHEDONLY);
    return r.devices;
}

class DIDevice {
public:
    IDirectInputDevice8A* dev = nullptr;
    std::string name;
    std::string instanceName;
    GUID guid{};
    DIJOYSTATE2 state{};
    bool valid = false;
    bool hasAxis[static_cast<int>(Axis::Count)] = {};
    DWORD numButtons = 0;
    DWORD numPovs = 0;

    bool IsOpen() const { return dev != nullptr; }

    bool Open(IDirectInput8A* di, const DIDEVICEINSTANCEA& inst, HWND hwnd, std::string* err = nullptr,
              LONG axisMin = -kAxisRange, LONG axisMax = kAxisRange) {
        Release();
        HRESULT hr = di->CreateDevice(inst.guidInstance, &dev, nullptr);
        if (FAILED(hr) || !dev) {
            if (err) *err = Fmt("CreateDevice failed 0x%08lX", hr);
            dev = nullptr;
            return false;
        }
        name = inst.tszProductName;
        instanceName = inst.tszInstanceName;
        guid = inst.guidInstance;
        if (FAILED(hr = dev->SetDataFormat(&c_dfDIJoystick2))) {
            if (err) *err = Fmt("SetDataFormat failed 0x%08lX", hr);
            Release();
            return false;
        }
        hr = dev->SetCooperativeLevel(hwnd, DISCL_NONEXCLUSIVE | DISCL_BACKGROUND);
        if (FAILED(hr)) {
            if (err) *err = Fmt("SetCooperativeLevel failed 0x%08lX", hr);
            Release();
            return false;
        }
        DIPROPRANGE pr{};
        pr.diph.dwSize = sizeof(DIPROPRANGE);
        pr.diph.dwHeaderSize = sizeof(DIPROPHEADER);
        pr.diph.dwHow = DIPH_DEVICE;
        pr.diph.dwObj = 0;
        pr.lMin = axisMin;
        pr.lMax = axisMax;
        dev->SetProperty(DIPROP_RANGE, &pr.diph);

        DIPROPDWORD pd{};
        pd.diph.dwSize = sizeof(DIPROPDWORD);
        pd.diph.dwHeaderSize = sizeof(DIPROPHEADER);
        pd.diph.dwHow = DIPH_DEVICE;
        pd.dwData = 0;
        dev->SetProperty(DIPROP_DEADZONE, &pd.diph);

        for (int a = 0; a < static_cast<int>(Axis::Count); ++a) {
            DIDEVICEOBJECTINSTANCEA doi{};
            doi.dwSize = sizeof(doi);
            hasAxis[a] = SUCCEEDED(dev->GetObjectInfo(&doi, AxisOffset(static_cast<Axis>(a)), DIPH_BYOFFSET));
        }
        DIDEVCAPS caps{};
        caps.dwSize = sizeof(caps);
        if (SUCCEEDED(dev->GetCapabilities(&caps))) {
            numButtons = caps.dwButtons;
            numPovs = caps.dwPOVs;
        }
        dev->Acquire();
        failCount_ = 0;
        valid = false;
        return true;
    }

    bool Poll() {
        if (!dev) return false;
        HRESULT hr = dev->Poll();
        if (FAILED(hr)) {
            hr = dev->Acquire();
            if (FAILED(hr)) return Fail(hr);
            dev->Poll();
        }
        hr = dev->GetDeviceState(sizeof(DIJOYSTATE2), &state);
        if (hr == DIERR_INPUTLOST || hr == DIERR_NOTACQUIRED) {
            if (SUCCEEDED(dev->Acquire())) hr = dev->GetDeviceState(sizeof(DIJOYSTATE2), &state);
        }
        if (FAILED(hr)) return Fail(hr);
        failCount_ = 0;
        valid = true;
        return true;
    }

    void Release() {
        if (dev) {
            dev->Unacquire();
            dev->Release();
            dev = nullptr;
        }
        valid = false;
    }

    ~DIDevice() { Release(); }

    static std::string Fmt(const char* fmt, ...) {
        char b[256];
        va_list ap;
        va_start(ap, fmt);
        vsnprintf(b, sizeof(b), fmt, ap);
        va_end(ap);
        return b;
    }

private:
    int failCount_ = 0;
    bool Fail(HRESULT hr) {
        valid = false;
        if (hr == DIERR_UNPLUGGED || hr == DIERR_INVALIDPARAM || ++failCount_ > 60) return false;
        return true;
    }
};

}  // namespace hotas

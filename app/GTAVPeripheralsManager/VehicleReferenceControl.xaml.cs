using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GTAVPeripheralsManager.Models;

namespace GTAVPeripheralsManager;

public sealed class SpawnVehicleChip
{
    public string Name { get; }
    public string SpawnCode { get; }
    public string SpawnBadge => $"({SpawnCode})";

    public SpawnVehicleChip(string name, string spawnCode)
    {
        Name = name;
        SpawnCode = spawnCode;
    }
}

public sealed class SpecialFunctionRefItem : ObservableObject
{
    private static readonly Brush OkBg = new SolidColorBrush(Color.FromRgb(0x0B, 0x2D, 0x24));
    private static readonly Brush OkBd = new SolidColorBrush(Color.FromRgb(0x10, 0xB9, 0x81));
    private static readonly Brush OkFg = new SolidColorBrush(Color.FromRgb(0xA7, 0xF3, 0xD0));
    private static readonly Brush MissBg = new SolidColorBrush(Color.FromRgb(0x36, 0x22, 0x09));
    private static readonly Brush MissBd = new SolidColorBrush(Color.FromRgb(0xF5, 0x9E, 0x0B));
    private static readonly Brush MissFg = new SolidColorBrush(Color.FromRgb(0xFD, 0xE6, 0x8A));

    public string Title { get; init; } = "";
    public string Group { get; init; } = "";
    public VehicleKind TargetKind { get; init; }
    public string TabLabel { get; init; } = "";
    public string UsageNote { get; init; } = "";
    public Func<PeripheralsConfig, (bool Bound, string Summary)> BindingResolver { get; init; } = _ => (false, "Unbound");
    public IReadOnlyList<SpawnVehicleChip> Vehicles { get; init; } = Array.Empty<SpawnVehicleChip>();

    private bool _isBound;
    public bool IsBound
    {
        get => _isBound;
        private set
        {
            if (SetField(ref _isBound, value))
            {
                OnPropertyChanged(nameof(BindingBg));
                OnPropertyChanged(nameof(BindingBd));
                OnPropertyChanged(nameof(BindingFg));
            }
        }
    }

    private string _currentBindingText = "Unbound";
    public string CurrentBindingText
    {
        get => _currentBindingText;
        private set => SetField(ref _currentBindingText, value);
    }

    public Brush BindingBg => IsBound ? OkBg : MissBg;
    public Brush BindingBd => IsBound ? OkBd : MissBd;
    public Brush BindingFg => IsBound ? OkFg : MissFg;

    public void UpdateFromConfig(PeripheralsConfig cfg)
    {
        var (bound, summary) = BindingResolver(cfg);
        IsBound = bound;
        CurrentBindingText = string.IsNullOrWhiteSpace(summary) ? "Unbound" : summary;
    }

    public bool MatchesSearch(string query)
    {
        if (string.IsNullOrWhiteSpace(query)) return true;
        return Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               Group.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               TabLabel.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               UsageNote.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               CurrentBindingText.Contains(query, StringComparison.OrdinalIgnoreCase) ||
               Vehicles.Any(v => v.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                                 v.SpawnCode.Contains(query, StringComparison.OrdinalIgnoreCase));
    }
}

public partial class VehicleReferenceControl : UserControl
{
    private PeripheralsConfig? _cfg;
    private readonly List<SpecialFunctionRefItem> _allItems;

    public event Action<VehicleKind>? OpenVehicleTabRequested;
    public event Action<string>? StatusMessage;

    public VehicleReferenceControl()
    {
        InitializeComponent();
        _allItems = BuildCatalog();

        GroupFilterCombo.ItemsSource = new[]
        {
            "All Features",
            "Transformation & Flight",
            "Boosters, Jump & Hydraulics",
            "Utility, Roofs & Emergency",
            "Aircraft Systems & Stealth",
            "Weapons & Combat"
        };
        GroupFilterCombo.SelectedIndex = 0;

        VehicleFilterCombo.ItemsSource = new[]
        {
            "All Vehicle Tabs",
            "Car",
            "Motorcycle",
            "Bicycle",
            "Plane",
            "Helicopter",
            "FlyingHybrid",
            "Boat",
            "Submarine"
        };
        VehicleFilterCombo.SelectedIndex = 0;

        ApplyFilter();
    }

    public void BindConfig(PeripheralsConfig cfg)
    {
        _cfg = cfg;
        RefreshBindings();
    }

    public void RefreshBindings()
    {
        if (_cfg == null) return;
        foreach (var item in _allItems)
            item.UpdateFromConfig(_cfg);
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        if (CardsList == null) return;
        string q = (SearchBox.Text ?? "").Trim();
        string grp = GroupFilterCombo.SelectedItem as string ?? "All Features";
        string vkFilter = VehicleFilterCombo.SelectedItem as string ?? "All Vehicle Tabs";

        var filtered = _allItems.Where(item =>
        {
            if (grp != "All Features" && !string.Equals(item.Group, grp, StringComparison.OrdinalIgnoreCase))
                return false;
            if (vkFilter != "All Vehicle Tabs" && !string.Equals(item.TargetKind.ToString(), vkFilter, StringComparison.OrdinalIgnoreCase))
                return false;
            return item.MatchesSearch(q);
        }).ToList();

        CardsList.ItemsSource = filtered;
        MatchCountText.Text = $"Showing {filtered.Count} of {_allItems.Count} special functions";
    }

    private void FilterChanged(object sender, EventArgs e) => ApplyFilter();

    private void ClearFilters_Click(object sender, RoutedEventArgs e)
    {
        SearchBox.Text = "";
        GroupFilterCombo.SelectedIndex = 0;
        VehicleFilterCombo.SelectedIndex = 0;
        ApplyFilter();
    }

    private void OpenTab_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is VehicleKind vk)
            OpenVehicleTabRequested?.Invoke(vk);
    }

    private void CopySpawn_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button b && b.Tag is string spawn && !string.IsNullOrWhiteSpace(spawn))
        {
            try
            {
                Clipboard.SetText(spawn);
                StatusMessage?.Invoke($"Copied spawn code: {spawn}");
            }
            catch
            {
                StatusMessage?.Invoke($"Spawn code: {spawn}");
            }
        }
    }

    // ========================================================================
    // Human-Readable Live Binding Formatters (adapts dynamically to any edit!)
    // ========================================================================
    private static (bool, string) ResolveAction(PeripheralsConfig cfg, VehicleKind vk, string actionKey)
    {
        var ac = cfg.GetVehicle(vk).GetAction(actionKey);
        if (ac == null || string.IsNullOrWhiteSpace(ac.ChordText))
            return (false, $"Unbound on {vk}");
        return (true, FormatChordList(cfg, ac.ChordText));
    }

    private static (bool, string) ResolveMultiAction(PeripheralsConfig cfg, params (VehicleKind Kind, string Key, string Prefix)[] sources)
    {
        var parts = new List<string>();
        foreach (var (k, key, prefix) in sources)
        {
            var ac = cfg.GetVehicle(k).GetAction(key);
            if (ac != null && !string.IsNullOrWhiteSpace(ac.ChordText))
                parts.Add($"{prefix}: {FormatChordList(cfg, ac.ChordText)}");
        }
        return parts.Count > 0 ? (true, string.Join("  |  ", parts)) : (false, "Unbound");
    }

    private static (bool, string) ResolveAxis(PeripheralsConfig cfg, VehicleKind vk, string slotKey)
    {
        var ax = cfg.GetVehicle(vk).GetAxis(slotKey);
        if (ax == null || !ax.IsBound)
            return (false, $"Unbound on {vk}");
        return (true, FormatAxis(cfg, ax));
    }

    private static string FormatAxis(PeripheralsConfig cfg, AxisBindingRow ax)
    {
        string devName = cfg.Devices.ElementAtOrDefault(ax.DeviceSlot)?.Name ?? "";
        string devShort = devName.Contains("Flight", StringComparison.OrdinalIgnoreCase) ? "HOTAS"
            : (devName.Contains("G920", StringComparison.OrdinalIgnoreCase) ? "Wheel/Pedals" : ax.DeviceTag);

        string friendly = (devShort, ax.AxisName) switch
        {
            ("HOTAS", "Y") => "HOTAS Stick Fwd/Back",
            ("HOTAS", "X") => "HOTAS Stick L/R",
            ("HOTAS", "Z") => "HOTAS Throttle Lever",
            ("HOTAS", "RZ") => "HOTAS Stick Twist",
            ("HOTAS", "SLIDER0") => "HOTAS Throttle Back Rocker",
            ("Wheel/Pedals", "X") => "Steering Wheel",
            ("Wheel/Pedals", "Y") => "Gas Pedal",
            ("Wheel/Pedals", "RZ") => "Brake Pedal",
            ("Wheel/Pedals", "SLIDER0") => "Clutch Pedal",
            _ => $"{devShort} {ax.AxisName}"
        };
        return $"{friendly} ({ax.DeviceTag}:{ax.AxisName}, {ax.StateMode})";
    }

    private static string FormatChordList(PeripheralsConfig cfg, string raw)
    {
        var alts = raw.Split(new[] { ',', '|' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(", ", alts.Select(alt => FormatChord(cfg, alt)));
    }

    private static string FormatChord(PeripheralsConfig cfg, string chord)
    {
        var toks = chord.Split(new[] { '+', '&' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return string.Join(" + ", toks.Select(t => FormatToken(cfg, t)));
    }

    private static string FormatToken(PeripheralsConfig cfg, string tok)
    {
        int colon = tok.IndexOf(':');
        if (colon <= 0) return tok;
        if (!tok.StartsWith("D", StringComparison.OrdinalIgnoreCase) ||
            !int.TryParse(tok.AsSpan(1, colon - 1), out int slot))
            return tok;

        string part = tok[(colon + 1)..].Trim();
        string devName = cfg.Devices.ElementAtOrDefault(slot)?.Name ?? "";
        bool isHotas = devName.Contains("Flight", StringComparison.OrdinalIgnoreCase);
        bool isWheel = devName.Contains("G920", StringComparison.OrdinalIgnoreCase);

        if (part.StartsWith("POV", StringComparison.OrdinalIgnoreCase))
        {
            string dir = part.Length > 4 ? part[4..].TrimStart('_', '-') : part;
            if (isHotas) return $"HOTAS Stick Hat {dir} ({tok})";
            if (isWheel) return $"Wheel D-Pad {dir} ({tok})";
            return $"{tok}";
        }

        if (int.TryParse(part, out int b))
        {
            if (isHotas)
            {
                string label = b switch
                {
                    1 => "HOTAS Stick Trigger",
                    2 => "HOTAS Side Thumb (#2)",
                    3 => "HOTAS Top-Left Thumb (#3)",
                    4 => "HOTAS Top-Right Thumb (#4)",
                    5 => "HOTAS Throttle X",
                    6 => "HOTAS Throttle A",
                    7 => "HOTAS Throttle B",
                    8 => "HOTAS Throttle Y",
                    9 => "HOTAS Throttle LT",
                    10 => "HOTAS Throttle RT",
                    11 => "HOTAS Base View (#11)",
                    12 => "HOTAS Base Menu (#12)",
                    13 => "HOTAS Throttle LB",
                    14 => "HOTAS Throttle RB",
                    15 => "HOTAS Xbox (#15)",
                    _ => $"HOTAS #{b}"
                };
                return $"{label} ({tok})";
            }
            if (isWheel)
            {
                string label = b switch
                {
                    1 => "Wheel A",
                    2 => "Wheel B",
                    3 => "Wheel X",
                    4 => "Wheel Y",
                    5 => "Right Shift Paddle",
                    6 => "Left Shift Paddle",
                    7 => "Wheel Menu",
                    8 => "Wheel View",
                    9 => "Wheel RSB",
                    10 => "Wheel LSB",
                    11 => "Wheel Xbox",
                    _ => $"Wheel #{b}"
                };
                return $"{label} ({tok})";
            }
        }
        return tok;
    }

    // ========================================================================
    // Master Special Vehicle & Feature Reference Catalog
    // ========================================================================
    private static List<SpecialFunctionRefItem> BuildCatalog()
    {
        static SpawnVehicleChip V(string name, string spawn) => new(name, spawn);

        return new List<SpecialFunctionRefItem>
        {
            // ---- TRANSFORMATION & FLIGHT ----
            new()
            {
                Title = "VTOL Mode (Forward Jet <-> Hover)",
                Group = "Transformation & Flight",
                TargetKind = VehicleKind.Plane,
                TabLabel = "Plane Tab",
                UsageNote = "Toggles vertical nozzle angle. When VTOL Hover=Heli is enabled, hover uses helicopter collective response curves.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Plane, "VtolToggle"),
                Vehicles = new[] { V("Hydra", "hydra"), V("Avenger", "avenger"), V("Tula", "tula"), V("F-160 Raiju", "raiju") }
            },
            new()
            {
                Title = "Hover / Glide Wing Transform",
                Group = "Transformation & Flight",
                TargetKind = VehicleKind.FlyingHybrid,
                TabLabel = "FlyingHybrid Tab",
                UsageNote = "Switches Deluxo between Road Car and Hover Flight, or extends Oppressor Mk I wings. Lands automatically in Drive.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.FlyingHybrid, "VehicleTransform"),
                Vehicles = new[] { V("Deluxo", "deluxo"), V("Oppressor Mk I", "oppressor"), V("Oppressor Mk II", "oppressor2") }
            },
            new()
            {
                Title = "Hover Descend / Land Safely",
                Group = "Transformation & Flight",
                TargetKind = VehicleKind.FlyingHybrid,
                TabLabel = "FlyingHybrid Tab",
                UsageNote = "Hold while hovering in a Deluxo or Oppressor Mk II to descend smoothly straight down.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.FlyingHybrid, "Handbrake"),
                Vehicles = new[] { V("Deluxo", "deluxo"), V("Oppressor Mk II", "oppressor2") }
            },
            new()
            {
                Title = "Submarine Conversion (Road Car <-> Sub)",
                Group = "Transformation & Flight",
                TargetKind = VehicleKind.Submarine,
                TabLabel = "Submarine Tab",
                UsageNote = "Converts submersible cars between 720° road driving and underwater submarine controls.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Submarine, "VehicleTransform"),
                Vehicles = new[] { V("Stromberg", "stromberg"), V("Toreador", "toreador") }
            },
            new()
            {
                Title = "Submarine Vertical Buoyancy (Rise / Sink)",
                Group = "Transformation & Flight",
                TargetKind = VehicleKind.Submarine,
                TabLabel = "Submarine Tab",
                UsageNote = "Smooth analog vertical depth via Throttle Back Rocker, plus digital Hat/D-Pad Rise & Sink.",
                BindingResolver = cfg =>
                {
                    var (bAxis, sAxis) = ResolveAxis(cfg, VehicleKind.Submarine, "Yaw");
                    var (bBtn, sBtn) = ResolveMultiAction(cfg,
                        (VehicleKind.Submarine, "SubAscend", "Ascend"),
                        (VehicleKind.Submarine, "SubDescend", "Descend"));
                    var sb = new StringBuilder();
                    if (bAxis) sb.Append("Analog: ").Append(sAxis);
                    if (bBtn) sb.Append(sb.Length > 0 ? "  |  " : "").Append(sBtn);
                    return (bAxis || bBtn, sb.ToString());
                },
                Vehicles = new[] { V("Kraken", "submersible2"), V("Submersible", "submersible"), V("Avisa", "avisa"), V("Kosatka", "kosatka"), V("Stromberg", "stromberg"), V("Toreador", "toreador") }
            },
            new()
            {
                Title = "Marine Throttle Lever & Bow Wake Trim",
                Group = "Transformation & Flight",
                TargetKind = VehicleKind.Boat,
                TabLabel = "Boat Tab",
                UsageNote = "Push throttle forward for thrust, center notch for idle, pull back for reverse. Pull Flight Stick back to lift bow over wakes.",
                BindingResolver = cfg =>
                {
                    var (b1, s1) = ResolveAxis(cfg, VehicleKind.Boat, "FlightThrottle");
                    var (b2, s2) = ResolveAxis(cfg, VehicleKind.Boat, "BowTrim");
                    if (!b1 && !b2) return (false, "Unbound");
                    return (true, $"{(b1 ? "Throttle: " + s1 : "")}{(b1 && b2 ? "  |  " : "")}{(b2 ? "Bow: " + s2 : "")}");
                },
                Vehicles = new[] { V("Seashark", "seashark"), V("Dinghy", "dinghy"), V("Longfin", "longfin"), V("Kurtz 31", "patrolboat"), V("Toro", "toro"), V("Blazer Aqua", "blazer5") }
            },

            // ---- BOOSTERS, JUMP & HYDRAULICS ----
            new()
            {
                Title = "Rocket Boost / Nitro (Land, Hybrid & Sub)",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car / Hybrid / Sub",
                UsageNote = "Fires rear rocket thruster or Arena War nitrous boost.",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Car, "RocketBoost", "Car"),
                    (VehicleKind.FlyingHybrid, "RocketBoost", "Hybrid"),
                    (VehicleKind.Submarine, "RocketBoost", "Sub")),
                Vehicles = new[] { V("Rocket Voltic", "voltic2"), V("Vigilante", "vigilante"), V("Scramjet", "scramjet"), V("Toreador", "toreador"), V("Oppressor Mk I", "oppressor"), V("Oppressor Mk II", "oppressor2"), V("Arena ZR380", "zr380") }
            },
            new()
            {
                Title = "JATO Rocket-Assisted Takeoff (Planes)",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Plane,
                TabLabel = "Plane Tab",
                UsageNote = "Fires rocket thrusters on short runways or in mid-air.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Plane, "RocketBoost"),
                Vehicles = new[] { V("LF-22 Starling", "starling"), V("Tula", "tula"), V("Mogul", "mogul"), V("RM-10 Bombushka", "bombushka") }
            },
            new()
            {
                Title = "Vehicle Power Jump / Hop",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Launches vehicle upward from standstill or while moving. Follow with Parachute on Ruiner 2000!",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Car, "Jump"),
                Vehicles = new[] { V("Ruiner 2000", "ruiner2"), V("Scramjet", "scramjet"), V("Arena Imperator", "imperator"), V("Arena Dominator", "dominator4"), V("Arena Sasquatch", "monster3") }
            },
            new()
            {
                Title = "Vehicle Parachute",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Power Jump first (or drive off a cliff/ramp), then press while airborne to deploy/cut parachute.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Car, "Parachute"),
                Vehicles = new[] { V("Ruiner 2000", "ruiner2") }
            },
            new()
            {
                Title = "Lowrider Hydraulics",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Hold to bounce/raise air suspension; combine with steering/lean to tilt individual corners.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Car, "Hydraulics"),
                Vehicles = new[] { V("Voodoo Custom", "voodoo"), V("Buccaneer Custom", "buccaneer2"), V("Chino Custom", "chino2"), V("Faction Custom", "faction2"), V("Tornado Custom", "tornado5"), V("Slamvan Custom", "slamvan3") }
            },
            new()
            {
                Title = "BMX Bunny Hop",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Bicycle,
                TabLabel = "Bicycle Tab",
                UsageNote = "Hold briefly and release to bunny-hop onto rails, ledges, and stairs.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Bicycle, "Jump"),
                Vehicles = new[] { V("BMX", "bmx"), V("Scorcher", "scorcher"), V("Whippet Race Bike", "tribike") }
            },
            new()
            {
                Title = "2-Pedal Alternating Bicycle Pump",
                Group = "Boosters, Jump & Hydraulics",
                TargetKind = VehicleKind.Bicycle,
                TabLabel = "Bicycle Tab",
                UsageNote = "Alternate pumping Left & Right foot pedals rapidly to accelerate and trigger GTA V sprint bursts.",
                BindingResolver = cfg =>
                {
                    var vp = cfg.GetVehicle(VehicleKind.Bicycle);
                    var (bL, sL) = ResolveAxis(cfg, VehicleKind.Bicycle, "PedalLeft");
                    var (bR, sR) = ResolveAxis(cfg, VehicleKind.Bicycle, "PedalRight");
                    if (!vp.BicyclePumpMode) return (false, "Pump Mode OFF (enable in Bicycle tab)");
                    if (!bL && !bR) return (false, "Pump ON, pedals unbound");
                    return (true, $"ON — L: {sL}  |  R: {sR}");
                },
                Vehicles = new[] { V("BMX", "bmx"), V("Cruiser", "cruiser"), V("Scorcher", "scorcher"), V("Tri-Cycles", "tribike3") }
            },

            // ---- UTILITY, ROOFS & EMERGENCY ----
            new()
            {
                Title = "Crane / Forklift Mast / Bulldozer Blade Lift",
                Group = "Utility, Roofs & Emergency",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Safe utility-only axis: active ONLY when driving utility/construction models so parked throttle levers never interfere with normal cars.",
                BindingResolver = cfg => ResolveAxis(cfg, VehicleKind.Car, "UtilityPitch"),
                Vehicles = new[] { V("Forklift", "forklift"), V("Bulldozer", "bulldozer"), V("Tow Truck", "towtruck"), V("Large Tow Truck", "towtruck2"), V("Dock Handler", "handler"), V("Dump Truck", "dump"), V("Tractor", "tractor2") }
            },
            new()
            {
                Title = "Convertible Soft / Hard Top Roof",
                Group = "Utility, Roofs & Emergency",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Stop or drive slowly (< 15 mph) and tap/hold to raise or lower motorized convertible roofs.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Car, "Roof"),
                Vehicles = new[] { V("Carbonizzare", "carbonizzare"), V("9F Cabrio", "ninef2"), V("Sentinel XS/Conv", "sentinel"), V("Rapid GT Cabrio", "rapidgt2"), V("Cognoscenti Cabrio", "cogcabrio"), V("Tornado Conv", "tornado2"), V("Windsor Drop", "windsor2") }
            },
            new()
            {
                Title = "Emergency Sirens & Lightbars",
                Group = "Utility, Roofs & Emergency",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Toggles emergency lightbar and siren audio with HUD notification toast.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Car, "Siren"),
                Vehicles = new[] { V("Police Cruiser", "police"), V("Interceptor", "police3"), V("FIB Buffalo", "fbi"), V("Ambulance", "ambulance"), V("Fire Truck", "firetruk"), V("Park Ranger", "pranger") }
            },
            new()
            {
                Title = "Detach Semitrailer / MOC",
                Group = "Utility, Roofs & Emergency",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car Tab",
                UsageNote = "Releases hooked freight trailers, tanker trailers, or the Mobile Operations Center trailer.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Car, "TrailerDetach"),
                Vehicles = new[] { V("Phantom", "phantom"), V("Phantom Wedge", "phantom2"), V("MOC Phantom Custom", "phantom3"), V("Hauler", "hauler"), V("Packer", "packer") }
            },
            new()
            {
                Title = "Turn Signals & 4-Way Hazards",
                Group = "Utility, Roofs & Emergency",
                TargetKind = VehicleKind.Car,
                TabLabel = "Car / Moto Tabs",
                UsageNote = "Works on any street car, truck, or motorcycle with live HUD toast feedback.",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Car, "IndLeft", "Left"),
                    (VehicleKind.Car, "IndRight", "Right"),
                    (VehicleKind.Car, "IndHazard", "Hazard")),
                Vehicles = new[] { V("Any Street Car", "buffalo2"), V("Any Motorcycle", "bati") }
            },
            new()
            {
                Title = "Handlebar Front & Rear Paddle Brakes",
                Group = "Utility, Roofs & Emergency",
                TargetKind = VehicleKind.Motorcycle,
                TabLabel = "Moto / Bicycle Tabs",
                UsageNote = "Left Wheel Paddle squeezes Front Brake; Right Wheel Paddle squeezes Rear Brake/Skid (Foot Brake Pedal also works!).",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Motorcycle, "FrontBrake", "Front"),
                    (VehicleKind.Motorcycle, "RearBrake", "Rear")),
                Vehicles = new[] { V("Bati 801", "bati"), V("Hakuchou", "hakuchou"), V("Sanchez", "sanchez"), V("BMX", "bmx"), V("Scorcher", "scorcher") }
            },

            // ---- AIRCRAFT SYSTEMS & STEALTH ----
            new()
            {
                Title = "Landing Gear",
                Group = "Aircraft Systems & Stealth",
                TargetKind = VehicleKind.Plane,
                TabLabel = "Plane / Heli Tabs",
                UsageNote = "Raises or lowers retractable wheels and landing skids.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Plane, "LandingGear"),
                Vehicles = new[] { V("P-996 Lazer", "lazer"), V("Hydra", "hydra"), V("Luxor", "luxor"), V("Akula", "akula"), V("Hunter", "hunter"), V("Swift", "swift") }
            },
            new()
            {
                Title = "Stealth Mode (Hide Weapons & Blip)",
                Group = "Aircraft Systems & Stealth",
                TargetKind = VehicleKind.Helicopter,
                TabLabel = "Plane / Heli Tabs",
                UsageNote = "Folds weapons inside bay and hides radar blip on stealth aircraft.",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Helicopter, "StealthMode", "Heli"),
                    (VehicleKind.Plane, "StealthMode", "Plane")),
                Vehicles = new[] { V("Akula", "akula"), V("Annihilator Stealth", "annihilator2"), V("F-160 Raiju", "raiju") }
            },
            new()
            {
                Title = "Cargobob Grappling Hook / Magnet",
                Group = "Aircraft Systems & Stealth",
                TargetKind = VehicleKind.Helicopter,
                TabLabel = "Helicopter Tab",
                UsageNote = "Deploys or retracts the tow hook beneath heavy transport helicopters to lift cars & boats.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Helicopter, "GrapplingHook"),
                Vehicles = new[] { V("Cargobob", "cargobob"), V("Cargobob Jetsam", "cargobob2") }
            },
            new()
            {
                Title = "Bomb Bay Doors & Drop Bombs",
                Group = "Aircraft Systems & Stealth",
                TargetKind = VehicleKind.Plane,
                TabLabel = "Plane / Heli Tabs",
                UsageNote = "Open Bomb Bay Doors first, then press Drop Bomb (or hold Target Camera to aim downward).",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Plane, "BombBay", "Doors"),
                    (VehicleKind.Plane, "DropBomb", "Drop")),
                Vehicles = new[] { V("RM-10 Bombushka", "bombushka"), V("Volatol", "volatol"), V("B-11 Strikeforce", "strikeforce"), V("RO-86 Alkonost", "alkonost"), V("Tula", "tula"), V("Hunter", "hunter"), V("Akula", "akula") }
            },
            new()
            {
                Title = "Countermeasures (Flares / Chaff)",
                Group = "Aircraft Systems & Stealth",
                TargetKind = VehicleKind.Plane,
                TabLabel = "Plane / Heli / Hybrid",
                UsageNote = "Deploys missile-defeating flares or chaff when equipped at a Hangar/Terrorbyte.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Plane, "Countermeasures"),
                Vehicles = new[] { V("B-11 Strikeforce", "strikeforce"), V("P-45 Nokota", "nokota"), V("Pyro", "pyro"), V("Hunter", "hunter"), V("Sea Sparrow", "seasparrow"), V("Oppressor Mk II", "oppressor2") }
            },
            new()
            {
                Title = "Target / Bombing Camera",
                Group = "Aircraft Systems & Stealth",
                TargetKind = VehicleKind.Plane,
                TabLabel = "Plane / Heli / Hybrid",
                UsageNote = "Hold to look through downward bombing optics (with bay open) or chopper gunship camera.",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.Plane, "TargetCamera"),
                Vehicles = new[] { V("B-11 Strikeforce", "strikeforce"), V("Volatol", "volatol"), V("Hunter", "hunter"), V("Savage", "savage"), V("Valkyrie", "valkyrie") }
            },

            // ---- WEAPONS & COMBAT ----
            new()
            {
                Title = "Fire Mounted Vehicle Weapons",
                Group = "Weapons & Combat",
                TargetKind = VehicleKind.Car,
                TabLabel = "All Armed Tabs",
                UsageNote = "Fires machine guns, cannons, torpedoes, or homing missiles (safe on unarmed street cars when FireOnlyIfArmed is ON).",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Car, "Fire", "Car"),
                    (VehicleKind.Plane, "Fire", "Air"),
                    (VehicleKind.Submarine, "Fire", "Sub")),
                Vehicles = new[] { V("Vigilante", "vigilante"), V("Weaponized Tampa", "tampa3"), V("Ruiner 2000", "ruiner2"), V("Rhino Tank", "rhino"), V("Khanjali", "khanjali"), V("Kurtz 31 Boat", "patrolboat"), V("Toreador", "toreador"), V("Buzzard", "buzzard") }
            },
            new()
            {
                Title = "Cycle Mounted Weapon",
                Group = "Weapons & Combat",
                TargetKind = VehicleKind.FlyingHybrid,
                TabLabel = "Plane / Heli / Hybrid / Sub",
                UsageNote = "Switches between cannons, non-homing barrage, and homing missiles (also sends keyboard Tab fallback).",
                BindingResolver = cfg => ResolveAction(cfg, VehicleKind.FlyingHybrid, "WeaponNext"),
                Vehicles = new[] { V("P-996 Lazer", "lazer"), V("Buzzard", "buzzard"), V("Savage", "savage"), V("Deluxo", "deluxo"), V("Toreador", "toreador"), V("Weaponized Tampa", "tampa3") }
            },
            new()
            {
                Title = "Motorcycle Melee Strike (Left / Right)",
                Group = "Weapons & Combat",
                TargetKind = VehicleKind.Motorcycle,
                TabLabel = "Motorcycle Tab",
                UsageNote = "Kick or swing a melee weapon to the left or right while riding.",
                BindingResolver = cfg => ResolveMultiAction(cfg,
                    (VehicleKind.Motorcycle, "MeleeLeft", "Left"),
                    (VehicleKind.Motorcycle, "MeleeRight", "Right")),
                Vehicles = new[] { V("Bati 801", "bati"), V("Hakuchou", "hakuchou"), V("Sanchez", "sanchez"), V("Shotaro", "shotaro") }
            }
        };
    }
}

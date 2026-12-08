using System;
using System.Collections.Generic;
using System.Linq;

namespace GTAVPeripheralsManager.Models;

public sealed record XboxDefaultInfo(string XboxButton, string Notes);

/// <summary>
/// Maps every vehicle axis, button/POV function, and pause-menu binding to its standard
/// GTA V Xbox controller layout so Guided Setup shows users what each control replaces.
/// </summary>
public static class XboxControlCatalog
{
    public static XboxDefaultInfo GetAxisDefault(VehicleKind kind, string slotKey)
    {
        switch (slotKey)
        {
            case "Steer":
                return kind switch
                {
                    VehicleKind.Boat => new("Left Stick (Left / Right)", "Steers marine helm / rudder."),
                    VehicleKind.Submarine => new("Left Stick (Left / Right)", "Steers sub or surface car wheels."),
                    _ => new("Left Stick (Left / Right)", "Steers front wheels or handlebars.")
                };
            case "Throttle":
                return kind switch
                {
                    VehicleKind.Bicycle => new("Hold A (Tap rapidly A = Sprint)", "Pedals forward; optional 2-Pedal Pump simulates real strokes."),
                    _ => new("Right Trigger (RT)", "Analog gas / forward drive.")
                };
            case "Brake":
                return kind switch
                {
                    VehicleKind.Bicycle => new("Left Trigger (LT)", "Engages front & rear bicycle brakes."),
                    _ => new("Left Trigger (LT)", "Brakes while moving; reverses when stopped.")
                };
            case "Clutch":
                return new("Not on Xbox (Simulated Manual Trans)", "Analog clutch pedal for H-pattern / Sequential shifting.");
            case "Handbrake":
                return kind switch
                {
                    VehicleKind.Bicycle => new("RB (Bunny Hop)", "Locks rear / triggers bunny hop on BMX & bikes."),
                    _ => new("RB (Right Bumper)", "Handbrake / e-brake slide.")
                };
            case "Pitch":
                return kind switch
                {
                    VehicleKind.Car => new("Left Stick (Up / Down) in Mid-Air", "Controls mid-air jump pitch & flips."),
                    VehicleKind.Submarine => new("Left Stick (Up / Down)", "Dives nose down / pitches nose up underwater."),
                    _ => new("Left Stick (Up / Down)", "Aircraft elevator / cyclic pitch.")
                };
            case "Roll":
                return kind switch
                {
                    VehicleKind.Car => new("Left Stick (L / R) in Mid-Air", "Controls mid-air car roll."),
                    VehicleKind.Submarine => new("Left Stick (Left / Right)", "Steers / banks submarine."),
                    _ => new("Left Stick (Left / Right)", "Aileron roll / helicopter cyclic bank.")
                };
            case "Yaw":
                return new("LB / RB (Left / Right Bumpers)", "Aircraft rudder / tail rotor / sub yaw.");
            case "FlightThrottle":
                return kind switch
                {
                    VehicleKind.Plane => new("RT (Thrust) / LT (Airbrake & Reverse)", "Single-axis thruster split around center Idle detent."),
                    VehicleKind.Helicopter => new("RT (Ascend) / LT (Descend)", "Single-axis collective split around 50% Hover detent."),
                    VehicleKind.Submarine => new("RT (Forward) / LT (Reverse)", "Single-axis propeller/thruster split around center."),
                    _ => new("RT (Gas/Thrust) / LT (Brake/Reverse)", "Single-axis HOTAS thruster driving both forward & brake/reverse.")
                };
            case "PedalLeft":
                return kind == VehicleKind.Bicycle
                    ? new("2-Pedal Left Foot Stroke", "Alternates with Right Foot to pump bicycle forward.")
                    : new("LB (Left Rudder)", "Differential left yaw pedal (aircraft / sub).");
            case "PedalRight":
                return kind == VehicleKind.Bicycle
                    ? new("2-Pedal Right Foot Stroke", "Alternates with Left Foot to pump bicycle forward.")
                    : new("RB (Right Rudder)", "Differential right yaw pedal (aircraft / sub).");
            case "LeanPitch":
                return new("Left Stick (Up / Down)", "Lean forward to tuck & go faster, pull back for wheelies & flips.");
            case "BowTrim":
                return new("Left Stick (Up / Down)", "Raises bow over waves or trims nose down for speed.");
            case "SubAscend":
                return new("RB / X / Left Bumper (varies)", "Submarine vertical ballast surface / ascend.");
            case "SubDescend":
                return new("LB / A (varies)", "Submarine vertical ballast dive / descend.");
            case "UtilityPitch":
                return new("Left Stick (Up / Down)", "Raises/lowers forklift mast, bulldozer blade, or tow truck crane.");
            default:
                return new("Left / Right Analog Stick", "Analog axis control.");
        }
    }

    public static XboxDefaultInfo GetActionDefault(VehicleKind kind, string actionKey)
    {
        bool isAir = kind is VehicleKind.Plane or VehicleKind.Helicopter or VehicleKind.FlyingHybrid;
        return actionKey switch
        {
            "Fire" => isAir ? new("A or X (Weapon Fire)", "Fires mounted guns, rockets, or missiles.")
                            : new("LB (Left Bumper)", "Fires mounted vehicle weapons (Vigilante, Oppressor, Toreador)."),
            "Aim" => new("LB (Aim)", "Aim / drive-by target lock."),
            "WeaponNext" => new("X (Cycle Weapon Forward)", "Cycles mounted vehicle weapons."),
            "WeaponPrev" => new("Y/X Alt (Previous Weapon)", "Cycles mounted vehicle weapons backward."),
            "Countermeasures" => new("D-Pad Right (Hold/Tap)", "Deploys flares or chaff."),
            "BombBay" => new("D-Pad Right (Hold)", "Opens or closes aircraft bomb bay doors."),
            "DropBomb" => new("A / X (Bomb Release)", "Drops bomb when bay is open or drops proximity mine (RB/Right Stick click)."),
            "GrapplingHook" => new("D-Pad Right", "Toggles Cargobob tow magnet / grappling hook."),
            "StealthMode" => new("D-Pad Right", "Toggles Stealth Mode (Akula / Raiju / Annihilator Stealth)."),
            "RocketBoost" => new("L3 / A (Left Stick Click or A)", "Fires Rocket Boost / JATO (Rocket Voltic, Oppressor, Toreador, Tula)."),
            "Jump" => kind == VehicleKind.Bicycle ? new("RB (Hold & Release)", "BMX bunny hop.")
                                                 : new("L3 (Left Stick Click)", "Ruiner 2000 / Scramjet power hop."),
            "Parachute" => new("A / X", "Deploys Ruiner 2000 vehicle parachute."),
            "Hydraulics" => new("A (Hold + Left Stick)", "Activates Lowrider hydraulics bounce."),
            "VehicleTransform" => new("A / D-Pad Right (Hold)", "Transforms Deluxo hover, Oppressor wings, or Stromberg/Toreador sub mode."),
            "VtolToggle" => new("D-Pad Right", "Switches VTOL forward flight <-> hover (Hydra, Avenger, Tula, Raiju)."),
            "LandingGear" => new("L3 (Left Stick Click)", "Raises or lowers landing gear."),
            "Roof" => new("D-Pad Right (Hold)", "Raises or lowers convertible roof / canopy."),
            "Siren" => new("L3 (Tap)", "Toggles police / emergency sirens & lightbar."),
            "TrailerDetach" => new("D-Pad Right (Hold)", "Detaches semitrailer from cab."),
            "Horn" => new("L3 (Left Stick Click)", "Sounds horn or air horn."),
            "Headlights" => new("D-Pad Right (Tap)", "Cycles headlights: Off -> Low -> High."),
            "HighBeamFlash" => new("D-Pad Right Hold", "Flashes high beams while held."),
            "IndLeft" => new("MT Addon Only", "Toggles left turn signal blinker."),
            "IndRight" => new("MT Addon Only", "Toggles right turn signal blinker."),
            "IndHazard" => new("MT Addon Only", "Toggles 4-way hazard blinkers."),
            "Duck" => new("A (Tap/Hold)", "Ducks below dashboard / armored window."),
            "ShuffleSeat" => new("H / Context (varies)", "Moves between adjacent seats inside vehicle."),
            "Handbrake" => kind == VehicleKind.Bicycle ? new("RB (Bunny Hop)", "Rear lock / hop.") : new("RB (Handbrake)", "Locks rear wheels for handbrake turns."),
            "Engine" => new("Manual Trans Toggle", "Starts or stalls engine manually."),
            "ShiftUp" => new("Right Paddle / MT", "Manual Transmission upshift (or D/N/R in Automatic)."),
            "ShiftDown" => new("Left Paddle / MT", "Manual Transmission downshift (or D/N/R in Automatic)."),
            "FrontBrake" => new("Left Trigger (LT / Front Brake)", "Engages front handlebar brake lever."),
            "RearBrake" => new("Left Trigger / RB (Rear Brake)", "Engages rear brake (skid / rear slow on motorcycles & bicycles)."),
            "LookLeft" => new("Right Stick Left", "Glance left inside cab/cockpit."),
            "LookRight" => new("Right Stick Right", "Glance right inside cab/cockpit."),
            "LookUp" => new("Right Stick Up", "Glance up inside cab/cockpit."),
            "LookDown" => new("Right Stick Down", "Glance down inside cab/cockpit."),
            "LookBehind" => new("R3 (Right Stick Click)", "Look directly behind vehicle."),
            "ExitVehicle" => new("Y (Tap)", "Enters nearby vehicle; Hold stops accidental mid-flight/drive bailout."),
            "PitchUp" => new("Left Stick Down (Pull Back)", "Digital wheelie / pitch nose up."),
            "PitchDown" => new("Left Stick Up (Push Forward)", "Digital tuck / pitch nose down."),
            "SubAscend" => new("RB / Surface", "Ascends submarine toward surface."),
            "SubDescend" => new("LB / Dive", "Dives submarine deeper."),
            "MeleeLeft" => new("Hold A + LB (Bike Kick Left)", "Left-side motorcycle melee strike."),
            "MeleeRight" => new("Hold A + RB (Bike Kick Right)", "Right-side motorcycle melee strike."),
            "RadioNext" => new("D-Pad Left (Tap)", "Next radio station."),
            "RadioPrev" => new("D-Pad Left (Hold/Alt)", "Previous radio station."),
            "RadioNextTrack" => new("D-Pad Left / Menu", "Next Self Radio track."),
            "RadioPrevTrack" => new("D-Pad Left / Menu", "Previous Self Radio track."),
            "RadioWheel" => new("D-Pad Left (Hold)", "Opens radio station wheel."),
            "TargetCamera" => new("B (Hold)", "Bomb camera / missile lock camera view."),
            "CinematicCamera" => new("B (Tap)", "Switches cinematic camera."),
            "CycleCamera" => new("View / Select Button", "Cycles third-person / hood / first-person camera."),
            "TargetLeft" => new("D-Pad Left", "Selects previous homing missile target."),
            "TargetRight" => new("D-Pad Right", "Selects next homing missile target."),
            "ContextAction" => new("D-Pad Right", "Hangar door, refuel, or context interaction prompt."),
            "SpecialAbility" => new("L3 + R3", "Activates Franklin/Michael/Trevor special ability."),
            "ExpandRadar" => new("D-Pad Down (Tap)", "Expands radar minimap size."),
            "OpenPhone" => new("D-Pad Up", "Pulls up in-game smartphone."),
            "InteractionMenu" => new("View (Hold)", "Opens GTA Interaction Menu."),
            "CharWheel" => new("D-Pad Down (Hold)", "Opens character swap wheel."),
            "CycleAssists" => new("Manual Trans Assists", "Cycles ABS / ESC / TCS assist presets."),
            "ToggleABS" => new("Manual Trans ABS", "Toggles anti-lock braking."),
            "ToggleESC" => new("Manual Trans ESC", "Toggles stability control."),
            "ToggleTCS" => new("Manual Trans TCS", "Toggles traction control."),
            "PauseMenu" => new("Menu Button (Start)", "Opens or closes Pause Menu."),
            "VRRecenter" => new("L3 + R3 (GTAVXR)", "Recenters OpenXR VR headset view."),
            _ => new("Optional / Custom", "Assign any button, POV direction, or chord.")
        };
    }

    public static XboxDefaultInfo GetPauseDefault(string pauseKey) => pauseKey switch
    {
        "Accept" => new("A Button", "Selects / confirms menu option."),
        "Cancel" => new("B Button", "Goes back / closes submenu."),
        "X" => new("X Button", "Sets waypoint or secondary menu action."),
        "Y" => new("Y Button", "Tertiary menu action."),
        "LB" => new("LB (Left Bumper)", "Switches to previous top pause tab."),
        "RB" => new("RB (Right Bumper)", "Switches to next top pause tab."),
        "LT" => new("LT (Left Trigger)", "Zooms map out."),
        "RT" => new("RT (Right Trigger)", "Zooms map in."),
        "Up" => new("D-Pad Up / Left Stick Up", "Moves cursor up."),
        "Down" => new("D-Pad Down / Left Stick Down", "Moves cursor down."),
        "Left" => new("D-Pad Left / Left Stick Left", "Moves cursor left."),
        "Right" => new("D-Pad Right / Left Stick Right", "Moves cursor right."),
        "MapPOI" => new("Y Button (Map)", "Places custom Point of Interest on map."),
        "Delete" => new("X / Delete", "Removes waypoint / POI."),
        _ => new("Xbox Menu", "Pause menu control.")
    };

    public static string[] GetPrimaryAxes(VehicleKind kind) => kind switch
    {
        VehicleKind.Car => new[] { "Steer", "Throttle", "Brake", "Clutch", "FlightThrottle", "Handbrake", "Pitch", "Roll", "UtilityPitch" },
        VehicleKind.Motorcycle => new[] { "Steer", "Throttle", "Brake", "Clutch", "FlightThrottle", "LeanPitch", "Handbrake" },
        VehicleKind.Bicycle => new[] { "Steer", "PedalLeft", "PedalRight", "Throttle", "Brake", "FlightThrottle", "LeanPitch", "Handbrake" },
        VehicleKind.Plane => new[] { "Pitch", "Roll", "Yaw", "FlightThrottle", "PedalLeft", "PedalRight" },
        VehicleKind.Helicopter => new[] { "Pitch", "Roll", "Yaw", "FlightThrottle", "PedalLeft", "PedalRight" },
        VehicleKind.FlyingHybrid => new[] { "Steer", "Throttle", "Brake", "Pitch", "Roll", "Yaw", "FlightThrottle", "PedalLeft", "PedalRight" },
        VehicleKind.Boat => new[] { "Steer", "Throttle", "Brake", "FlightThrottle", "BowTrim" },
        VehicleKind.Submarine => new[] { "Steer", "Throttle", "Brake", "Pitch", "Roll", "Yaw", "FlightThrottle", "SubAscend", "SubDescend" },
        _ => new[] { "Steer", "Throttle", "Brake" }
    };

    public static string[] GetPrimaryActions(VehicleKind kind) => kind switch
    {
        VehicleKind.Car => new[] { "Horn", "Headlights", "Roof", "Siren", "IndLeft", "IndRight", "IndHazard", "Fire", "RocketBoost", "Jump", "Parachute", "Hydraulics", "ShiftUp", "ShiftDown", "Handbrake", "Engine", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.Motorcycle => new[] { "FrontBrake", "RearBrake", "Horn", "Headlights", "PitchUp", "PitchDown", "MeleeLeft", "MeleeRight", "Fire", "RocketBoost", "ShiftUp", "ShiftDown", "Handbrake", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.Bicycle => new[] { "FrontBrake", "RearBrake", "Jump", "Handbrake", "PitchUp", "PitchDown", "Headlights", "RadioNext", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.Plane => new[] { "Fire", "WeaponNext", "DropBomb", "Countermeasures", "BombBay", "LandingGear", "VtolToggle", "StealthMode", "RocketBoost", "Headlights", "TargetCamera", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.Helicopter => new[] { "Fire", "WeaponNext", "DropBomb", "Countermeasures", "GrapplingHook", "BombBay", "LandingGear", "StealthMode", "Headlights", "TargetCamera", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.FlyingHybrid => new[] { "VehicleTransform", "Fire", "WeaponNext", "Countermeasures", "RocketBoost", "Horn", "Headlights", "ShiftUp", "ShiftDown", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.Boat => new[] { "Horn", "Headlights", "Fire", "RadioNext", "ExitVehicle", "PauseMenu", "VRRecenter" },
        VehicleKind.Submarine => new[] { "VehicleTransform", "SubAscend", "SubDescend", "Fire", "WeaponNext", "RocketBoost", "Headlights", "ExitVehicle", "PauseMenu", "VRRecenter" },
        _ => new[] { "ExitVehicle", "PauseMenu", "VRRecenter" }
    };
}

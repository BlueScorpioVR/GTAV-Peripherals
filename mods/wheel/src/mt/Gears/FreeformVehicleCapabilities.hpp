// ============================================================================
// FreeformVehicleCapabilities.hpp
// ============================================================================
// Vehicle classification, state-mode detection, and per-model capability
// predicates for GTAV_Peripherals.
//
// Included internally by FreeformEngine.cpp inside its anonymous namespace.
//
// HOW TO ADD A NEW DLC VEHICLE:
//   - Special category (FlyingHybrid / Submarine / Blimp): add its spawn name
//     to DetectVehicleKind() and IsHoverFlightVehicle() / IsAmphibiousSubCar().
//   - Feature capability (VTOL, Stealth, Countermeasures, Rocket Boost, etc.):
//     append the vehicle's GTA V model spawn name to the corresponding kNames[]
//     array below. Model hashes are cached on first lookup for zero runtime
//     overhead.
// ============================================================================
#pragma once

// Matches a GTA V model hash against a static spawn-name list, caching hashes
// once per list so per-tick capability checks are pure integer comparisons.
template <size_t N>
bool ModelMatchesList(Hash model, const char* const (&names)[N], std::vector<Hash>& cache) {
    if (cache.empty()) {
        cache.reserve(N);
        for (const char* n : names) cache.push_back(MISC::GET_HASH_KEY(n));
    }
    for (Hash h : cache) {
        if (model == h) return true;
    }
    return false;
}

// Aircraft with vertical/horizontal VTOL flight nozzles (Hydra, Avenger, Tula, Raiju).
bool HasVtolCapability(Vehicle veh) {
    static const char* const kNames[] = { "hydra", "avenger", "avenger2", "tula", "raiju" };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Aircraft with retractable landing gear (excludes fixed-gear planes/skid helis/blimps).
bool HasRetractableGear(Vehicle veh) {
    Hash m = ENTITY::GET_ENTITY_MODEL(veh);
    if (!VEHICLE::IS_THIS_MODEL_A_PLANE(m) && !VEHICLE::IS_THIS_MODEL_A_HELI(m)) return false;
    static const char* const kFixedGear[] = {
        "duster", "mammatus", "stunt", "dodo", "microlight", "blimp", "blimp2", "blimp3",
        "buzzard", "buzzard2", "maverick", "polmav", "frogger", "frogger2",
        "supervolito", "supervolito2", "sparrow", "seasparrow", "seasparrow2", "seasparrow3",
        "havok", "conada", "conada2", "cargobob", "cargobob2", "cargobob3", "cargobob4", "skylift"
    };
    static std::vector<Hash> s_fixed;
    if (ModelMatchesList(m, kFixedGear, s_fixed)) return false;
    return true;
}

// Aircraft equipped with openable bomb bay doors.
bool HasBombBayCapability(Vehicle veh) {
    static const char* const kNames[] = {
        "cuban800", "rogue", "starling", "tula", "mogul", "seabreeze",
        "bombushka", "volatol", "strikeforce", "alkonost", "avenger", "avenger2",
        "hunter", "akula", "streamer216"
    };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Aircraft with radar stealth mode toggle (Akula, Stealth Annihilator, Raiju, Alkonost).
bool HasStealthCapability(Vehicle veh) {
    static const char* const kNames[] = { "akula", "annihilator2", "raiju", "alkonost" };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Heavy-lift helicopters with deployable grappling hook / magnet.
bool HasGrapplingHookCapability(Vehicle veh) {
    static const char* const kNames[] = { "cargobob", "cargobob2", "cargobob3", "cargobob4", "skylift" };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Vehicles supporting chaff/flare countermeasures.
bool HasCountermeasuresCapability(Vehicle veh) {
    static const char* const kNames[] = {
        "oppressor2", "rogue", "starling", "tula", "mogul", "seabreeze",
        "bombushka", "volatol", "strikeforce", "pyro", "molotok", "nokota",
        "howard", "alphaz1", "microlight", "hunter", "akula", "annihilator2",
        "avenger", "avenger2", "raiju", "alkonost", "conada2", "sparrow", "thruster"
    };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Bombers and weaponized ground vehicles capable of dropping bombs or proximity mines.
bool HasDropMineOrBombCapability(Vehicle veh) {
    if (HasBombBayCapability(veh)) return true;
    static const char* const kNames[] = {
        "dune3", "tampa3", "halftrack", "apc", "insurgent3", "technical3",
        "menacer", "jb7002", "speedo4", "mule4", "pounder2",
        "bruiser", "bruiser2", "bruiser3", "brutus", "brutus2", "brutus3",
        "cerberus", "cerberus2", "cerberus3", "deathbike", "deathbike2", "deathbike3",
        "dominator4", "dominator5", "dominator6", "impaler2", "impaler3", "impaler4",
        "imperator", "imperator2", "imperator3", "issi4", "issi5", "issi6",
        "monster3", "monster4", "monster5", "scarab", "scarab2", "scarab3",
        "slamvan4", "slamvan5", "slamvan6", "zr380", "zr3802", "zr3803",
        "rcbandito", "minitank", "champion", "deity", "buffalo4", "jubilee",
        "patriot3", "granger2", "greenwood", "omnisegt", "virtue", "stinger"
    };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Vehicles with built-in deployable vehicle parachute (Ruiner 2000).
bool HasParachuteCapability(Vehicle veh) {
    static const char* const kNames[] = { "ruiner2", "ruiner3" };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Vehicles with rocket boost / JATO / Arena shunt boost.
bool HasRocketBoostCapability(Vehicle veh) {
    static const char* const kNames[] = {
        "voltic2", "oppressor", "oppressor2", "vigilante", "scramjet", "toreador",
        "starling", "mogul", "tula", "bombushka", "thruster",
        "bruiser", "bruiser2", "bruiser3", "brutus", "brutus2", "brutus3",
        "cerberus", "cerberus2", "cerberus3", "deathbike", "deathbike2", "deathbike3",
        "dominator4", "dominator5", "dominator6", "impaler2", "impaler3", "impaler4",
        "imperator", "imperator2", "imperator3", "issi4", "issi5", "issi6",
        "monster3", "monster4", "monster5", "scarab", "scarab2", "scarab3",
        "slamvan4", "slamvan5", "slamvan6", "zr380", "zr3802", "zr3803"
    };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Benny's lowriders with controllable hydraulic suspension.
bool HasHydraulicsCapability(Vehicle veh) {
    static const char* const kNames[] = {
        "buccaneer2", "chino2", "faction2", "faction3", "minivan2", "moonbeam2",
        "primo2", "sabregt2", "slamvan3", "tornado5", "virgo2", "voodoo",
        "peyote3", "manana2", "eudora"
    };
    static std::vector<Hash> s_cache;
    return ModelMatchesList(ENTITY::GET_ENTITY_MODEL(veh), kNames, s_cache);
}

// Classifies any GTA V vehicle into one of the 8 GTAV_Peripherals categories.
gp::VehicleKind DetectVehicleKind(const gp::PeripheralsConfig& cfg, Ped ped, Vehicle veh) {
    Hash m = ENTITY::GET_ENTITY_MODEL(veh);
    static bool s_init = false;
    static Hash hDeluxo = 0, hOpp = 0, hOpp2 = 0, hStrom = 0, hTore = 0;
    static Hash hSub = 0, hSub2 = 0, hAvisa = 0, hKosatka = 0;
    static Hash hBlimp = 0, hBlimp2 = 0, hBlimp3 = 0;
    if (!s_init) {
        s_init = true;
        hDeluxo = MISC::GET_HASH_KEY("deluxo");
        hOpp = MISC::GET_HASH_KEY("oppressor");
        hOpp2 = MISC::GET_HASH_KEY("oppressor2");
        hStrom = MISC::GET_HASH_KEY("stromberg");
        hTore = MISC::GET_HASH_KEY("toreador");
        hSub = MISC::GET_HASH_KEY("submersible");
        hSub2 = MISC::GET_HASH_KEY("submersible2");
        hAvisa = MISC::GET_HASH_KEY("avisa");
        hKosatka = MISC::GET_HASH_KEY("kosatka");
        hBlimp = MISC::GET_HASH_KEY("blimp");
        hBlimp2 = MISC::GET_HASH_KEY("blimp2");
        hBlimp3 = MISC::GET_HASH_KEY("blimp3");
    }

    if (m == hDeluxo || m == hOpp || m == hOpp2) return gp::VehicleKind::FlyingHybrid;
    int mt = VExt::GetModelType(veh);
    if (PED::IS_PED_IN_ANY_SUB(ped) || m == hSub || m == hSub2 || m == hAvisa || m == hKosatka ||
        m == hStrom || m == hTore || mt == 5 || mt == 15) {
        return gp::VehicleKind::Submarine;
    }
    if (cfg.enableBlimps && (m == hBlimp || m == hBlimp2 || m == hBlimp3)) return gp::VehicleKind::Helicopter;
    if (PED::IS_PED_IN_ANY_HELI(ped)) return gp::VehicleKind::Helicopter;
    if (PED::IS_PED_IN_ANY_PLANE(ped)) return gp::VehicleKind::Plane;
    if (PED::IS_PED_IN_ANY_BOAT(ped) || VEHICLE::IS_THIS_MODEL_A_JETSKI(m)) return gp::VehicleKind::Boat;
    if (VEHICLE::IS_THIS_MODEL_A_BICYCLE(m)) return gp::VehicleKind::Bicycle;
    if (VEHICLE::IS_THIS_MODEL_A_BIKE(m) || VEHICLE::IS_THIS_MODEL_A_QUADBIKE(m)) return gp::VehicleKind::Motorcycle;
    return gp::VehicleKind::Car;
}

// Hover-flight hybrids (Deluxo, Oppressor Mk II) vs glider hybrids (Oppressor Mk I).
bool IsHoverFlightVehicle(Vehicle veh) {
    if (veh == 0 || !ENTITY::DOES_ENTITY_EXIST(veh)) return false;
    static bool s_init = false;
    static Hash hDeluxo = 0, hOpp2 = 0;
    if (!s_init) {
        s_init = true;
        hDeluxo = MISC::GET_HASH_KEY("deluxo");
        hOpp2 = MISC::GET_HASH_KEY("oppressor2");
    }
    Hash m = ENTITY::GET_ENTITY_MODEL(veh);
    return m == hDeluxo || m == hOpp2;
}

// Amphibious sub-cars that transform between road and submarine modes (Stromberg, Toreador).
bool IsAmphibiousSubCar(Vehicle veh) {
    if (veh == 0 || !ENTITY::DOES_ENTITY_EXIST(veh)) return false;
    static bool s_init = false;
    static Hash hStrom = 0, hTore = 0;
    if (!s_init) {
        s_init = true;
        hStrom = MISC::GET_HASH_KEY("stromberg");
        hTore = MISC::GET_HASH_KEY("toreador");
    }
    Hash m = ENTITY::GET_ENTITY_MODEL(veh);
    return m == hStrom || m == hTore;
}

// Direct 0..1 hydraulic arm positioning for utility vehicles (Forklift, Bulldozer, Tow Truck).
// Maps bipolar utilityPitch (-1..+1) onto full physical travel (0.0 = floor, 1.0 = max lift).
bool ApplyUtilityArmPosition(Vehicle veh, float utilityPitch) {
    if (veh == 0 || !ENTITY::DOES_ENTITY_EXIST(veh)) return false;
    static bool s_init = false;
    static Hash hForklift = 0, hBulldozer = 0, hTow1 = 0, hTow2 = 0;
    if (!s_init) {
        s_init = true;
        hForklift = MISC::GET_HASH_KEY("forklift");
        hBulldozer = MISC::GET_HASH_KEY("bulldozer");
        hTow1 = MISC::GET_HASH_KEY("towtruck");
        hTow2 = MISC::GET_HASH_KEY("towtruck2");
    }
    Hash m = ENTITY::GET_ENTITY_MODEL(veh);
    float pos01 = gp::Clamp((1.0f - utilityPitch) * 0.5f, 0.0f, 1.0f);
    if (pos01 < 0.03f) pos01 = 0.0f;
    else if (pos01 > 0.97f) pos01 = 1.0f;
    if (m == hForklift) {
        VEHICLE::SET_FORKLIFT_FORK_HEIGHT(veh, pos01);
        return true;
    }
    if (m == hBulldozer) {
        VEHICLE::SET_VEHICLE_BULLDOZER_ARM_POSITION(veh, pos01, TRUE);
        return true;
    }
    if (m == hTow1 || m == hTow2) {
        VEHICLE::SET_VEHICLE_TOW_TRUCK_ARM_POSITION(veh, pos01);
        return true;
    }
    return false;
}

// Determines the active axis state mode (Ground / Air / Underwater) for multi-mode vehicles.
gp::AxisStateMode DetectStateMode(gp::VehicleKind kind, Vehicle veh) {
    if (kind == gp::VehicleKind::Plane || kind == gp::VehicleKind::Helicopter) return gp::AxisStateMode::Air;
    if (kind == gp::VehicleKind::Submarine) {
        int mt = VExt::GetModelType(veh);
        if (VEHICLE::IS_VEHICLE_IN_SUBMARINE_MODE(veh) != FALSE || mt == 15 ||
            ENTITY::GET_ENTITY_SUBMERGED_LEVEL(veh) >= 0.25f) {
            return gp::AxisStateMode::Underwater;
        }
        return gp::AxisStateMode::Ground;
    }
    if (kind == gp::VehicleKind::FlyingHybrid) {
        float hover = VExt::GetHoverTransformRatio(veh);
        bool air = hover >= 0.45f || ENTITY::IS_ENTITY_IN_AIR(veh) != FALSE ||
                   (!VEHICLE::IS_VEHICLE_ON_ALL_WHEELS(veh) && ENTITY::GET_ENTITY_HEIGHT_ABOVE_GROUND(veh) > 0.55f);
        return air ? gp::AxisStateMode::Air : gp::AxisStateMode::Ground;
    }
    if (kind == gp::VehicleKind::Car && ENTITY::IS_ENTITY_IN_AIR(veh) != FALSE) {
        return gp::AxisStateMode::Air;
    }
    return gp::AxisStateMode::Ground;
}

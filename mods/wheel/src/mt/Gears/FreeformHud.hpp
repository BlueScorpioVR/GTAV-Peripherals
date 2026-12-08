// ============================================================================
// FreeformHud.hpp
// ============================================================================
// Dual-backend Center-Vision HUD & Feature Notification publisher for
// GTAV_Peripherals:
//
//   1. VR Backend (OpenXR): writes SharedHudIpc (`Local\GTAV_Peripherals_Hud`)
//      which is composited as a head-locked quad in `gtavxr_wheel_recenter.dll`
//      inside `xrEndFrame` (completely unaffected by GTA V's VR camera).
//   2. VR Native Fallback: routes Hold-to-Exit progress to GTA V Subtitles and
//      feature toasts to THEFEED notifications (which GTAVXR renders on its
//      in-VR UI panels).
//   3. Flat-Screen Backend: renders a radio-station-style Scaleform
//      `MIDSIZED_MESSAGE` banner plus a smooth ScriptGFX exit progress bar.
//
// Included internally by FreeformEngine.cpp inside its anonymous namespace.
// ============================================================================
#pragma once

// Maps a 24-bit RGB accent color to the closest GTA V inline HUD color tag.
const char* AccentToGtaColorTag(uint32_t accentRgb) {
    uint8_t r = static_cast<uint8_t>((accentRgb >> 16) & 0xFF);
    uint8_t g = static_cast<uint8_t>((accentRgb >> 8) & 0xFF);
    uint8_t b = static_cast<uint8_t>(accentRgb & 0xFF);
    if (r >= 200 && g < 100 && b < 100) return "~r~";
    if (g >= 170 && r < 140) return "~g~";
    if (r >= 200 && g >= 140 && b < 100) return "~y~";
    if (r >= 150 && b >= 180) return "~p~";
    return "~b~";
}

// Loads (on first call) and displays a condensed MIDSIZED_MESSAGE Scaleform shard.
bool PushScaleformBanner(const char* title, const char* subtitle, uint32_t accentRgb) {
    if (g_hudScaleform == 0) {
        g_hudScaleform = GRAPHICS::REQUEST_SCALEFORM_MOVIE("MIDSIZED_MESSAGE");
    }
    if (g_hudScaleform == 0 || !GRAPHICS::HAS_SCALEFORM_MOVIE_LOADED(g_hudScaleform)) {
        return false;
    }
    std::string bigText = std::string(AccentToGtaColorTag(accentRgb)) + (title ? title : "");
    GRAPHICS::BEGIN_SCALEFORM_MOVIE_METHOD(g_hudScaleform, "SHOW_SHARD_MIDSIZED_MESSAGE");
    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING(bigText.c_str());
    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_TEXTURE_NAME_STRING(subtitle ? subtitle : "");
    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT(2);     // HUD_COLOUR_BLACK
    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL(FALSE); // useDarkerShard
    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_BOOL(TRUE);  // useCondensedShard (radio-banner style)
    GRAPHICS::END_SCALEFORM_MOVIE_METHOD();
    return true;
}

// Draws the flat-screen Hold-to-Exit progress bar directly beneath the Scaleform shard.
void DrawExitProgressBar(float prog, uint8_t exitState) {
    GRAPHICS::SET_SCRIPT_GFX_DRAW_ORDER(4);
    const float x = 0.50f;
    const float barY = 0.34f;
    const float barW = 0.18f;
    const float barH = 0.008f;
    GRAPHICS::DRAW_RECT({x, barY}, barW, barH, 30, 41, 59, 220, 0);
    float p = gp::Clamp(prog, 0.0f, 1.0f);
    if (exitState == 3) p = 1.0f;
    else if (exitState == 2) p = 0.14f;
    float fillW = barW * p;
    if (fillW > 0.001f) {
        int fr = (exitState == 3) ? 16 : 245;
        int fg = (exitState == 3) ? 185 : static_cast<int>(158.f * (1.f - p * 0.65f));
        int fb = (exitState == 3) ? 129 : 30;
        GRAPHICS::DRAW_RECT({x - barW * 0.5f + fillW * 0.5f, barY}, fillW, barH, fr, fg, fb, 255, 0);
    }
}

// Posts a crisp single-slot THEFEED notification (replaces previous toast to avoid spam).
void PostNativeFeedToast(const char* title, const char* value, uint32_t accentRgb) {
    if (g_lastFeedNotifId != 0) {
        HUD::THEFEED_REMOVE_ITEM(g_lastFeedNotifId);
        g_lastFeedNotifId = 0;
    }
    std::string msg = std::string(AccentToGtaColorTag(accentRgb)) + (title ? title : "") + "~w~\n" + (value ? value : "");
    HUD::BEGIN_TEXT_COMMAND_THEFEED_POST("STRING");
    HUD::ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME(msg.c_str());
    g_lastFeedNotifId = HUD::END_TEXT_COMMAND_THEFEED_POST_TICKER_FORCED(FALSE, FALSE);
}

// Publishes current HUD & Exit-Timer state to OpenXR shared memory and renders
// the active native/Scaleform HUD backend for this frame.
void PublishAndRenderHud(const gp::PeripheralsConfig& cfg, ULONGLONG now,
                         bool exitVisible, uint8_t exitState, float exitProg,
                         const char* exitTitle, const char* exitSub) {
    bool toastVis = cfg.showFeatureNotifications && (now < g_toastUntilMs);
    bool exitVis = cfg.showExitTimerHud && exitVisible && (cfg.exitHoldSeconds > 0.01f);

    EnsureHudIpcOpen();
    if (g_hudView) {
        bool changed = (g_hudView->exitVisible != (exitVis ? 1 : 0)) ||
                       (g_hudView->exitState != exitState) ||
                       (g_hudView->toastVisible != (toastVis ? 1 : 0)) ||
                       (std::fabs(g_hudView->exitProgress - exitProg) > 0.015f) ||
                       (std::strcmp(g_hudView->exitTitle, exitTitle ? exitTitle : "") != 0) ||
                       (std::strcmp(g_hudView->toastValue, g_toastValue) != 0) ||
                       (std::strcmp(g_hudView->toastTitle, g_toastTitle) != 0);

        g_hudView->magic = gp::kHudMagic;
        g_hudView->version = 1;
        g_hudView->tickMs = now;
        g_hudView->exitVisible = exitVis ? 1 : 0;
        g_hudView->exitState = exitState;
        g_hudView->toastVisible = toastVis ? 1 : 0;
        g_hudView->vrOverlayEnabled = (cfg.vrMode && cfg.useOpenXrVrOverlay) ? 1 : 0;
        g_hudView->exitProgress = exitProg;
        g_hudView->exitHoldSec = cfg.exitHoldSeconds;
        g_hudView->hudVerticalPos = cfg.hudVerticalPos;
        g_hudView->hudScale = cfg.hudScale;
        g_hudView->toastAccentRgb = g_toastAccent;
        CopyCstr(g_hudView->exitTitle, sizeof(g_hudView->exitTitle), exitTitle);
        CopyCstr(g_hudView->exitSub, sizeof(g_hudView->exitSub), exitSub);
        CopyCstr(g_hudView->toastTitle, sizeof(g_hudView->toastTitle), g_toastTitle);
        CopyCstr(g_hudView->toastValue, sizeof(g_hudView->toastValue), g_toastValue);
        if (changed) g_hudView->seq = ++g_hudSeq;
    }

    // Route HUD into GTAVXR's native VR panels (Subtitles + THEFEED) when VR / fallback is active
    if (cfg.vrMode || cfg.useNativeSubtitleFallback) {
        if (exitVis) {
            std::string exitPrint;
            int dur = 500;
            if (exitState == 1) {
                int pct = static_cast<int>(gp::Clamp(exitProg, 0.f, 1.f) * 100.f);
                int bucket = (pct / 10) * 10;
                int filled = (std::max)(0, (std::min)(10, pct / 10));
                char bar[16] = {};
                for (int i = 0; i < 10; ++i) bar[i] = (i < filled) ? '#' : '.';
                char buf[96] = {};
                std::snprintf(buf, sizeof(buf), "~y~HOLD TO EXIT~w~ [%s] %d%%", bar, bucket);
                exitPrint = buf;
                dur = 500;
            } else if (exitState == 2) {
                exitPrint = "~o~HOLD TO EXIT~w~: Keep holding to exit vehicle";
                dur = 1500;
            } else {
                exitPrint = "~g~EXITING VEHICLE...~w~";
                dur = 1200;
            }
            if (exitPrint != g_lastExitPrintStr || (exitState == 1 && (now - g_lastExitPrintMs >= 250ULL))) {
                UI::ShowSubtitle(exitPrint, dur);
                g_lastExitPrintStr = std::move(exitPrint);
                g_lastExitPrintMs = now;
            }
            g_exitPrintActive = true;
        } else if (g_exitPrintActive) {
            g_exitPrintActive = false;
            g_lastExitPrintStr.clear();
            if (!toastVis) HUD::CLEAR_PRINTS();
        }
    }

    // Native GTA V Scaleform MIDSIZED_MESSAGE banner for flat-screen play
    if (!cfg.vrMode) {
        char exitSubBucket[64] = {};
        const char* wantTitle = nullptr;
        const char* wantSub = nullptr;
        uint32_t wantAccent = 0x38BDF8u;
        bool wantBanner = false;

        if (exitVis) {
            wantBanner = true;
            wantTitle = (exitTitle && exitTitle[0]) ? exitTitle : "EXIT VEHICLE";
            if (exitState == 1) {
                int pct = static_cast<int>(gp::Clamp(exitProg, 0.f, 1.f) * 100.f);
                int bucket = (pct / 20) * 20;
                std::snprintf(exitSubBucket, sizeof(exitSubBucket), bucket > 0 ? "%d%% — KEEP HOLDING..." : "KEEP HOLDING...", bucket);
                wantSub = exitSubBucket;
            } else {
                wantSub = exitSub ? exitSub : "";
            }
            wantAccent = (exitState == 3) ? 0x10B981u : 0xF59E0Bu;
        } else if (toastVis) {
            wantBanner = true;
            wantTitle = g_toastTitle;
            wantSub = g_toastValue;
            wantAccent = g_toastAccent;
        }

        if (wantBanner) {
            std::string tStr = wantTitle ? wantTitle : "";
            std::string sStr = wantSub ? wantSub : "";
            if (!g_sfVisible || g_sfAnimOutSent || g_sfLastTitle != tStr || g_sfLastSub != sStr) {
                if (PushScaleformBanner(tStr.c_str(), sStr.c_str(), wantAccent)) {
                    g_sfVisible = true;
                    g_sfAnimOutSent = false;
                    g_sfLastTitle = std::move(tStr);
                    g_sfLastSub = std::move(sStr);
                }
            }
            if (g_hudScaleform != 0 && GRAPHICS::HAS_SCALEFORM_MOVIE_LOADED(g_hudScaleform)) {
                GRAPHICS::SET_SCRIPT_GFX_DRAW_ORDER(4);
                GRAPHICS::DRAW_SCALEFORM_MOVIE_FULLSCREEN(g_hudScaleform, 255, 255, 255, 255, 0);
            }
            if (exitVis) {
                DrawExitProgressBar(exitProg, exitState);
            }
        } else if (g_sfVisible) {
            if (!g_sfAnimOutSent) {
                if (g_hudScaleform != 0 && GRAPHICS::HAS_SCALEFORM_MOVIE_LOADED(g_hudScaleform)) {
                    GRAPHICS::BEGIN_SCALEFORM_MOVIE_METHOD(g_hudScaleform, "SHARD_ANIM_OUT");
                    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_INT(2);
                    GRAPHICS::SCALEFORM_MOVIE_METHOD_ADD_PARAM_FLOAT(0.25f);
                    GRAPHICS::END_SCALEFORM_MOVIE_METHOD();
                }
                g_sfAnimOutSent = true;
                g_sfFadeOutUntilMs = now + 320ULL;
            }
            if (now < g_sfFadeOutUntilMs) {
                if (g_hudScaleform != 0 && GRAPHICS::HAS_SCALEFORM_MOVIE_LOADED(g_hudScaleform)) {
                    GRAPHICS::SET_SCRIPT_GFX_DRAW_ORDER(4);
                    GRAPHICS::DRAW_SCALEFORM_MOVIE_FULLSCREEN(g_hudScaleform, 255, 255, 255, 255, 0);
                }
            } else {
                g_sfVisible = false;
                g_sfAnimOutSent = false;
                g_sfLastTitle.clear();
                g_sfLastSub.clear();
            }
        }
    } else {
        g_sfVisible = false;
        g_sfAnimOutSent = false;
        g_sfLastTitle.clear();
        g_sfLastSub.clear();
    }
}

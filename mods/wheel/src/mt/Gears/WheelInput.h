#pragma once

#include <vector>

namespace WheelInput {
///////////////////////////////////////////////////////////////////////////////
//                   Mod functions: Reverse/Pedal handling
///////////////////////////////////////////////////////////////////////////////

void HandlePedalsArcade(float wheelThrottleVal, float wheelBrakeVal);
void HandlePedals(float wheelThrottleVal, float wheelBrakeVal);
void HandlePedalsBicycle(float wheelThrottleVal, float wheelBrakeVal);
void HandlePedalsSubmarine(float wheelThrottleVal, float wheelBrakeVal);

///////////////////////////////////////////////////////////////////////////////
//                       Mod functions: Buttons
///////////////////////////////////////////////////////////////////////////////

void CheckButtons();
void CheckExtraVehicleButtons();

///////////////////////////////////////////////////////////////////////////////
//                    Wheel input and force feedback
///////////////////////////////////////////////////////////////////////////////

void PlayFFBGround();
void PlayFFBWater();
void PlayFFBAir();
void PlayFFBBicycle();
void StopFFB();
void DoSteering();

///////////////////////////////////////////////////////////////////////////////
//                        Script-specific utils ????
///////////////////////////////////////////////////////////////////////////////

float GetFFBConstantForce();
float GetProfiledFFBValue(float x, float gamma, int profileMode);

struct SSlipInfo {
    float Angle;
    float Weight;            // kg
    float VelocityAmplitude; // Relative, m/s
};
std::vector<SSlipInfo> CalculateSlipInfo();
}

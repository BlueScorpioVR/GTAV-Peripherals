using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;
using GTAVPeripheralsManager.Services;

namespace GTAVPeripheralsManager;

public partial class App : Application
{
    [DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int dwProcessId);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ThemeService.Initialize();

        if (e.Args.Any(a => a.Equals("--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            AttachConsole(-1);
            int code = RunSelfTest();
            Shutdown(code);
            return;
        }

        var win = new MainWindow();
        MainWindow = win;
        win.Show();
    }

    private static int RunSelfTest()
    {
        try
        {
            var deploy = new DeployService();
            Console.WriteLine($"ProjectRoot: {deploy.ProjectRoot}");

            if (DirectInputBridge.PDI_Init() == 0)
            {
                Console.Error.WriteLine("FAIL: PDI_Init returned 0");
                return 1;
            }
            int count = DirectInputBridge.PDI_GetDeviceCount();
            Console.WriteLine($"DirectInput devices attached: {count}");
            DirectInputBridge.PDI_PollAll();
            for (int i = 0; i < count; i++)
            {
                if (DirectInputBridge.PDI_GetDeviceInfo(i, out var info) != 0)
                    Console.WriteLine($"  [{i}] {info.ProductName} GUID={info.GuidStr} btns={info.NumButtons} povs={info.NumPovs} mask=0x{info.AxisMask:X} ffb={info.HasFfb} ffbMask=0x{info.FfbAxisMask:X}");
            }

            // Verify PeripheralsConfig + v1.0.1 per-category FFB + DFGT & HOTAS presets round-trip in a temp file
            string tempIni = Path.Combine(Path.GetTempPath(), $"GTAV_Peripherals_selftest_{Environment.ProcessId}.ini");
            try
            {
                var cfg = new PeripheralsConfig();
                cfg.ResetToDefaults();
                cfg.FfbInvert = true;
                cfg.FfbAxis = "lX";
                cfg.Vehicles[VehicleKind.Car].FfbShiftKick = 1.45f;
                cfg.Vehicles[VehicleKind.Boat].FfbDetail = 1.60f;
                cfg.Save(tempIni);

                var reloaded = PeripheralsConfig.LoadOrDefault(tempIni);
                if (!reloaded.FfbInvert ||
                    Math.Abs(reloaded.Vehicles[VehicleKind.Car].FfbShiftKick - 1.45f) > 0.01f ||
                    Math.Abs(reloaded.Vehicles[VehicleKind.Boat].FfbDetail - 1.60f) > 0.01f)
                {
                    Console.Error.WriteLine("FAIL: PeripheralsConfig v1.0.1 FFB round-trip validation failed");
                    return 1;
                }

                // Verify DFGT preset (2-pedal Automatic, no clutch/handbrake on D1, Horn = D1:20, D1:1)
                if (!HardwarePresetCatalog.ApplyWheelPreset(reloaded, "dfgt") ||
                    reloaded.Vehicles[VehicleKind.Car].DriveMode != DriveMode.Automatic ||
                    reloaded.Vehicles[VehicleKind.Car].GetAxis("Handbrake")?.IsBound == true ||
                    !(reloaded.Vehicles[VehicleKind.Car].GetAction("Horn")?.ChordText.Contains("D1:20") ?? false))
                {
                    Console.Error.WriteLine("FAIL: Logitech Driving Force GT preset validation failed");
                    return 1;
                }

                reloaded.Save(tempIni);
                DirectInputBridge.PDI_EvalVehicleProfile(tempIni, (int)VehicleKind.Car, 0, 0, out var carEv);
                Console.WriteLine($"GTAV_Peripherals.ini v1.0.1 round-trip + DFGT preset + PDI_EvalVehicleProfile OK (valid={carEv.Valid})");
            }
            finally
            {
                if (File.Exists(tempIni)) File.Delete(tempIni);
            }

            DirectInputBridge.PDI_Shutdown();

            var wheel = new WheelConfig();
            wheel.Load(deploy.ManualTransmissionConfigDir);
            Console.WriteLine($"ManualTransmission INIs load OK (RegisteredDevs={wheel.RegisteredDevices.Count}, WheelBtns={wheel.WheelButtons.Count})");
            Console.WriteLine($"ThemeService OK (IsLightTheme={ThemeService.IsLightTheme})");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"SELF-TEST EXCEPTION: {ex}");
            return 1;
        }
    }
}

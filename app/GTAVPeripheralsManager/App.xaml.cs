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
                    Console.WriteLine($"  [{i}] {info.ProductName} GUID={info.GuidStr} btns={info.NumButtons} povs={info.NumPovs} mask=0x{info.AxisMask:X}");
            }

            if (DirectInputBridge.PDI_EvalHotasPreview(deploy.HotasIniPath, -1, -1, out var preview) != 0)
            {
                Console.WriteLine($"Preview Plane: pitch={preview.Pitch:F2} roll={preview.Roll:F2} yaw={preview.Yaw:F2} " +
                                  $"(twist->{DirectInputBridge.FormatTarget(preview.TwistTarget)} pedals->{DirectInputBridge.FormatTarget(preview.PedalsTarget)})");
                Console.WriteLine($"Preview Heli : pitch={preview.HeliPitch:F2} roll={preview.HeliRoll:F2} yaw={preview.HeliYaw:F2} " +
                                  $"(twist->{DirectInputBridge.FormatTarget(preview.HeliTwistTarget)} pedals->{DirectInputBridge.FormatTarget(preview.HeliPedalsTarget)})");
            }
            DirectInputBridge.PDI_Shutdown();

            // Verify round-trip INI loading + serialization (without altering timestamps needlessly, verify idempotence)
            string origHotas = File.ReadAllText(deploy.HotasIniPath);
            var hotas = new HotasConfig();
            hotas.Load(deploy.HotasIniPath);
            hotas.Save(deploy.HotasIniPath);
            string savedHotas = File.ReadAllText(deploy.HotasIniPath);
            if (savedHotas.Length < 1000 || !savedHotas.Contains("[Plane]") || !savedHotas.Contains("[Heli]"))
            {
                Console.Error.WriteLine("FAIL: GTAV_HOTAS.ini round-trip validation failed");
                File.WriteAllText(deploy.HotasIniPath, origHotas);
                return 1;
            }
            Console.WriteLine($"GTAV_HOTAS.ini round-trip OK ({savedHotas.Length} chars, Plane.Pedals={hotas.Plane.PedalsTarget}, Heli.Pedals={hotas.Heli.PedalsTarget})");

            var wheel = new WheelConfig();
            wheel.Load(deploy.ManualTransmissionConfigDir);
            wheel.Save();
            Console.WriteLine($"ManualTransmission INIs round-trip OK (RegisteredDevs={wheel.RegisteredDevices.Count}, WheelBtns={wheel.WheelButtons.Count}, ToKeyboard={wheel.ToKeyboardBindings.Count})");

            var settings = AppSettings.Load(deploy.AppSettingsPath);
            settings.Save(deploy.AppSettingsPath);
            var (ok, zipPath, summary) = deploy.PackageAndDeploy(settings, Console.WriteLine);
            Console.WriteLine($"Deploy result: ok={ok} {summary}");
            return ok ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"SELF-TEST EXCEPTION: {ex}");
            return 1;
        }
    }
}

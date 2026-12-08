// ============================================================================
// MainWindow.Deploy.cs
// Packaging & ZIP deployment, direct GTA V folder installation, OpenXR HUD
// layer registration, and workspace C++/standalone build script runners.
// ============================================================================
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using GTAVPeripheralsManager.Models;
using GTAVPeripheralsManager.Native;
using GTAVPeripheralsManager.Services;
using Microsoft.Win32;

namespace GTAVPeripheralsManager;
public partial class MainWindow
{
    // ------------------------------------------------------------------------
    // Page 11: Deploy & Build Tab Handlers
    // ------------------------------------------------------------------------
    private void QuickDeploy_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveAllConfigs()) return;
        var (ok, outputZip, summary) = _deploy.PackageAndDeploy(Settings, line => AppendDeployLog(line));
        RefreshManifest();
        SetStatus(summary);
        if (!ok)
        {
            MainTabs.SelectedIndex = 11;
            MessageBox.Show(summary, "Package Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        else
        {
            AppendDeployLog($"SUCCESS: {summary}");
            ShowDeploySuccessDialog("Package & Deploy Complete", summary, outputZip, isFile: true);
        }
    }

    private void InstallDirectFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!SaveAllConfigs()) return;
        var dlg = new OpenFolderDialog
        {
            Title = "Select Destination Mod/Game Folder (GTAV_Peripherals.asi + INIs + Assets)",
            InitialDirectory = Directory.Exists(Settings.DeployFolder) ? Settings.DeployFolder : AppSettings.DefaultDeployFolder
        };
        if (dlg.ShowDialog() != true) return;
        var (ok, summary) = _deploy.InstallDirectlyToFolder(dlg.FolderName, Settings, AppendDeployLog);
        SetStatus(summary);
        if (ok)
        {
            AppendDeployLog($"DIRECT INSTALL OK: {summary}");
            ShowDeploySuccessDialog("Direct Install Complete", summary, dlg.FolderName, isFile: false);
        }
        else
        {
            MessageBox.Show(summary, "Direct Install Error", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void BrowseDeployFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select Deploy Output Folder", InitialDirectory = Directory.Exists(Settings.DeployFolder) ? Settings.DeployFolder : AppSettings.DefaultDeployFolder };
        if (dlg.ShowDialog() == true) Settings.DeployFolder = dlg.FolderName;
    }

    private void BrowseOpenXrFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select OpenXR HUD & Recenter Layer Folder", InitialDirectory = Directory.Exists(Settings.OpenXrLayerFolder) ? Settings.OpenXrLayerFolder : _deploy.ProjectRoot };
        if (dlg.ShowDialog() == true) Settings.OpenXrLayerFolder = dlg.FolderName;
    }

    private void BrowseProfileFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select GTAVXR Profile ASI Folder", InitialDirectory = Directory.Exists(Settings.ProfileIniFolder) ? Settings.ProfileIniFolder : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData) };
        if (dlg.ShowDialog() == true) Settings.ProfileIniFolder = dlg.FolderName;
    }

    private void AutoDetectGtaV_Click(object sender, RoutedEventArgs e)
    {
        string? detected = DeployService.AutoDetectGtaVFolder();
        if (detected != null) { Settings.GtaVGameFolder = detected; SetStatus($"Detected GTA V: {detected}"); }
        else SetStatus("Could not auto-detect GTA5.exe â€” please Browse...");
    }

    private void BrowseGtaVFolder_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFolderDialog { Title = "Select GTA V Root Folder", InitialDirectory = Directory.Exists(Settings.GtaVGameFolder) ? Settings.GtaVGameFolder : Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles) };
        if (dlg.ShowDialog() == true) Settings.GtaVGameFolder = dlg.FolderName;
    }

    private void InstallToGtaVFolder_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(Settings.GtaVGameFolder))
        {
            string? auto = DeployService.AutoDetectGtaVFolder();
            if (auto != null) Settings.GtaVGameFolder = auto;
            else
            {
                MessageBox.Show("Select your GTA V installation folder first.", "GTA V Folder Required", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
        }
        if (!SaveAllConfigs()) return;
        var (ok, summary) = _deploy.InstallDirectlyToFolder(Settings.GtaVGameFolder, Settings, AppendDeployLog);
        SetStatus(summary);
        if (ok) ShowDeploySuccessDialog("GTA V Install Complete", summary, Settings.GtaVGameFolder, isFile: false);
        else MessageBox.Show(summary, "Install Error", MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    private void ShowDeploySuccessDialog(string title, string summary, string targetPath, bool isFile)
    {
        var dlg = new Window
        {
            Title = title,
            Width = 540,
            SizeToContent = SizeToContent.Height,
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            ResizeMode = ResizeMode.NoResize,
            Owner = this,
            Background = TryFindResource("BgBase") as Brush ?? new SolidColorBrush(Color.FromRgb(0x11, 0x16, 0x1F)),
            Foreground = TryFindResource("TextPrimary") as Brush ?? Brushes.White
        };

        var root = new StackPanel { Margin = new Thickness(18) };
        root.Children.Add(new TextBlock
        {
            Text = $"âœ“ {title}",
            FontSize = 16,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x34, 0xD3, 0x99)),
            Margin = new Thickness(0, 0, 0, 6)
        });
        root.Children.Add(new TextBlock
        {
            Text = summary,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 10)
        });
        root.Children.Add(new TextBlock
        {
            Text = isFile ? "Deployed File:" : "Deployed Folder:",
            FontSize = 11,
            FontWeight = FontWeights.Bold,
            Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8)),
            Margin = new Thickness(0, 0, 0, 4)
        });
        root.Children.Add(new TextBox
        {
            Text = targetPath,
            IsReadOnly = true,
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11.5,
            Padding = new Thickness(8, 6, 8, 6),
            Margin = new Thickness(0, 0, 0, 14)
        });

        var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var openBtn = new Button
        {
            Content = "ðŸ“‚ Open File Location",
            Style = TryFindResource("PrimaryButton") as Style,
            Padding = new Thickness(14, 6, 14, 6),
            Margin = new Thickness(0, 0, 8, 0)
        };
        openBtn.Click += (_, _) =>
        {
            try
            {
                if (isFile && File.Exists(targetPath))
                    Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{targetPath}\"") { UseShellExecute = true });
                else
                {
                    string dir = isFile ? (Path.GetDirectoryName(targetPath) ?? targetPath) : targetPath;
                    if (Directory.Exists(dir))
                        Process.Start(new ProcessStartInfo("explorer.exe", $"\"{dir}\"") { UseShellExecute = true });
                }
            }
            catch (Exception ex)
            {
                SetStatus($"Could not open location: {ex.Message}");
            }
        };

        var closeBtn = new Button
        {
            Content = "Close",
            IsCancel = true,
            IsDefault = true,
            Padding = new Thickness(14, 6, 14, 6)
        };
        closeBtn.Click += (_, _) => dlg.Close();

        btnRow.Children.Add(openBtn);
        btnRow.Children.Add(closeBtn);
        root.Children.Add(btnRow);
        dlg.Content = root;
        dlg.ShowDialog();
    }

    private async void RebuildHotas_Click(object sender, RoutedEventArgs e)
    {
        if (!_isBuilding && !_deploy.IsStandaloneMode) await RunBuildScriptAsync(_deploy.HotasBuildBat, "PeripheralsDI & Tester");
    }

    private async void RebuildGears_Click(object sender, RoutedEventArgs e)
    {
        if (!_isBuilding && !_deploy.IsStandaloneMode) await RunBuildScriptAsync(_deploy.GearsBuildBat, "Unified GTAV_Peripherals.asi");
    }

    private async void RebuildOpenXr_Click(object sender, RoutedEventArgs e)
    {
        if (!_isBuilding && !_deploy.IsStandaloneMode) await RunBuildScriptAsync(_deploy.OpenXrBuildBat, "OpenXR HUD & Recenter Layer");
    }

    private async void BuildStandaloneExe_Click(object sender, RoutedEventArgs e)
    {
        if (_isBuilding || _deploy.IsStandaloneMode) return;
        if (!SaveAllConfigs()) return;
        int code = await RunBuildScriptAsync(_deploy.PublishSingleExeBat, "Standalone Single-File Setup EXE");
        if (code == 0 && File.Exists(_deploy.StandaloneExePath))
            AppendDeployLog($"Standalone EXE ready: {_deploy.StandaloneExePath} ({new FileInfo(_deploy.StandaloneExePath).Length:N0} bytes)");
    }

    private async System.Threading.Tasks.Task<int> RunBuildScriptAsync(string batPath, string label)
    {
        _isBuilding = true;
        BuildHotasBtn.IsEnabled = false; BuildGearsBtn.IsEnabled = false;
        BuildOpenXrBtn.IsEnabled = false; BuildStandaloneBtn.IsEnabled = false;
        SetStatus($"Building {label}...");
        AppendDeployLog($"=== Building {label} ===");
        int code = await DeployService.RunBatchAsync(batPath, AppendDeployLog);
        RefreshManifest();
        BuildHotasBtn.IsEnabled = true; BuildGearsBtn.IsEnabled = true;
        BuildOpenXrBtn.IsEnabled = true; BuildStandaloneBtn.IsEnabled = true;
        _isBuilding = false;
        SetStatus(code == 0 ? $"{label} build succeeded." : $"{label} build failed (exit {code}).");
        return code;
    }

    private void OpenDeployFolder_Click(object sender, RoutedEventArgs e)
    {
        if (!Directory.Exists(Settings.DeployFolder)) Directory.CreateDirectory(Settings.DeployFolder);
        Process.Start(new ProcessStartInfo { FileName = Settings.DeployFolder, UseShellExecute = true });
    }

    private void LaunchConsoleTester_Click(object sender, RoutedEventArgs e)
    {
        if (!File.Exists(_deploy.HotasTesterPath))
        {
            MessageBox.Show($"Not found:\n{_deploy.HotasTesterPath}", "Tester Missing", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }
        Process.Start(new ProcessStartInfo
        {
            FileName = _deploy.HotasTesterPath,
            WorkingDirectory = Path.GetDirectoryName(_deploy.HotasTesterPath)!,
            UseShellExecute = true
        });
    }

    private void AppendDeployLog(string line)
    {
        if (!Dispatcher.CheckAccess()) { Dispatcher.Invoke(() => AppendDeployLog(line)); return; }
        DeployLogBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {line}{Environment.NewLine}");
        DeployLogBox.ScrollToEnd();
    }
}

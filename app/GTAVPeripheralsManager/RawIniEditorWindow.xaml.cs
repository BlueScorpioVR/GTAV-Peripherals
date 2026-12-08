using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace GTAVPeripheralsManager;

public partial class RawIniEditorWindow : Window
{
    public sealed class IniFileOption
    {
        public string Label { get; init; } = "";
        public string Path { get; init; } = "";
        public override string ToString() => Label;
    }

    private readonly Action _onSavedCallback;
    private string _currentPath = "";

    public RawIniEditorWindow(IEnumerable<(string Label, string Path)> files, Action onSavedCallback, int initialIndex = 0)
    {
        InitializeComponent();
        _onSavedCallback = onSavedCallback;
        foreach (var (label, path) in files)
            FileSelector.Items.Add(new IniFileOption { Label = label, Path = path });

        if (FileSelector.Items.Count > 0)
            FileSelector.SelectedIndex = Math.Clamp(initialIndex, 0, FileSelector.Items.Count - 1);
    }

    private void FileSelector_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (FileSelector.SelectedItem is IniFileOption opt)
        {
            _currentPath = opt.Path;
            FilePathText.Text = _currentPath;
            LoadCurrent();
        }
    }

    private void LoadCurrent()
    {
        if (string.IsNullOrEmpty(_currentPath) || !File.Exists(_currentPath))
        {
            EditorBox.Text = "";
            StatusLabel.Text = "File not found.";
            return;
        }
        EditorBox.Text = File.ReadAllText(_currentPath, Encoding.UTF8);
        StatusLabel.Text = $"Loaded {EditorBox.Text.Length:N0} chars.";
    }

    private void Reload_Click(object sender, RoutedEventArgs e) => LoadCurrent();

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrEmpty(_currentPath)) return;
        File.WriteAllText(_currentPath, EditorBox.Text, new UTF8Encoding(false));
        _onSavedCallback();
        StatusLabel.Text = $"Saved and reloaded into GUI at {DateTime.Now:HH:mm:ss}.";
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();
}

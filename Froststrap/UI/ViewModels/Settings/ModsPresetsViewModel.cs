// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using Froststrap.AppData;
using System.Collections.ObjectModel;
using System.IO.Compression;
using System.Windows.Input;
using Windows.Win32;
using Windows.Win32.Foundation;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class ModsPresetsViewModel : NotifyPropertyChangedViewModel
{
    public event EventHandler? OpenModsEvent;
    public event EventHandler? OpenCommunityModsEvent;
    public event EventHandler? OpenModGeneratorEvent;
    private void OpenMods() => OpenModsEvent?.Invoke(this, EventArgs.Empty);
    private void OpenCommunityMods() => OpenCommunityModsEvent?.Invoke(this, EventArgs.Empty);
    private void OpenModGenerator() => OpenModGeneratorEvent?.Invoke(this, EventArgs.Empty);
    public ICommand OpenModsCommand { get; }
    public ICommand OpenCommunityModsCommand { get; }
    public ICommand OpenModGeneratorCommand { get; }

    private static readonly Dictionary<string, byte[]> FontHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        { "TTF", [0x00, 0x01, 0x00, 0x00] },
        { "OTF", "OTTO"u8.ToArray() },
        { "TTC", "ttcf"u8.ToArray() }
    };

    public ModsPresetsViewModel()
    {
        OpenModsCommand = new RelayCommand(OpenMods);
        OpenCommunityModsCommand = new RelayCommand(OpenCommunityMods);
        OpenModGeneratorCommand = new RelayCommand(OpenModGenerator);

        AddCustomCursorModCommand = new AsyncRelayCommand(AddCustomCursorMod);
        AddCustomShiftlockModCommand = new AsyncRelayCommand(AddCustomShiftlockMod);
        AddCustomDeathSoundCommand = new AsyncRelayCommand(AddCustomDeathSound);
        ChooseCustomFontCommand = new AsyncRelayCommand(ChooseCustomFont);
        RemoveCustomFontCommand = new RelayCommand(RemoveCustomFont);
        RemoveCustomCursorModCommand = new RelayCommand(RemoveCustomCursorMod);
        RemoveCustomShiftlockModCommand = new RelayCommand(RemoveCustomShiftlockMod);
        RemoveCustomDeathSoundCommand = new RelayCommand(RemoveCustomDeathSound);

        LoadCustomCursorSets();

        LoadCursorPathsForSelectedSet();

        NotifyCursorStates();
    }

    public IAsyncRelayCommand AddCustomCursorModCommand { get; }
    public IAsyncRelayCommand AddCustomShiftlockModCommand { get; }
    public IAsyncRelayCommand AddCustomDeathSoundCommand { get; }
    public IAsyncRelayCommand ChooseCustomFontCommand { get; }
    public IRelayCommand RemoveCustomFontCommand { get; }

    public IRelayCommand RemoveCustomCursorModCommand { get; }
    public IRelayCommand RemoveCustomShiftlockModCommand { get; }
    public IRelayCommand RemoveCustomDeathSoundCommand { get; }

    public bool IsCustomFontSet => !string.IsNullOrEmpty(TextFontTask?.NewState);

    private async Task ChooseCustomFont()
    {
        var topLevel = GetDialogTopLevel();
        if (topLevel is null)
        {
            App.Logger.Error("Could not find a main window for custom font selection.");
            return;
        }

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Custom Font",
            FileTypeFilter = [new FilePickerFileType("Font Files") { Patterns = ["*.ttf", "*.otf", "*.ttc"] }],
            AllowMultiple = false
        });

        if (files is not { Count: > 0 }) return;

        string? filePath = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(filePath)) return;

        try
        {
            string extension = Path.GetExtension(filePath).TrimStart('.').ToUpperInvariant();

            byte[] headerSnippet = new byte[4];

            using var fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true);

            await fs.ReadExactlyAsync(headerSnippet.AsMemory(0, 4));

            if (!FontHeaders.TryGetValue(extension, out var expectedHeader) ||
                !expectedHeader.SequenceEqual(headerSnippet))
            {
                await Frontend.ShowMessageBox("Custom Font Invalid", MessageBoxImage.Error);
                return;
            }

            TextFontTask.NewState = filePath;
            OnPropertyChanged(nameof(IsCustomFontSet));
        }
        catch (Exception ex)
        {
            await Frontend.ShowMessageBox($"Error loading font: {ex.Message}", MessageBoxImage.Error);
        }
    }

    private void RemoveCustomFont()
    {
        TextFontTask.NewState = string.Empty;
        OnPropertyChanged(nameof(IsCustomFontSet));
    }

    public ICommand OpenCompatSettingsCommand => new RelayCommand(OpenCompatSettings);
    public ICommand OpenModsFolderCommand => new RelayCommand(OpenModsFolder);
    public ModPresetTask OldAvatarBackgroundTask { get; } = new("OldAvatarBackground", @"ExtraContent\places\Mobile.rbxl", "OldAvatarBackground.rbxl");

    public EmojiModPresetTask EmojiFontTask { get; } = new();

    private static readonly string[] CursorOverridePaths =
    [
        @"content\textures\ArrowCursor.png",
        @"content\textures\ArrowCursorDecalDrag.png",
        @"content\textures\Cursors\KeyboardMouse\ArrowCursor.png",
        @"content\textures\Cursors\KeyboardMouse\ArrowFarCursor.png",
        @"content\textures\Cursors\KeyboardMouse\IBeamCursor.png"
    ];

    private static readonly string[] ShiftlockOverridePaths =
    [
        @"content\textures\MouseLockedCursor.png",
        @"content\textures\MouseLockedCursor1.png"
    ];

    public EnumModPresetTask<Enums.CursorType> CursorTypeTask { get; } = new("CursorType", new()
    {
        {
            Enums.CursorType.From2006, new()
            {
                { @"content\textures\Cursors\KeyboardMouse\ArrowCursor.png",    "Cursor.From2006.ArrowCursor.png"    },
                { @"content\textures\Cursors\KeyboardMouse\ArrowFarCursor.png", "Cursor.From2006.ArrowFarCursor.png" },
                { @"content\textures\ArrowCursor.png", "Cursor.From2006.ArrowCursor.png" },
                { @"content\textures\ArrowCursorDecalDrag.png", "Cursor.From2006.ArrowCursor.png" }
            }
        },
        {
            Enums.CursorType.From2013, new()
            {
                { @"content\textures\Cursors\KeyboardMouse\ArrowCursor.png",    "Cursor.From2013.ArrowCursor.png"    },
                { @"content\textures\Cursors\KeyboardMouse\ArrowFarCursor.png", "Cursor.From2013.ArrowFarCursor.png" },
                { @"content\textures\ArrowCursor.png", "Cursor.From2013.ArrowCursor.png" },
                { @"content\textures\ArrowCursorDecalDrag.png", "Cursor.From2013.ArrowCursor.png" }
            }
        },
        {
            Enums.CursorType.BlackAndWhiteDot, new()
            {
                { @"content\textures\Cursors\KeyboardMouse\ArrowCursor.png",    "Cursor.BlackAndWhiteDot.ArrowCursor.png"    },
                { @"content\textures\Cursors\KeyboardMouse\ArrowFarCursor.png", "Cursor.BlackAndWhiteDot.ArrowFarCursor.png" },
                { @"content\textures\Cursors\KeyboardMouse\IBeamCursor.png", "Cursor.BlackAndWhiteDot.IBeamCursor.png" },
                { @"content\textures\ArrowCursor.png", "Cursor.BlackAndWhiteDot.ArrowCursor.png" },
                { @"content\textures\ArrowCursorDecalDrag.png", "Cursor.BlackAndWhiteDot.ArrowCursor.png" }
            }
        },
        {
            Enums.CursorType.PurpleCross, new()
            {
                { @"content\textures\Cursors\KeyboardMouse\ArrowCursor.png",    "Cursor.PurpleCross.ArrowCursor.png"    },
                { @"content\textures\Cursors\KeyboardMouse\ArrowFarCursor.png", "Cursor.PurpleCross.ArrowFarCursor.png" },
                { @"content\textures\Cursors\KeyboardMouse\IBeamCursor.png", "Cursor.PurpleCross.IBeamCursor.png" },
                { @"content\textures\ArrowCursor.png", "Cursor.PurpleCross.ArrowCursor.png" },
                { @"content\textures\ArrowCursorDecalDrag.png", "Cursor.PurpleCross.ArrowCursor.png" }
            }
        }
    }, CursorOverridePaths);

    public FontModPresetTask TextFontTask { get; } = new();

    private const uint SHOP_FILEPATH = 0x00000002;

    public static void ShowFileProperties(string filePath, string tabName)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
            return;

        _ = PInvoke.SHObjectProperties(
            HWND.Null,
            (Windows.Win32.UI.Shell.SHOP_TYPE)SHOP_FILEPATH,
            filePath,
            tabName
        );
    }

    private void OpenCompatSettings()
    {
        string path = App.Clients.PlayerDeployment.ExecutablePath;

        if (File.Exists(path))
        {
            ShowFileProperties(path, "Compatibility");
        }
        else
        {
            _ = Frontend.ShowMessageBox(Strings.Common_RobloxNotInstalled, MessageBoxImage.Error);
        }
    }

    private void OpenModsFolder() => Froststrap.Utility.Threading.ShellExecute(Paths.Modifications);

    private static string SoundPath => Path.Combine(Paths.Modifications, "content", "sounds");

    private static readonly string[] SoundFiles = ["oof.ogg"];

    private static readonly FilePickerFileType CursorImageFileType = new("Cursor Images")
    {
        Patterns = ["*.png", "*.ico", "*.cur", "*.ani"]
    };

    private static string ModPath(string relative)
        => Path.Combine(Paths.Modifications, Path.Combine(relative.Split(['\\', '/'], StringSplitOptions.RemoveEmptyEntries)));

    private static IEnumerable<string> ExistingModPaths(IEnumerable<string> relativePaths)
        => relativePaths.Select(ModPath);

    public static bool HasCustomCursors => CursorOverridePaths.Any(p => File.Exists(ModPath(p)));
    public static bool HasCustomShiftlock => ShiftlockOverridePaths.Any(p => File.Exists(ModPath(p)));
    public static bool HasCustomDeathSound => SoundFiles.Any(f => File.Exists(Path.Combine(SoundPath, f)));

    private void RefreshStates()
    {
        OnPropertyChanged(nameof(HasCustomCursors));
        OnPropertyChanged(nameof(HasCustomShiftlock));
        OnPropertyChanged(nameof(HasCustomDeathSound));
    }

    public async Task AddCustomCursorMod() =>
        await AddCustomFileAsync(ExistingModPaths(CursorOverridePaths).ToArray(), Path.Combine(Paths.Modifications, "content", "textures"), "Select Cursor",
            [CursorImageFileType], "cursors", RefreshStates, convertToPng: true);

    public async Task AddCustomShiftlockMod() =>
        await AddCustomFileAsync(ExistingModPaths(ShiftlockOverridePaths).ToArray(), Path.Combine(Paths.Modifications, "content", "textures"), "Select Shiftlock",
            [CursorImageFileType], "shiftlock", RefreshStates, convertToPng: true);

    public async Task AddCustomDeathSound() =>
        await AddCustomFileAsync(SoundFiles, SoundPath, "Select Death Sound",
            [new FilePickerFileType("Audio") { Patterns = ["*.ogg"] }], "death sound", RefreshStates);

    public void RemoveCustomCursorMod() =>
        RemoveCustomFile(ExistingModPaths(CursorOverridePaths).ToArray(), Path.Combine(Paths.Modifications, "content", "textures"), "No custom cursors found.", RefreshStates);

    public void RemoveCustomShiftlockMod() =>
        RemoveCustomFile(ExistingModPaths(ShiftlockOverridePaths).ToArray(), Path.Combine(Paths.Modifications, "content", "textures"), "No shiftlock found.", RefreshStates);

    public void RemoveCustomDeathSound() =>
        RemoveCustomFile(SoundFiles, SoundPath, "No death sound found.", RefreshStates);

    private static Window? GetDialogTopLevel()
    {
        if (Avalonia.Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
    }

    private static async Task AddCustomFileAsync(string[] targetFiles, string targetDir, string dialogTitle, FilePickerFileType[] filters, string failureText, Action? postAction, bool convertToPng = false)
    {
        var topLevel = GetDialogTopLevel();

        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = dialogTitle,
            FileTypeFilter = filters,
            AllowMultiple = false
        });

        if (files == null || files.Count == 0) return;

        string? sourcePath = files[0].TryGetLocalPath();
        if (string.IsNullOrEmpty(sourcePath)) return;

        try
        {
            byte[]? pngBytes = null;

            if (convertToPng)
            {
                pngBytes = Froststrap.Utility.CursorConverter.TryConvertToPng(sourcePath);

                if (pngBytes == null)
                {
                    _ = Frontend.ShowMessageBox($"Unsupported or invalid cursor file:\n{Path.GetFileName(sourcePath)}", MessageBoxImage.Error);
                    return;
                }
            }

            if (!Directory.Exists(targetDir))
                Directory.CreateDirectory(targetDir);

            foreach (var name in targetFiles)
            {
                string destPath = Path.IsPathRooted(name) ? name : Path.Combine(targetDir, name);
                Directory.CreateDirectory(Path.GetDirectoryName(destPath)!);

                if (pngBytes != null)
                    await File.WriteAllBytesAsync(destPath, pngBytes);
                else
                    File.Copy(sourcePath, destPath, overwrite: true);
            }

            postAction?.Invoke();
        }
        catch (Exception ex)
        {
            _ = Frontend.ShowMessageBox($"Failed to add {failureText}:\n{ex.Message}", MessageBoxImage.Error);
        }
    }

    private static void RemoveCustomFile(string[] targetFiles, string targetDir, string notFoundMessage, Action postAction)
    {
        bool anyDeleted = false;

        foreach (var name in targetFiles)
        {
            string filePath = Path.IsPathRooted(name) ? name : Path.Combine(targetDir, name);
            if (File.Exists(filePath))
            {
                try
                {
                    File.Delete(filePath);
                    anyDeleted = true;
                }
                catch (Exception ex)
                {
                    _ = Frontend.ShowMessageBox($"Failed to remove {name}:\n{ex.Message}", MessageBoxImage.Error);
                }
            }
        }

        if (!anyDeleted)
        {
            _ = Frontend.ShowMessageBox(notFoundMessage, MessageBoxImage.Information);
        }

        postAction?.Invoke();
    }

    #region Custom Cursor Set
    public ObservableCollection<CustomCursorSet> CustomCursorSets { get; } = [];

    private int _selectedCustomCursorSetIndex = -1;
    public int SelectedCustomCursorSetIndex
    {
        get => _selectedCustomCursorSetIndex;
        set
        {
            if (_selectedCustomCursorSetIndex != value)
            {
                _selectedCustomCursorSetIndex = value;
                OnPropertyChanged(nameof(SelectedCustomCursorSetIndex));
                OnPropertyChanged(nameof(SelectedCustomCursorSet));
                OnPropertyChanged(nameof(IsCustomCursorSetSelected));
                SelectedCustomCursorSetName = SelectedCustomCursorSet?.Name ?? "";

                LoadCursorPathsForSelectedSet();
                NotifyCursorStates();
            }
        }
    }

    public CustomCursorSet? SelectedCustomCursorSet =>
        (_selectedCustomCursorSetIndex >= 0 && _selectedCustomCursorSetIndex < CustomCursorSets.Count)
        ? CustomCursorSets[_selectedCustomCursorSetIndex] : null;

    public bool IsCustomCursorSetSelected => SelectedCustomCursorSet is not null;

    private string _selectedCustomCursorSetName = string.Empty;
    public string SelectedCustomCursorSetName
    {
        get => _selectedCustomCursorSetName;
        set
        {
            if (_selectedCustomCursorSetName != value)
            {
                _selectedCustomCursorSetName = value;
                OnPropertyChanged(nameof(SelectedCustomCursorSetName));
            }
        }
    }

    public IAsyncRelayCommand<Control> ImportCursorSetCommand => new AsyncRelayCommand<Control>(async c => await ImportCursorSet(c));
    public IAsyncRelayCommand<Control> ExportCursorSetCommand => new AsyncRelayCommand<Control>(async c => await ExportCursorSet(c));
    public IAsyncRelayCommand<Control> AddMouseLockedCursorCommand => new AsyncRelayCommand<Control>(async c => await AddCursorImage("MouseLockedCursor.png", c));
    public IAsyncRelayCommand<Control> AddArrowCursorCommand => new AsyncRelayCommand<Control>(async c => await AddCursorImage("ArrowCursor.png", c));
    public IAsyncRelayCommand<Control> AddArrowFarCursorCommand => new AsyncRelayCommand<Control>(async c => await AddCursorImage("ArrowFarCursor.png", c));
    public IAsyncRelayCommand<Control> AddIBeamCursorCommand => new AsyncRelayCommand<Control>(async c => await AddCursorImage("IBeamCursor.png", c));
    public IRelayCommand GetCurrentCursorSetCommand => new RelayCommand(GetCurrentCursorSet);
    public IRelayCommand AddCustomCursorSetCommand => new RelayCommand(AddCustomCursorSet);
    public IRelayCommand DeleteCustomCursorSetCommand => new RelayCommand(DeleteCustomCursorSet);
    public IRelayCommand RenameCustomCursorSetCommand => new RelayCommand(RenameCustomCursorSet);
    public IRelayCommand ApplyCursorSetCommand => new RelayCommand(ApplyCursorSet);
    public IRelayCommand DeleteCursorCommand => new RelayCommand<string>(DeleteCursorImage);

    private void LoadCustomCursorSets()
    {
        CustomCursorSets.Clear();
        Directory.CreateDirectory(Paths.CustomCursors);

        foreach (var dir in Directory.GetDirectories(Paths.CustomCursors))
        {
            CustomCursorSets.Add(new CustomCursorSet { Name = Path.GetFileName(dir), FolderPath = dir });
        }

        if (CustomCursorSets.Count > 0) SelectedCustomCursorSetIndex = 0;
    }

    private void AddCustomCursorSet()
    {
        string basePath = Paths.CustomCursors;
        int index = 1;
        string newFolderPath;
        do { newFolderPath = Path.Combine(basePath, $"Custom Cursor Set {index++}"); }
        while (Directory.Exists(newFolderPath));

        try
        {
            Directory.CreateDirectory(newFolderPath);
            CustomCursorSets.Add(new CustomCursorSet { Name = Path.GetFileName(newFolderPath), FolderPath = newFolderPath });
            SelectedCustomCursorSetIndex = CustomCursorSets.Count - 1;
        }
        catch (Exception ex) { App.Logger.Error(ex, "Failed to add custom cursor set"); }
    }

    private void DeleteCustomCursorSet()
    {
        if (SelectedCustomCursorSet is null) return;
        try
        {
            if (Directory.Exists(SelectedCustomCursorSet.FolderPath)) Directory.Delete(SelectedCustomCursorSet.FolderPath, true);
            CustomCursorSets.Remove(SelectedCustomCursorSet);
            SelectedCustomCursorSetIndex = CustomCursorSets.Count > 0 ? 0 : -1;
        }
        catch (Exception ex) { App.Logger.Error(ex, "Failed to delete custom cursor set"); }
    }

    private void RenameCustomCursorSet()
    {
        if (SelectedCustomCursorSet is null || string.IsNullOrWhiteSpace(SelectedCustomCursorSetName) || SelectedCustomCursorSet.Name == SelectedCustomCursorSetName) return;
        if (PathValidator.IsFileNameValid(SelectedCustomCursorSetName) != PathValidator.ValidationResult.Ok) return;

        try
        {
            string newPath = Path.Combine(Paths.CustomCursors, SelectedCustomCursorSetName);
            Directory.Move(SelectedCustomCursorSet.FolderPath, newPath);
            int idx = _selectedCustomCursorSetIndex;
            CustomCursorSets[idx] = new CustomCursorSet { Name = SelectedCustomCursorSetName, FolderPath = newPath };
            SelectedCustomCursorSetIndex = idx;
        }
        catch (Exception ex) { App.Logger.Error(ex, "Failed to rename custom cursor set"); }
    }

    private void ApplyCursorSet()
    {
        if (SelectedCustomCursorSet is null)
        {
            _ = Frontend.ShowMessageBox("Please select a cursor set first.", MessageBoxImage.Warning);
            return;
        }

        try
        {
            // Remove every cursor/MouseLocked override owned by HoleStrap so no
            // stale file (or a conflicting mod root file) can survive the switch.
            foreach (string relative in CursorOverridePaths.Concat(ShiftlockOverridePaths))
            {
                string fullPath = ModPath(relative);
                if (File.Exists(fullPath))
                    File.Delete(fullPath);
            }

            string sourceRoot = SelectedCustomCursorSet.FolderPath;
            foreach (string file in Directory.GetFiles(sourceRoot, "*.png", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(sourceRoot, file).Replace('\\', '/');
                string normalized = relative.StartsWith("content/textures/", StringComparison.OrdinalIgnoreCase)
                    ? relative["content/textures/".Length..]
                    : relative;

                if (!IsManagedCursorRelativePath(normalized))
                {
                    // Older exports may be flat; map known file names to their target.
                    string? mapped = GetManagedRelativePathForFileName(Path.GetFileName(file));
                    if (mapped is null)
                        continue;
                    normalized = mapped;
                }

                CopyCursorToOverrides(file, normalized);
            }

            _ = Frontend.ShowMessageBox($"Cursor set '{SelectedCustomCursorSet.Name}' applied successfully!", MessageBoxImage.Information);
            RefreshStates();
        }
        catch (Exception ex) { App.Logger.Error(ex, "Failed to apply cursor set"); }
    }

    private static bool IsManagedCursorRelativePath(string relative)
    {
        string normalized = relative.Replace('\\', '/');
        if (normalized.StartsWith("content/textures/", StringComparison.OrdinalIgnoreCase))
            normalized = normalized["content/textures/".Length..];

        return CursorOverridePaths.Concat(ShiftlockOverridePaths)
            .Select(p => p.Replace('\\', '/'))
            .Select(p => p.StartsWith("content/textures/", StringComparison.OrdinalIgnoreCase)
                ? p["content/textures/".Length..]
                : p)
            .Any(p => string.Equals(p, normalized, StringComparison.OrdinalIgnoreCase));
    }

    private static string? GetManagedRelativePathForFileName(string fileName)
        => Path.GetFileName(fileName) switch
        {
            "ArrowCursor.png" => "Cursors/KeyboardMouse/ArrowCursor.png",
            "ArrowFarCursor.png" => "Cursors/KeyboardMouse/ArrowFarCursor.png",
            "IBeamCursor.png" => "Cursors/KeyboardMouse/IBeamCursor.png",
            "ArrowCursorDecalDrag.png" => "Cursors/KeyboardMouse/ArrowCursor.png",
            "MouseLockedCursor.png" or "MouseLockedCursor1.png" => "MouseLockedCursor.png",
            _ => null
        };

    private static void CopyCursorToOverrides(string sourceFile, string relative)
    {
        string normalized = relative.Replace('\\', '/');
        string targetRelative = normalized.StartsWith("content/textures/", StringComparison.OrdinalIgnoreCase)
            ? normalized["content/textures/".Length..]
            : normalized;

        // Keep the root and KeyboardMouse copies in sync so Kliko's Mod or other
        // mods cannot outweigh one of them with a different cursor image.
        var targets = new List<string> { targetRelative };
        if (string.Equals(targetRelative, "ArrowCursor.png", StringComparison.OrdinalIgnoreCase))
        {
            targets.Add("Cursors/KeyboardMouse/ArrowCursor.png");
            targets.Add("ArrowCursorDecalDrag.png");
        }
        else if (string.Equals(targetRelative, "Cursors/KeyboardMouse/ArrowCursor.png", StringComparison.OrdinalIgnoreCase))
        {
            targets.Add("ArrowCursor.png");
            targets.Add("ArrowCursorDecalDrag.png");
        }
        else if (string.Equals(targetRelative, "ArrowCursorDecalDrag.png", StringComparison.OrdinalIgnoreCase))
        {
            targets.Add("ArrowCursor.png");
            targets.Add("Cursors/KeyboardMouse/ArrowCursor.png");
        }
        else if (string.Equals(targetRelative, "MouseLockedCursor.png", StringComparison.OrdinalIgnoreCase))
        {
            targets.Add("MouseLockedCursor1.png");
        }
        else if (string.Equals(targetRelative, "MouseLockedCursor1.png", StringComparison.OrdinalIgnoreCase))
        {
            targets.Add("MouseLockedCursor.png");
        }

        foreach (string target in targets)
        {
            string dest = ModPath("content/textures/" + target);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(sourceFile, dest, overwrite: true);
        }
    }

    private async Task ExportCursorSet(Control? control)
    {
        if (SelectedCustomCursorSet is null) return;

        var topLevel = GetDialogTopLevel() ?? TopLevel.GetTopLevel(control);
        if (topLevel == null) return;

        var file = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export Cursor Set",
            SuggestedFileName = $"{SelectedCustomCursorSet.Name}.zip",
            FileTypeChoices = [new FilePickerFileType("Zip Archive") { Patterns = ["*.zip"] }]
        });

        if (file is null) return;

        try
        {
            string destinationPath = file.TryGetLocalPath() ?? string.Empty;
            if (string.IsNullOrEmpty(destinationPath)) return;

            if (File.Exists(destinationPath)) File.Delete(destinationPath);

            await ZipFile.CreateFromDirectoryAsync(SelectedCustomCursorSet.FolderPath, destinationPath);

            Froststrap.Utility.Threading.ShellExecute(destinationPath, select: true);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to export cursor set");
        }
    }

    private async Task ImportCursorSet(Control? control)
    {
        if (SelectedCustomCursorSet is null) return;

        var topLevel = GetDialogTopLevel() ?? TopLevel.GetTopLevel(control);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Import Cursor Set",
            FileTypeFilter = [new FilePickerFileType("Zip Archive") { Patterns = ["*.zip"] }],
            AllowMultiple = false
        });

        if (files == null || files.Count == 0) return;

        try
        {
            string? zipPath = files[0].TryGetLocalPath();
            if (string.IsNullOrEmpty(zipPath)) return;

            string tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

            await ZipFile.ExtractToDirectoryAsync(zipPath, tempPath);

            string setRoot = SelectedCustomCursorSet.FolderPath;
            Directory.CreateDirectory(setRoot);
            foreach (string relative in CursorOverridePaths.Concat(ShiftlockOverridePaths))
            {
                string existing = Path.Combine(setRoot, Path.Combine(relative.Replace('\\', '/').Split('/')));
                if (File.Exists(existing))
                    File.Delete(existing);
            }

            foreach (string file in Directory.GetFiles(tempPath, "*.png", SearchOption.AllDirectories))
            {
                string archiveRelative = Path.GetRelativePath(tempPath, file).Replace('\\', '/');
                if (archiveRelative.StartsWith("content/textures/", StringComparison.OrdinalIgnoreCase))
                    archiveRelative = archiveRelative["content/textures/".Length..];

                string? targetRelative = IsManagedCursorRelativePath(archiveRelative)
                    ? archiveRelative
                    : GetManagedRelativePathForFileName(Path.GetFileName(file));

                if (targetRelative is null)
                    continue;

                string dest = Path.Combine(setRoot, Path.Combine(targetRelative.Split('/')));
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, overwrite: true);
            }

            Directory.Delete(tempPath, true);

            LoadCursorPathsForSelectedSet();
            NotifyCursorStates();
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to import cursor set");
        }
    }

    private async Task AddCursorImage(string fileName, Control? control)
    {
        if (SelectedCustomCursorSet is null) return;

        var topLevel = GetDialogTopLevel() ?? TopLevel.GetTopLevel(control);
        if (topLevel == null) return;

        var files = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select Cursor Image",
            FileTypeFilter = [CursorImageFileType],
            AllowMultiple = false
        });

        if (files == null || files.Count == 0) return;

        try
        {
            string? sourcePath = files[0].TryGetLocalPath();
            string? dest = GetCursorTargetPath(fileName);

            if (sourcePath != null && dest != null)
            {
                byte[]? pngBytes = Froststrap.Utility.CursorConverter.TryConvertToPng(sourcePath);

                if (pngBytes == null)
                {
                    _ = Frontend.ShowMessageBox($"Unsupported or invalid cursor file:\n{Path.GetFileName(sourcePath)}", MessageBoxImage.Error);
                    return;
                }

                await File.WriteAllBytesAsync(dest, pngBytes);
                UpdateCursorPathAndPreview(fileName, dest);
                NotifyCursorStates();
            }
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to add cursor image");
        }
    }

    private void GetCurrentCursorSet()
    {
        if (SelectedCustomCursorSet is null)
        {
            _ = Frontend.ShowMessageBox("Please select a cursor set first.", MessageBoxImage.Warning);
            return;
        }

        string targetBase = SelectedCustomCursorSet.FolderPath;

        try
        {
            Directory.CreateDirectory(targetBase);
            foreach (string relative in CursorOverridePaths.Concat(ShiftlockOverridePaths))
            {
                string dest = Path.Combine(targetBase, Path.Combine(relative.Replace('\\', '/').Split('/')));
                if (File.Exists(dest))
                    File.Delete(dest);
            }

            var copiedAny = false;
            foreach (string relative in CursorOverridePaths.Concat(ShiftlockOverridePaths))
            {
                string source = ModPath(relative);
                if (!File.Exists(source))
                    continue;

                string normalized = relative.Replace('\\', '/');
                // Prefer the KeyboardMouse path for ArrowCursor; root duplicates are
                // derived from it when the set is applied.
                if (normalized is "ArrowCursor.png" or "ArrowCursorDecalDrag.png"
                    && File.Exists(ModPath("content/textures/Cursors/KeyboardMouse/ArrowCursor.png")))
                    continue;
                if (normalized == "MouseLockedCursor1.png"
                    && File.Exists(ModPath("content/textures/MouseLockedCursor.png")))
                    continue;

                string dest = Path.Combine(targetBase, Path.Combine(normalized.Split('/')));
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(source, dest, overwrite: true);
                copiedAny = true;
            }

            if (!copiedAny)
                _ = Frontend.ShowMessageBox("No cursor files were found in Modifications to copy.", MessageBoxImage.Information);
            else
                _ = Frontend.ShowMessageBox("Current cursor set copied into selected folder.", MessageBoxImage.Information);
            NotifyCursorStates();
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Failed to read current cursor set");
            _ = Frontend.ShowMessageBox($"Failed to get current cursor set:\n{ex.Message}", MessageBoxImage.Error);
        }

        LoadCursorPathsForSelectedSet();
        NotifyCursorStates();
    }

    private void DeleteCursorImage(string? fileName)
    {
        if (fileName is null) return;
        string? path = GetCursorTargetPath(fileName);
        if (path != null && File.Exists(path)) { File.Delete(path); UpdateCursorPathAndPreview(fileName, ""); NotifyCursorStates(); }
    }

    private string? GetCursorTargetPath(string fileName)
    {
        if (SelectedCustomCursorSet is null) return null;
        string folder = fileName == "MouseLockedCursor.png" ? SelectedCustomCursorSet.FolderPath : Path.Combine(SelectedCustomCursorSet.FolderPath, "Cursors", "KeyboardMouse");
        Directory.CreateDirectory(folder);
        return Path.Combine(folder, fileName);
    }

    private void NotifyCursorStates()
    {
        OnPropertyChanged(nameof(HasShiftlockCursor));
        OnPropertyChanged(nameof(HasArrowCursor));
        OnPropertyChanged(nameof(HasArrowFarCursor));
        OnPropertyChanged(nameof(HasIBeamCursor));
    }

    public bool HasShiftlockCursor => File.Exists(GetCursorTargetPath("MouseLockedCursor.png"));
    public bool HasArrowCursor => File.Exists(GetCursorTargetPath("ArrowCursor.png"));
    public bool HasArrowFarCursor => File.Exists(GetCursorTargetPath("ArrowFarCursor.png"));
    public bool HasIBeamCursor => File.Exists(GetCursorTargetPath("IBeamCursor.png"));

    private void UpdateCursorPathAndPreview(string fileName, string path)
    {
        // an empty slot means Roblox's own cursor once the set is applied, so preview that.
        // a custom file that fails to load stays blank, so a broken cursor isn't hidden.
        var image = File.Exists(path) ? LoadImageSafely(path) : LoadDefaultCursor(fileName);

        if (fileName == "MouseLockedCursor.png") { ShiftlockCursorSelectedPath = path; ShiftlockCursorPreview = image; OnPropertyChanged(nameof(ShiftlockCursorPreview)); }
        else if (fileName == "ArrowCursor.png") { ArrowCursorSelectedPath = path; ArrowCursorPreview = image; OnPropertyChanged(nameof(ArrowCursorPreview)); }
        else if (fileName == "ArrowFarCursor.png") { ArrowFarCursorSelectedPath = path; ArrowFarCursorPreview = image; OnPropertyChanged(nameof(ArrowFarCursorPreview)); }
        else if (fileName == "IBeamCursor.png") { IBeamCursorSelectedPath = path; IBeamCursorPreview = image; OnPropertyChanged(nameof(IBeamCursorPreview)); }
        else
        {
            image?.Dispose();
        }
    }

    private void LoadCursorPathsForSelectedSet()
    {
        string baseDir = SelectedCustomCursorSet?.FolderPath ?? "";
        string kbDir = string.IsNullOrEmpty(baseDir) ? "" : Path.Combine(baseDir, "Cursors", "KeyboardMouse");
        UpdateCursorPathAndPreview("MouseLockedCursor.png", string.IsNullOrEmpty(baseDir) ? "" : Path.Combine(baseDir, "MouseLockedCursor.png"));
        UpdateCursorPathAndPreview("ArrowCursor.png", string.IsNullOrEmpty(kbDir) ? "" : Path.Combine(kbDir, "ArrowCursor.png"));
        UpdateCursorPathAndPreview("ArrowFarCursor.png", string.IsNullOrEmpty(kbDir) ? "" : Path.Combine(kbDir, "ArrowFarCursor.png"));
        UpdateCursorPathAndPreview("IBeamCursor.png", string.IsNullOrEmpty(kbDir) ? "" : Path.Combine(kbDir, "IBeamCursor.png"));
    }

    private static Bitmap? LoadDefaultCursor(string fileName)
    {
        try
        {
            using var stream = Resource.GetStream($"Mods/Cursor/Default/{fileName}");
            return new Bitmap(stream);
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"No default preview for {fileName}: {ex.Message}");
            return null;
        }
    }

    private static Bitmap? LoadImageSafely(string path)
    {
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;

        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
            return new Bitmap(stream);
        }
        catch (Exception)
        {
            return null;
        }
    }

    public string ShiftlockCursorSelectedPath { get; set; } = "";
    public string ArrowCursorSelectedPath { get; set; } = "";
    public string ArrowFarCursorSelectedPath { get; set; } = "";
    public string IBeamCursorSelectedPath { get; set; } = "";

    public IImage? ShiftlockCursorPreview { get; set; }
    public IImage? ArrowCursorPreview { get; set; }
    public IImage? ArrowFarCursorPreview { get; set; }
    public IImage? IBeamCursorPreview { get; set; }
    #endregion
}

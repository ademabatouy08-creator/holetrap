// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows.Input;

using Froststrap.Clients.Contracts;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed record StretchPreset(string Label, string Resolution);
internal sealed record StretchFilterOption(string Label, string Value);

internal sealed class LinuxSettingsViewModel : NotifyPropertyChangedViewModel
{
    private int _screenWidth = 1920;
    private int _screenHeight = 1080;

    private static ISettingsSync? Settings => App.Clients.Player.SettingsSync;

    public static bool SoberEnabled => Settings?.Loaded == true;

    public LinuxSettingsViewModel()
    {
        StudioEnvEntries = [];
        foreach (var kv in App.Settings.Prop.StudioEnvironmentVariables)
            StudioEnvEntries.Add(new EnvEntry(kv.Key, kv.Value, RemoveEnvEntry));

        AddStudioEnvCommand = new RelayCommand(() =>
        {
            var newEntry = new EnvEntry("", "", RemoveEnvEntry);
            StudioEnvEntries.Add(newEntry);
            OnPropertyChanged(nameof(HasStudioEnvEntries));
        });

        OpenWineCfgCommand = new RelayCommand(OpenWineCfg);
        ApplyStretchPresetCommand = new RelayCommand<string>(ApplyStretchPreset);
        FillStretchPresets(StretchPresets);

        OnPropertyChanged(nameof(IsWineAvailable));
    }

    public static bool SoberAllowGamepadPermission
    {
        get => Settings?.GetPreset("AllowGamepadPermission") == "true";
        set => Settings?.SetPreset("AllowGamepadPermission", value);
    }

    public static bool SoberEnableGamemode
    {
        get => Settings?.GetPreset("EnableGamemode") == "true";
        set => Settings?.SetPreset("EnableGamemode", value);
    }

    public static bool SoberEnableHiDpi
    {
        get => Settings?.GetPreset("EnableHiDpi") == "true";
        set => Settings?.SetPreset("EnableHiDpi", value);
    }

    public static bool SoberTouchMode
    {
        get => Settings?.GetPreset("TouchMode") == "on";
        set => Settings?.SetPreset("TouchMode", value ? "on" : "off");
    }

    public static bool SoberUseConsoleExperience
    {
        get => Settings?.GetPreset("UseConsoleExperience") == "true";
        set => Settings?.SetPreset("UseConsoleExperience", value);
    }

    public static bool SoberUseOpengl
    {
        get => Settings?.GetPreset("UseOpengl") == "true";
        set => Settings?.SetPreset("UseOpengl", value);
    }

    private string _customStretchResolution = App.Settings.Prop.CustomStretchResolution;

    public bool CustomStretchEnabled
    {
        get => App.Settings.Prop.CustomStretchEnabled;
        set
        {
            App.Settings.Prop.CustomStretchEnabled = value;
            App.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentStretchInfo));
        }
    }

    public string CustomStretchResolution
    {
        get => _customStretchResolution;
        set
        {
            string text = value ?? string.Empty;
            if (_customStretchResolution == text)
                return;

            // Keep the raw text while the user is typing (so the TextBox is not
            // rewritten on every keystroke), but only persist complete, valid
            // resolutions to disk. This prevents partial input such as "1440x10"
            // from overwriting the saved value.
            _customStretchResolution = text;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentStretchInfo));

            if (TryParseResolution(text, out int width, out int height))
            {
                string canonical = $"{width}x{height}";
                if (!string.Equals(App.Settings.Prop.CustomStretchResolution, canonical, StringComparison.Ordinal))
                {
                    App.Settings.Prop.CustomStretchResolution = canonical;
                    App.Settings.Save();
                }
            }
        }
    }

    /// <summary>Called when the resolution box loses focus: normalise/revert the draft.</summary>
    public void CommitCustomStretchResolution()
    {
        string saved = App.Settings.Prop.CustomStretchResolution;
        if (TryParseResolution(_customStretchResolution, out int width, out int height))
        {
            string canonical = $"{width}x{height}";
            if (!string.Equals(saved, canonical, StringComparison.Ordinal))
            {
                App.Settings.Prop.CustomStretchResolution = canonical;
                App.Settings.Save();
            }
            if (_customStretchResolution != canonical)
            {
                _customStretchResolution = canonical;
                OnPropertyChanged(nameof(CustomStretchResolution));
            }
        }
        else
        {
            // Revert invalid partial input to the last saved valid value.
            _customStretchResolution = saved;
            OnPropertyChanged(nameof(CustomStretchResolution));
        }
        OnPropertyChanged(nameof(CurrentStretchInfo));
    }

    public ObservableCollection<StretchPreset> StretchPresets { get; } = [];

    public ObservableCollection<StretchFilterOption> StretchFilters { get; } =
    [
        new("FSR (net, recommandé)", "fsr"),
        new("NIS (net, NVIDIA)", "nis"),
        new("Linear (lisse)", "linear"),
        new("Nearest (pixelisé)", "nearest"),
        new("Pixel", "pixel"),
    ];

    public string CustomStretchFilter
    {
        get => App.Settings.Prop.CustomStretchFilter;
        set
        {
            string v = (value ?? "fsr").Trim().ToLowerInvariant();
            if (App.Settings.Prop.CustomStretchFilter == v)
                return;
            App.Settings.Prop.CustomStretchFilter = v;
            App.Settings.Save();
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentStretchInfo));
        }
    }

    public IRelayCommand<string> ApplyStretchPresetCommand { get; }

    public string CurrentStretchInfo
    {
        get
        {
            if (!TryParseResolution(CustomStretchResolution, out int width, out int height))
                return Strings.Menu_LinuxSettings_CustomStretch_Invalid;

            int divisor = Gcd(width, height);
            string aspect = $"{width / divisor}:{height / divisor}";
            double screenAspect = _screenHeight > 0 ? (double)_screenWidth / _screenHeight : 16.0 / 9.0;
            double stretch = screenAspect / ((double)width / height);
            string value = string.Format(
                CultureInfo.CurrentCulture,
                Strings.Menu_LinuxSettings_CustomStretch_Aspect,
                aspect,
                stretch.ToString("0.00", CultureInfo.CurrentCulture));
            value += $"  • filtre: {App.Settings.Prop.CustomStretchFilter}";
            if (Math.Abs(stretch - 1.0) < 0.03)
                value += "  ⚠ " + Strings.Menu_LinuxSettings_CustomStretch_NoStretch;
            return value;
        }
    }

    private void ApplyStretchPreset(string? resolution)
    {
        if (!TryParseResolution(resolution, out int width, out int height))
            return;

        string canonical = $"{width}x{height}";
        _customStretchResolution = canonical;
        App.Settings.Prop.CustomStretchResolution = canonical;
        App.Settings.Save();
        OnPropertyChanged(nameof(CustomStretchResolution));
        OnPropertyChanged(nameof(CurrentStretchInfo));
    }

    private void FillStretchPresets(ObservableCollection<StretchPreset> presets)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var screen = desktop.MainWindow?.Screens.Primary ?? desktop.MainWindow?.Screens.All.FirstOrDefault();
            if (screen is not null && screen.Bounds.Width > 0 && screen.Bounds.Height > 0)
            {
                _screenWidth = screen.Bounds.Width;
                _screenHeight = screen.Bounds.Height;
            }
        }

        int screenHeight = _screenHeight;
        var seenValues = new HashSet<string>(StringComparer.Ordinal);
        var seenAspects = new HashSet<string>(StringComparer.Ordinal);

        void Add(string label, int width, int height)
        {
            if (width < 320 || height < 240 || width > 7680 || height > 4320)
                return;
            width -= width % 2;
            height -= height % 2;
            string value = $"{width}x{height}";
            if (!seenValues.Add(value))
                return;
            int d = Gcd(width, height);
            string aspect = $"{width / d}:{height / d}";
            // One preset per aspect ratio, so each one gives a visibly different stretch.
            if (!seenAspects.Add(aspect))
                return;
            presets.Add(new StretchPreset($"{value} · {label}", value));
        }

        // One preset per aspect ratio, so each one gives a visibly different stretch.
        Add("4:3", screenHeight * 4 / 3, screenHeight);
        Add("5:4", screenHeight * 5 / 4, screenHeight);
        Add("16:10", screenHeight * 16 / 10, screenHeight);
        Add("3:2", screenHeight * 3 / 2, screenHeight);
        Add("1:1", screenHeight, screenHeight);
        Add("4:3", 1280, 960);
        Add("5:4", 1280, 1024);
        Add("1:1", 1080, 1080);
    }

    private static bool TryParseResolution(string? text, out int width, out int height)
    {
        width = 0;
        height = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        string[] parts = text.ToLowerInvariant().Replace('×', 'x').Split('x');
        if (parts.Length != 2)
            return false;

        if (!int.TryParse(parts[0].Trim(), out width) || !int.TryParse(parts[1].Trim(), out height))
            return false;

        return width is >= 160 and <= 7680 && height is >= 160 and <= 7680;
    }

    private static int Gcd(int a, int b)
    {
        while (b != 0)
            (a, b) = (b, a % b);
        return a == 0 ? 1 : a;
    }

    public ICommand OpenWineCfgCommand { get; }

    private void OpenWineCfg()
    {
        string baseWineDir = Path.Combine(Paths.Base, "Wine");
        var wineMgr = new WineManager(baseWineDir);

        string wineBinary = Path.Combine(baseWineDir, "kombucha", "bin", "wine");
        if (!File.Exists(wineBinary))
        {
            _ = Frontend.ShowMessageBox(Strings.Menu_LinuxSettings_WineBinaryNotFound, MessageBoxImage.Error);
            return;
        }

        string winePrefix = wineMgr.PrefixDir;
        var psi = new ProcessStartInfo
        {
            FileName = wineBinary,
            Arguments = "winecfg",
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.EnvironmentVariables["WINEPREFIX"] = winePrefix;
        psi.EnvironmentVariables["WINEDLLOVERRIDES"] = "winemenubuilder.exe=d";

        try
        {
            Process.Start(psi);
        }
        catch (Exception ex)
        {
            _ = Frontend.ShowMessageBox(string.Format(CultureInfo.InvariantCulture, Strings.Menu_LinuxSettings_FailedToStartWineCfg, ex.Message), MessageBoxImage.Error);
        }
    }

    public static bool IsWineAvailable
    {
        get
        {
            if (App.Clients.Studio.RuntimeEnvironment is null) return false;
            string baseWineDir = Clients.Launchers.WineLauncher.WineRoot;
            string wineBinary = Clients.Launchers.WineLauncher.WineExecutable;
            if (!File.Exists(wineBinary)) return false;

            var wineMgr = new WineManager(baseWineDir);
            string winePrefix = wineMgr.PrefixDir;
            return Directory.Exists(winePrefix);
        }
    }

    public IEnumerable<StudioRenderer> StudioRendererOptions { get; } = Enum.GetValues<StudioRenderer>();

    public static StudioRenderer SelectedStudioRenderer
    {
        get => App.Settings.Prop.StudioRenderer;
        set => App.Settings.Prop.StudioRenderer = value;
    }

    public static bool StudioGameMode
    {
        get => App.Settings.Prop.StudioGameMode;
        set => App.Settings.Prop.StudioGameMode = value;
    }

    public static bool StudioDebug
    {
        get => App.Settings.Prop.StudioDebug;
        set => App.Settings.Prop.StudioDebug = value;
    }

    public bool VirtualDesktopEnabled
    {
        get => !string.IsNullOrEmpty(App.Settings.Prop.StudioVirtualDesktop);
        set
        {
            if (!value)
                VirtualDesktopResolution = "";
            else if (string.IsNullOrEmpty(VirtualDesktopResolution))
                VirtualDesktopResolution = "1920x1080";
            OnPropertyChanged(nameof(VirtualDesktopEnabled));
            OnPropertyChanged(nameof(VirtualDesktopResolution));
        }
    }

    public static string VirtualDesktopResolution
    {
        get => App.Settings.Prop.StudioVirtualDesktop ?? string.Empty;
        set => App.Settings.Prop.StudioVirtualDesktop = value;
    }

    public static string StudioLauncher
    {
        get => App.Settings.Prop.StudioLauncher ?? string.Empty;
        set => App.Settings.Prop.StudioLauncher = value;
    }

    public static bool EnableWebView2
    {
        get => App.Settings.Prop.EnableWebView2;
        set => App.Settings.Prop.EnableWebView2 = value;
    }

    public ObservableCollection<EnvEntry> StudioEnvEntries { get; set; }

    public bool HasStudioEnvEntries => StudioEnvEntries.Count > 0;
    public ICommand AddStudioEnvCommand { get; }

    internal sealed class EnvEntry : NotifyPropertyChangedViewModel
    {
        private string _key;
        private string _value;
        private string _originalKey;
        private readonly Action<EnvEntry> _removeAction;

        public string Key
        {
            get => _key;
            set
            {
                if (_key == value) return;
                var oldKey = _key;
                _key = value;
                OnPropertyChanged();
                UpdateDictionary(oldKey);
            }
        }

        public string Value
        {
            get => _value;
            set
            {
                if (_value == value) return;
                _value = value;
                OnPropertyChanged();
                UpdateDictionary(_key);
            }
        }

        public ICommand RemoveCommand { get; }

        public EnvEntry(string key, string value, Action<EnvEntry> removeAction)
        {
            _key = key;
            _originalKey = key;
            _value = value;
            _removeAction = removeAction;
            RemoveCommand = new RelayCommand(() => _removeAction(this));
        }

        private void UpdateDictionary(string currentKey)
        {
            var dict = App.Settings.Prop.StudioEnvironmentVariables;

            if (!string.IsNullOrEmpty(_originalKey) && _originalKey != currentKey)
                dict.Remove(_originalKey);

            if (!string.IsNullOrWhiteSpace(currentKey))
                dict[currentKey] = Value;
            else
                dict.Remove(currentKey);

            _originalKey = currentKey;
            App.Settings.Save();
        }
    }

    private void RemoveEnvEntry(EnvEntry entry)
    {
        App.Settings.Prop.StudioEnvironmentVariables.Remove(entry.Key);
        StudioEnvEntries.Remove(entry);
        OnPropertyChanged(nameof(HasStudioEnvEntries));
    }
}

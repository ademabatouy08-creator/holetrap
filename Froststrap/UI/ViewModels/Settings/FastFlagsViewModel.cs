// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.Enums.FlagPresets;
using Froststrap.FastFlags;
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace Froststrap.UI.ViewModels.Settings
{
    internal interface IFastFlagsService
    {
        string? GetPreset(string key);
        void SetPreset(string key, string? value);
        object? GetPresetEnum(IReadOnlyDictionary<object, string> enumMap, string key, string defaultValue);
        void SetPresetEnum(string key, string value, string defaultValue);
        IReadOnlyDictionary<string, object> GetAllPresets();
        void SetAllPresets(IReadOnlyDictionary<string, object> presets);
    }

    internal interface ISettingsService
    {
        bool UseFastFlagManager { get; set; }
    }

    internal interface IDialogService
    {
        Task OpenFastFlagEditorAsync();
    }

    internal class FastFlagsViewModel : NotifyPropertyChangedViewModel
    {
        private readonly IFastFlagsService _flagsService;
        private readonly ISettingsService _settingsService;
        private readonly IDialogService _dialogService;

        public FastFlagsViewModel(
            IFastFlagsService flagsService,
            ISettingsService settingsService,
            IDialogService dialogService)
        {
            _flagsService = flagsService ?? throw new ArgumentNullException(nameof(flagsService));
            _settingsService = settingsService ?? throw new ArgumentNullException(nameof(settingsService));
            _dialogService = dialogService ?? throw new ArgumentNullException(nameof(dialogService));
            InitializeCatalog();
        }

        private Dictionary<string, object>? _preResetFlags;
        public event EventHandler? RequestPageReloadEvent;

        public FastFlagsViewModel()
            : this(
                new DefaultFastFlagsService(),
                new DefaultSettingsService(),
                new DefaultDialogService())
        {
        }

        // ── Masterstrap flag catalogue (all premium flags unlocked for free) ──
        public static IReadOnlyList<string> CatalogCategories => MasterFlagCatalog.Categories;
        public IReadOnlyList<string> CatalogCategoryOptions => MasterFlagCatalog.Categories;

        public ObservableCollection<CatalogFlagItem> CatalogFlags { get; } = [];
        public ObservableCollection<CatalogFlagItem> FilteredCatalogFlags { get; } = [];

        private void InitializeCatalog()
        {
            CatalogFlags.Clear();
            foreach (var def in MasterFlagCatalog.All)
                CatalogFlags.Add(new CatalogFlagItem(def));
            RefreshCatalogFilter();
        }

        private string _selectedCatalogCategory = MasterFlagCatalog.AllCategory;
        public string SelectedCatalogCategory
        {
            get => _selectedCatalogCategory;
            set
            {
                if (_selectedCatalogCategory == value)
                    return;
                _selectedCatalogCategory = string.IsNullOrEmpty(value) ? MasterFlagCatalog.AllCategory : value;
                OnPropertyChanged();
                RefreshCatalogFilter();
            }
        }

        private string _catalogSearch = string.Empty;
        public string CatalogSearch
        {
            get => _catalogSearch;
            set
            {
                if (_catalogSearch == value)
                    return;
                _catalogSearch = value ?? string.Empty;
                OnPropertyChanged();
                RefreshCatalogFilter();
            }
        }

        public string CatalogSummary =>
            $"{FilteredCatalogFlags.Count} / {CatalogFlags.Count} flags · {CatalogFlags.Count(f => f.IsPremium)} premium flags unlocked for free";

        public IRelayCommand<string>? _selectCatalogCategoryCommand;
        public IRelayCommand<string> SelectCatalogCategoryCommand =>
            _selectCatalogCategoryCommand ??= new RelayCommand<string>(category =>
            {
                if (!string.IsNullOrEmpty(category))
                    SelectedCatalogCategory = category;
            });

        public void RefreshCatalogFilter()
        {
            IEnumerable<CatalogFlagItem> items = CatalogFlags;

            if (!string.Equals(SelectedCatalogCategory, MasterFlagCatalog.AllCategory, StringComparison.OrdinalIgnoreCase))
                items = items.Where(x => string.Equals(x.Category, SelectedCatalogCategory, StringComparison.OrdinalIgnoreCase));

            if (!string.IsNullOrWhiteSpace(CatalogSearch))
            {
                string query = CatalogSearch.Trim();
                items = items.Where(x =>
                    x.Key.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || x.Description.Contains(query, StringComparison.OrdinalIgnoreCase)
                    || x.Category.Contains(query, StringComparison.OrdinalIgnoreCase));
            }

            FilteredCatalogFlags.Clear();
            foreach (var item in items)
                FilteredCatalogFlags.Add(item);

            OnPropertyChanged(nameof(CatalogSummary));
        }

        public void RefreshCatalogItems()
        {
            foreach (var item in CatalogFlags)
                item.Refresh();
            RefreshCatalogFilter();
        }

        public ICommand OpenFastFlagEditorCommand => new AsyncRelayCommand(async () =>
        {
            App.Logger.Info("OpenFastFlagEditorCommand executed");
            await _dialogService.OpenFastFlagEditorAsync();
            App.Logger.Info("OpenFastFlagEditorCommand completed");
        });

        private IRelayCommand<string>? _applyGraphicsPresetCommand;
        public IRelayCommand<string> ApplyGraphicsPresetCommand =>
            _applyGraphicsPresetCommand ??= new RelayCommand<string>(ApplyGraphicsPreset);

        private void ApplyGraphicsPreset(string? id)
        {
            var preset = global::Froststrap.FastFlags.SoberGraphicsPresets.All.FirstOrDefault(p =>
                string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
            if (preset is null)
                return;

            global::Froststrap.FastFlags.SoberGraphicsPresets.Apply(preset);
            RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            RefreshCatalogItems();
            OnPropertyChanged(string.Empty);
            OnPropertyChanged(nameof(SelectedMSAALevel));
            OnPropertyChanged(nameof(SelectedRenderingMode));
            OnPropertyChanged(nameof(SelectedRenderingModeItem));
            OnPropertyChanged(nameof(SelectedQualityLevel));
            OnPropertyChanged(nameof(SelectedTextureQuality));
        }

        public bool RemoveGrass
        {
            get =>
            _flagsService.GetPreset("Rendering.RemoveGrass1") == "0" &&
            _flagsService.GetPreset("Rendering.RemoveGrass2") == "0" &&
            _flagsService.GetPreset("Rendering.RemoveGrass3") == "0";
            set
            {
                _flagsService.SetPreset("Rendering.RemoveGrass1", value ? "0" : null);
                _flagsService.SetPreset("Rendering.RemoveGrass2", value ? "0" : null);
                _flagsService.SetPreset("Rendering.RemoveGrass3", value ? "0" : null);
                OnPropertyChanged();
            }
        }

        public bool LowPolyMeshesEnabled
        {
            get => _flagsService.GetPreset("Rendering.LowPolyMeshes1") != null;
            set
            {
                if (value)
                {
                    LowPolyMeshesLevel = 5;
                }
                else
                {
                    _flagsService.SetPreset("Rendering.LowPolyMeshes1", null);
                    _flagsService.SetPreset("Rendering.LowPolyMeshes2", null);
                    _flagsService.SetPreset("Rendering.LowPolyMeshes3", null);
                    _flagsService.SetPreset("Rendering.LowPolyMeshes4", null);
                }
                OnPropertyChanged();
            }
        }

        public int LowPolyMeshesLevel
        {
            get
            {
                if (int.TryParse(_flagsService.GetPreset("Rendering.LowPolyMeshes1"), out var storedValue))
                {
                    return (storedValue * 9) / 2000;
                }
                return 0;
            }
            set
            {
                int clamped = Math.Clamp(value, 0, 9);

                int[] baseValues = [2000, 1500, 1000, 500];
                int[] levels = new int[4];

                for (int i = 0; i < 4; i++)
                {
                    levels[i] = (baseValues[i] * clamped) / 9;
                }

                _flagsService.SetPreset("Rendering.LowPolyMeshes1", levels[0].ToString(CultureInfo.InvariantCulture));
                _flagsService.SetPreset("Rendering.LowPolyMeshes2", levels[1].ToString(CultureInfo.InvariantCulture));
                _flagsService.SetPreset("Rendering.LowPolyMeshes3", levels[2].ToString(CultureInfo.InvariantCulture));
                _flagsService.SetPreset("Rendering.LowPolyMeshes4", levels[3].ToString(CultureInfo.InvariantCulture));

                OnPropertyChanged();
                OnPropertyChanged(nameof(LowPolyMeshesEnabled));
            }
        }

        public bool PauseVoxelizer
        {
            get => _flagsService.GetPreset("Rendering.PauseVoxerlizer") == "True";
            set
            {
                _flagsService.SetPreset("Rendering.PauseVoxerlizer", value ? "True" : null);
                OnPropertyChanged();
            }
        }

        public bool GraySky
        {
            get => _flagsService.GetPreset("Graphic.GraySky") == "True";
            set
            {
                _flagsService.SetPreset("Graphic.GraySky", value ? "True" : null);
                OnPropertyChanged();
            }
        }

        public bool UseFastFlagManager
        {
            get => _settingsService.UseFastFlagManager;
            set
            {
                _settingsService.UseFastFlagManager = value;
                OnPropertyChanged();
            }
        }

        public static IReadOnlyDictionary<MSAAMode, string?> MSAALevels => FastFlagManager.MSAAModes;

        public MSAAMode SelectedMSAALevel
        {
            get => MSAALevels.FirstOrDefault(x => x.Value == _flagsService.GetPreset("Rendering.MSAA1")).Key;
            set
            {
                _flagsService.SetPreset("Rendering.MSAA1", MSAALevels[value]);
                OnPropertyChanged();
            }
        }

        public static IReadOnlyDictionary<RenderingMode, string> RenderingModes => FastFlagManager.RenderingModes;

        public RenderingMode SelectedRenderingMode
        {
            get => App.FastFlags?.GetPresetEnum(RenderingModes, "Rendering.Mode", "True") ?? RenderingMode.Default;
            set
            {
                string target = RenderingModes[value];
                _flagsService.SetPresetEnum("Rendering.Mode", target, "True");

                bool disableD3D11 = value == RenderingMode.Vulkan || value == RenderingMode.OpenGL;
                _flagsService.SetPreset("Rendering.Mode.DisableD3D11", disableD3D11 ? "True" : null);

                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedRenderingModeItem));
            }
        }

        protected override string[] LocalizedProperties => [nameof(RenderingModeOptions), nameof(SelectedRenderingModeItem)];

        public static IEnumerable<KeyValuePair<RenderingMode, string>> RenderingModeOptions
        {
            get
            {
                foreach (RenderingMode mode in Enum.GetValues<RenderingMode>())
                {
                    if (mode == RenderingMode.Direct3D && !GlobalViewModel.IsMacOS)
                        continue;

                    string display = mode switch
                    {
                        RenderingMode.Default when GlobalViewModel.IsMacOS => Strings.Enums_RenderingMode_DefaultMetal,
                        RenderingMode.Default => Strings.Enums_RenderingMode_DefaultDirect,
                        RenderingMode.Direct3D => Strings.Enums_FlagPresets_RenderingMode_Direct3D,
                        _ => mode.ToString()
                    };
                    yield return new KeyValuePair<RenderingMode, string>(mode, display);
                }
            }
        }

        public KeyValuePair<RenderingMode, string>? SelectedRenderingModeItem
        {
            get
            {
                var match = RenderingModeOptions.FirstOrDefault(x => x.Key == SelectedRenderingMode);
                if (match.Equals(default(KeyValuePair<RenderingMode, string>)))
                    return RenderingModeOptions.FirstOrDefault();
                return match;
            }
            set
            {
                if (value.HasValue)
                {
                    SelectedRenderingMode = value.Value.Key;
                }
                OnPropertyChanged();
            }
        }

        public bool FixDisplayScaling
        {
            get => _flagsService.GetPreset("Rendering.DisableScaling") == "True";
            set
            {
                _flagsService.SetPreset("Rendering.DisableScaling", value ? "True" : null);
                OnPropertyChanged();
            }
        }

        public static IReadOnlyDictionary<QualityLevel, string?> QualityLevels => FastFlagManager.QualityLevels;

        public QualityLevel SelectedQualityLevel
        {
            get => FastFlagManager.QualityLevels.FirstOrDefault(x => x.Value == _flagsService.GetPreset("Rendering.FrmQuality")).Key;
            set
            {
                if (value == QualityLevel.Disabled)
                {
                    _flagsService.SetPreset("Rendering.FrmQuality", null);
                }
                else
                {
                    _flagsService.SetPreset("Rendering.FrmQuality", FastFlagManager.QualityLevels[value]);
                }
                OnPropertyChanged();
            }
        }

        public static IReadOnlyDictionary<TextureQuality, string?> TextureQualities => FastFlagManager.TextureQualityLevels;

        public TextureQuality SelectedTextureQuality
        {
            get => TextureQualities.FirstOrDefault(x => x.Value == _flagsService.GetPreset("Rendering.TextureQuality.Level")).Key;
            set
            {
                if (value == TextureQuality.Default)
                {
                    _flagsService.SetPreset("Rendering.TextureQuality", null);
                }
                else
                {
                    _flagsService.SetPreset("Rendering.TextureQuality.OverrideEnabled", "True");
                    _flagsService.SetPreset("Rendering.TextureQuality.Level", TextureQualities[value]);
                }
            }
        }

        public bool ResetConfiguration
        {
            get => _preResetFlags is not null;
            set
            {
                if (value)
                {
                    _preResetFlags = new(_flagsService.GetAllPresets());
                    _flagsService.SetAllPresets(new Dictionary<string, object>());
                }
                else
                {
                    if (_preResetFlags != null)
                    {
                        _flagsService.SetAllPresets(_preResetFlags);
                        _preResetFlags = null;
                    }
                }

                RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
                RefreshCatalogItems();
                OnPropertyChanged();
            }
        }
    }

    internal sealed class CatalogFlagItem : NotifyPropertyChangedViewModel
    {
        private readonly MasterFlagDefinition _definition;

        public CatalogFlagItem(MasterFlagDefinition definition)
        {
            _definition = definition;
        }

        public string Key => _definition.Key;
        public string Category => _definition.Category;
        public string Description => _definition.Description;
        public string DefaultValue => _definition.DefaultValue;
        public bool WasPremium => _definition.WasPremium;
        public bool IsPremium => _definition.WasPremium;
        public string Badge => _definition.WasPremium ? "PREMIUM · FREE" : "FREE";

        public bool IsActive
        {
            get => App.FastFlags?.GetValue(Key) is not null;
            set
            {
                if (App.FastFlags is null)
                    return;

                if (value)
                    App.FastFlags.SetValue(Key, Value);
                else
                    App.FastFlags.SetValue(Key, null);

                App.FastFlags.Save();
                OnPropertyChanged();
                OnPropertyChanged(nameof(Value));
            }
        }

        public string Value
        {
            get => App.FastFlags?.GetValue(Key) ?? DefaultValue;
            set
            {
                if (App.FastFlags is null)
                    return;

                string normalized = (value ?? string.Empty).Trim();
                if (normalized.Length == 0)
                    normalized = DefaultValue;

                App.FastFlags.SetValue(Key, normalized);
                App.FastFlags.Save();
                OnPropertyChanged();
                OnPropertyChanged(nameof(IsActive));
            }
        }

        public void Refresh()
        {
            OnPropertyChanged(nameof(IsActive));
            OnPropertyChanged(nameof(Value));
        }
    }

    internal sealed class DefaultFastFlagsService : IFastFlagsService
    {
        public string? GetPreset(string key) => App.FastFlags?.GetPreset(key);

        public void SetPreset(string key, string? value) => App.FastFlags?.SetPreset(key, value);

        public object? GetPresetEnum(IReadOnlyDictionary<object, string> enumMap, string key, string defaultValue)
        {
            return App.FastFlags?.GetPreset(key);
        }

        public void SetPresetEnum(string prefix, string target, string value)
            => App.FastFlags?.SetPresetEnum(prefix, target, value);

        public IReadOnlyDictionary<string, object> GetAllPresets() => App.FastFlags?.Prop ?? [];

        public void SetAllPresets(IReadOnlyDictionary<string, object> presets)
        {
            if (App.FastFlags != null)
            {
                App.FastFlags.Prop.Clear();
                foreach (var kvp in presets)
                {
                    App.FastFlags.Prop[kvp.Key] = kvp.Value;
                }
            }
        }
    }

    internal sealed class DefaultSettingsService : ISettingsService
    {
        public bool UseFastFlagManager
        {
            get => App.Settings.Prop.UseFastFlagManager;
            set => App.Settings.Prop.UseFastFlagManager = value;
        }
    }

    internal sealed class DefaultDialogService : IDialogService
    {
        public Task OpenFastFlagEditorAsync()
        {
            return Task.CompletedTask;
        }
    }
}

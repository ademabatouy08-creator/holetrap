// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.Enums.FlagPresets;
using System.Windows.Input;

namespace Froststrap.UI.ViewModels.Settings
{
    internal sealed class PerformanceViewModel : FastFlagsViewModel
    {
        public PerformanceViewModel(IDialogService dialogService)
            : base(new DefaultFastFlagsService(), new DefaultSettingsService(), dialogService)
        {
        }

        private string _customFlagName = string.Empty;
        public string CustomFlagName
        {
            get => _customFlagName;
            set
            {
                if (_customFlagName != value)
                {
                    _customFlagName = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _customFlagValue = "True";
        public string CustomFlagValue
        {
            get => _customFlagValue;
            set
            {
                if (_customFlagValue != value)
                {
                    _customFlagValue = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _flagStatus = string.Empty;
        public string FlagStatus
        {
            get => _flagStatus;
            set
            {
                if (_flagStatus != value)
                {
                    _flagStatus = value;
                    OnPropertyChanged();
                }
            }
        }

        private IRelayCommand? _applyMaxPerformanceCommand;
        public IRelayCommand ApplyMaxPerformanceCommand =>
            _applyMaxPerformanceCommand ??= new RelayCommand(ApplyMaxPerformance);

        private IRelayCommand? _resetPerformanceCommand;
        public IRelayCommand ResetPerformanceCommand =>
            _resetPerformanceCommand ??= new RelayCommand(ResetPerformance);

        private IRelayCommand? _addCustomFlagCommand;
        public IRelayCommand AddCustomFlagCommand =>
            _addCustomFlagCommand ??= new RelayCommand(AddCustomFlag);

        public static bool DisableAnimations
        {
            get => App.Settings.Prop.DisableAnimations;
            set
            {
                App.Settings.Prop.DisableAnimations = value;
                App.Settings.Save();
                if (value)
                    App.ApplyAnimationSettings();
                else
                    App.RemoveAnimationSettings();
            }
        }

        public static bool EnableBetterMatchmaking
        {
            get => App.Settings.Prop.EnableBetterMatchmaking;
            set => App.Settings.Prop.EnableBetterMatchmaking = value;
        }

        public static bool AutoCloseCrashHandler
        {
            get => App.Settings.Prop.AutoCloseCrashHandler;
            set => App.Settings.Prop.AutoCloseCrashHandler = value;
        }

        public static bool EnableRobloxBackgroundApp
        {
            get => App.Settings.Prop.EnableRobloxBackgroundApp;
            set => App.Settings.Prop.EnableRobloxBackgroundApp = value;
        }

        public bool RemoveAllTextures
        {
            get => _flagsServiceForPerformance.GetPreset("Rendering.TextureQuality.OverrideEnabled") == "True"
                && _flagsServiceForPerformance.GetPreset("Rendering.TextureQuality.Level") == "0";
            set
            {
                if (value)
                {
                    _flagsServiceForPerformance.SetPreset("Rendering.TextureQuality.OverrideEnabled", "True");
                    _flagsServiceForPerformance.SetPreset("Rendering.TextureQuality.Level", "0");
                }
                else
                {
                    _flagsServiceForPerformance.SetPreset("Rendering.TextureQuality.OverrideEnabled", null);
                    _flagsServiceForPerformance.SetPreset("Rendering.TextureQuality.Level", null);
                }
                App.FastFlags?.Save();
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedTextureQuality));
            }
        }

        public bool LowQualityModels
        {
            get => LowPolyMeshesEnabled && LowPolyMeshesLevel == 0;
            set
            {
                if (value)
                {
                    LowPolyMeshesEnabled = true;
                    LowPolyMeshesLevel = 0;
                }
                else
                {
                    LowPolyMeshesEnabled = false;
                }
                App.FastFlags?.Save();
                OnPropertyChanged();
            }
        }

        private void ApplyMaxPerformance()
        {
            // Dirty Roblox (Potato mode) plus every performance toggle we have.
            Froststrap.FastFlags.SoberGraphicsPresets.Apply(Froststrap.FastFlags.SoberGraphicsPresets.DirtyRoblox);

            RemoveGrass = true;
            PauseVoxelizer = true;
            GraySky = true;
            LowPolyMeshesEnabled = true;
            LowPolyMeshesLevel = 0;
            FixDisplayScaling = true;
            SelectedMSAALevel = MSAAMode.Default;
            SelectedQualityLevel = QualityLevel.Level1;
            SelectedTextureQuality = TextureQuality.Lowest;

            App.FastFlags?.Save();
            RefreshAll();
            FlagStatus = Strings.Menu_Performance_MaxPerformance_Applied;
        }

        private void ResetPerformance()
        {
            _flagsServiceForPerformance.SetAllPresets(new Dictionary<string, object>());
            App.FastFlags?.Save();
            RefreshAll();
            FlagStatus = Strings.Menu_Performance_Reset_Applied;
        }

        private IFastFlagsService _flagsServiceForPerformance =>
            new DefaultFastFlagsService();

        private void AddCustomFlag()
        {
            string name = CustomFlagName.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                FlagStatus = Strings.Menu_Performance_FlagName_Required;
                return;
            }

            string value = CustomFlagValue.Trim();
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
                value = "True";
            else if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
                value = "False";

            if (App.FastFlags is null)
                return;

            App.FastFlags.SetValue(name, value);
            App.FastFlags.Save();

            FlagStatus = string.Format(Strings.Menu_Performance_FlagAdded, name, value);
            CustomFlagName = string.Empty;
        }

        private void RefreshAll()
        {
            OnPropertyChanged(string.Empty);
            OnPropertyChanged(nameof(SelectedMSAALevel));
            OnPropertyChanged(nameof(SelectedRenderingMode));
            OnPropertyChanged(nameof(SelectedRenderingModeItem));
            OnPropertyChanged(nameof(SelectedQualityLevel));
            OnPropertyChanged(nameof(SelectedTextureQuality));
        }
    }
}

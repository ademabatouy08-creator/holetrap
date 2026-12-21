// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.Enums.FlagPresets;
using Froststrap.FastFlags;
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

        // ── Masterstrap FastFlag Settings (all options free) ──
        public static IReadOnlyList<string> ProcessorOptions => MasterFastFlagSettings.ProcessorOptions;
        public static IReadOnlyList<string> AsyncThreadOptions => MasterFastFlagSettings.AsyncThreadOptions;
        public static IReadOnlyList<string> DynamicResolutionOptions => MasterFastFlagSettings.DynamicResolutionOptions;
        public static IReadOnlyList<string> LightingOptions => MasterFastFlagSettings.LightingOptions;
        public static IReadOnlyList<string> RenderApiOptions => MasterFastFlagSettings.RenderApiOptions;
        public static IReadOnlyList<string> TextureSkippingOptions => MasterFastFlagSettings.TextureSkippingOptions;
        public static IReadOnlyList<string> RobloxResolutionOptions => MasterFastFlagSettings.ResolutionOptions;

        private static string Combo(string key, string fallback, string value)
        {
            MasterFastFlagSettings.SetCombo(key, value);
            return value;
        }

        private static bool Toggle(string key, bool value)
        {
            MasterFastFlagSettings.SetToggle(key, value);
            return value;
        }

        private string? _processorSelection;
        public string SelectedProcessorCount
        {
            get => _processorSelection ??= MasterFastFlagSettings.Get("FFSForceLogicalProcessorsCombo", "Automatic");
            set { _processorSelection = Combo("FFSForceLogicalProcessorsCombo", "Automatic", value); OnPropertyChanged(); RefreshAll(); }
        }

        private string? _asyncSelection;
        public string SelectedAsyncThreads
        {
            get => _asyncSelection ??= MasterFastFlagSettings.Get("FFSForceAsyncThreadsCombo", "Automatic");
            set { _asyncSelection = Combo("FFSForceAsyncThreadsCombo", "Automatic", value); OnPropertyChanged(); RefreshAll(); }
        }

        private string? _dynamicResSelection;
        public string SelectedDynamicResolution
        {
            get => _dynamicResSelection ??= MasterFastFlagSettings.Get("FFSDynamicResCombo", "Default");
            set { _dynamicResSelection = Combo("FFSDynamicResCombo", "Default", value); OnPropertyChanged(); RefreshAll(); }
        }

        private string? _lightingSelection;
        public string SelectedLighting
        {
            get => _lightingSelection ??= MasterFastFlagSettings.Get("FFSLightingCombo", "Default");
            set { _lightingSelection = Combo("FFSLightingCombo", "Default", value); OnPropertyChanged(); RefreshAll(); }
        }

        private string? _renderApiSelection;
        public string SelectedRenderApi
        {
            get => _renderApiSelection ??= MasterFastFlagSettings.Get("FFSRenderApiCombo", "Auto");
            set { _renderApiSelection = Combo("FFSRenderApiCombo", "Auto", value); OnPropertyChanged(); RefreshAll(); }
        }

        private string? _textureSkipSelection;
        public string SelectedTextureSkipping
        {
            get => _textureSkipSelection ??= MasterFastFlagSettings.Get("FFSTextureSkippingCombo", "Default");
            set { _textureSkipSelection = Combo("FFSTextureSkippingCombo", "Default", value); OnPropertyChanged(); RefreshAll(); }
        }

        private string? _robloxResolutionSelection;
        public string SelectedRobloxResolution
        {
            get => _robloxResolutionSelection ??= MasterFastFlagSettings.Get("FFSRobloxResolutionCombo", "Default");
            set { _robloxResolutionSelection = Combo("FFSRobloxResolutionCombo", "Default", value); OnPropertyChanged(); RefreshAll(); }
        }

        public bool HyperThreading { get => MasterFastFlagSettings.IsOn("FFSHyperThreadingToggle"); set { Toggle("FFSHyperThreadingToggle", value); OnPropertyChanged(); } }
        public bool AvoidSleep { get => MasterFastFlagSettings.IsOn("FFSAvoidSleepToggle"); set { Toggle("FFSAvoidSleepToggle", value); OnPropertyChanged(); } }
        public bool OptimizeCFrame { get => MasterFastFlagSettings.IsOn("FFSOptimizeCFrameToggle"); set { Toggle("FFSOptimizeCFrameToggle", value); OnPropertyChanged(); } }
        public bool MemoryProbing { get => MasterFastFlagSettings.IsOn("FFSMemoryProbingToggle"); set { Toggle("FFSMemoryProbingToggle", value); OnPropertyChanged(); } }
        public bool EnableGraySky { get => MasterFastFlagSettings.IsOn("FFSEnableGraySkyToggle"); set { Toggle("FFSEnableGraySkyToggle", value); OnPropertyChanged(); } }
        public bool DisableDpiScaling { get => MasterFastFlagSettings.IsOn("FFSFixDisplayScalingToggle"); set { Toggle("FFSFixDisplayScalingToggle", value); OnPropertyChanged(); } }
        public bool LowPolyMeshes { get => MasterFastFlagSettings.IsOn("FFSLowPolyMeshesToggle"); set { Toggle("FFSLowPolyMeshesToggle", value); OnPropertyChanged(); } }
        public bool DisableShadows { get => MasterFastFlagSettings.IsOn("FFSDisableShadowsToggle"); set { Toggle("FFSDisableShadowsToggle", value); OnPropertyChanged(); } }
        public bool DisablePostFx { get => MasterFastFlagSettings.IsOn("FFSDisablePostFxToggle"); set { Toggle("FFSDisablePostFxToggle", value); OnPropertyChanged(); } }
        public bool DisableTerrain { get => MasterFastFlagSettings.IsOn("FFSDisableTerrainToggle"); set { Toggle("FFSDisableTerrainToggle", value); OnPropertyChanged(); } }
        public bool LessLag { get => MasterFastFlagSettings.IsOn("FFSLessLagToggle"); set { Toggle("FFSLessLagToggle", value); OnPropertyChanged(); } }
        public bool NoPayloadLimit { get => MasterFastFlagSettings.IsOn("FFSNoPayloadLimitToggle"); set { Toggle("FFSNoPayloadLimitToggle", value); OnPropertyChanged(); } }
        public bool LargeReplicator { get => MasterFastFlagSettings.IsOn("FFSLargeReplicatorToggle"); set { Toggle("FFSLargeReplicatorToggle", value); OnPropertyChanged(); } }
        public bool BetterPacket { get => MasterFastFlagSettings.IsOn("FFSBetterPacketToggle"); set { Toggle("FFSBetterPacketToggle", value); OnPropertyChanged(); } }
        public bool DisableTelemetry { get => MasterFastFlagSettings.IsOn("FFSDisableTelemetryToggle"); set { Toggle("FFSDisableTelemetryToggle", value); OnPropertyChanged(); } }
        public bool DisableAds { get => MasterFastFlagSettings.IsOn("FFSDisableAdsToggle"); set { Toggle("FFSDisableAdsToggle", value); OnPropertyChanged(); } }
        public bool BlockTencent { get => MasterFastFlagSettings.IsOn("FFSBlockTencentToggle"); set { Toggle("FFSBlockTencentToggle", value); OnPropertyChanged(); } }
        public bool NoGuiBlur { get => MasterFastFlagSettings.IsOn("FFSNoGuiBlurToggle"); set { Toggle("FFSNoGuiBlurToggle", value); OnPropertyChanged(); } }
        public bool UnlimitedZoom { get => MasterFastFlagSettings.IsOn("FFSUnlimitedZoomToggle"); set { Toggle("FFSUnlimitedZoomToggle", value); OnPropertyChanged(); } }
        public bool PingBoost { get => MasterFastFlagSettings.IsOn("FFSPingBoostToggle"); set { Toggle("FFSPingBoostToggle", value); OnPropertyChanged(); } }
        public bool DscpQos { get => MasterFastFlagSettings.IsOn("FFSDscpQosToggle"); set { Toggle("FFSDscpQosToggle", value); OnPropertyChanged(); } }
        public bool CustomDisconnect { get => MasterFastFlagSettings.IsOn("FFSCustomDisconnectToggle"); set { Toggle("FFSCustomDisconnectToggle", value); OnPropertyChanged(); } }
        public bool BiggerCache { get => MasterFastFlagSettings.IsOn("FFSBiggerCacheToggle"); set { Toggle("FFSBiggerCacheToggle", value); OnPropertyChanged(); } }
        public bool Preload { get => MasterFastFlagSettings.IsOn("FFSPreloadToggle"); set { Toggle("FFSPreloadToggle", value); OnPropertyChanged(); } }
        public bool FasterLoading { get => MasterFastFlagSettings.IsOn("FFSFasterLoadingToggle"); set { Toggle("FFSFasterLoadingToggle", value); OnPropertyChanged(); } }
        public bool NoLayeredClothing { get => MasterFastFlagSettings.IsOn("FFSNoLayeredClothingToggle"); set { Toggle("FFSNoLayeredClothingToggle", value); OnPropertyChanged(); } }
        public bool RemoveParticles { get => MasterFastFlagSettings.IsOn("FFSRemoveParticlesToggle"); set { Toggle("FFSRemoveParticlesToggle", value); OnPropertyChanged(); } }
        public bool MinimalRendering { get => MasterFastFlagSettings.IsOn("FFSMinimalRenderingToggle"); set { Toggle("FFSMinimalRenderingToggle", value); OnPropertyChanged(); } }
        public bool FasterSpeedPhysics { get => MasterFastFlagSettings.IsOn("FFSFasterSpeedPhysicsToggle"); set { Toggle("FFSFasterSpeedPhysicsToggle", value); OnPropertyChanged(); } }
        public bool PlayerNames { get => MasterFastFlagSettings.IsOn("FFSPlayerNamesToggle"); set { Toggle("FFSPlayerNamesToggle", value); OnPropertyChanged(); } }

        public string CustomDisconnectText
        {
            get => MasterFastFlagSettings.Get("FFSCustomDisconnectText", "Disconnected by HoleStrap");
            set
            {
                string text = value ?? string.Empty;
                if (MasterFastFlagSettings.Get("FFSCustomDisconnectText", "Disconnected by HoleStrap") == text)
                    return;
                MasterFastFlagSettings.Set("FFSCustomDisconnectText", text);
                OnPropertyChanged();
            }
        }

        public static IReadOnlyList<string> GamePresets => MasterFastFlagSettings.GamePresets;

        private string _selectedGamePreset = MasterFastFlagSettings.GamePresets[0];
        public string SelectedGamePreset
        {
            get => _selectedGamePreset;
            set { _selectedGamePreset = value; OnPropertyChanged(); }
        }

        private IRelayCommand? _applyGamePresetCommand;
        public IRelayCommand ApplyGamePresetCommand =>
            _applyGamePresetCommand ??= new RelayCommand(() =>
            {
                MasterFastFlagSettings.ApplyGamePreset(SelectedGamePreset);
                RefreshAll();
                FlagStatus = $"Applied game FFlags preset: {SelectedGamePreset}";
            });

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

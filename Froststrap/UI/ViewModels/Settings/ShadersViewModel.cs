// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.FastFlags;
using System.Windows.Input;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class ShadersViewModel : NotifyPropertyChangedViewModel
{
    private string _status = string.Empty;

    public ShadersViewModel()
    {
        ApplyPresetCommand = new RelayCommand<string>(ApplyPreset);
    }

    public IReadOnlyList<SoberGraphicsPreset> Presets => SoberGraphicsPresets.All;

    public IRelayCommand<string> ApplyPresetCommand { get; }

    public string Status
    {
        get => _status;
        set
        {
            if (_status == value) return;
            _status = value;
            OnPropertyChanged();
        }
    }

    public static IReadOnlyList<string> LightingOptions => MasterFastFlagSettings.LightingOptions;

    public string SelectedLighting
    {
        get => MasterFastFlagSettings.Get("FFSLightingCombo", "Default");
        set
        {
            MasterFastFlagSettings.SetCombo("FFSLightingCombo", value);
            OnPropertyChanged();
        }
    }

    public bool EnableGraySky
    {
        get => MasterFastFlagSettings.IsOn("FFSEnableGraySkyToggle");
        set { MasterFastFlagSettings.SetToggle("FFSEnableGraySkyToggle", value); OnPropertyChanged(); }
    }

    public bool DisablePostFx
    {
        get => MasterFastFlagSettings.IsOn("FFSDisablePostFxToggle");
        set { MasterFastFlagSettings.SetToggle("FFSDisablePostFxToggle", value); OnPropertyChanged(); }
    }

    public bool NoGuiBlur
    {
        get => MasterFastFlagSettings.IsOn("FFSNoGuiBlurToggle");
        set { MasterFastFlagSettings.SetToggle("FFSNoGuiBlurToggle", value); OnPropertyChanged(); }
    }

    private void ApplyPreset(string? id)
    {
        var preset = SoberGraphicsPresets.All.FirstOrDefault(p =>
            string.Equals(p.Id, id, StringComparison.OrdinalIgnoreCase));
        if (preset is null)
            return;

        SoberGraphicsPresets.Apply(preset);
        Status = string.Format(Strings.Menu_Shaders_Applied, preset.Name);
        OnPropertyChanged(string.Empty);
    }
}

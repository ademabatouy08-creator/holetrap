// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.FastFlags;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class GameFlagsViewModel : NotifyPropertyChangedViewModel
{
    private string _selectedGamePreset = MasterFastFlagSettings.GamePresets[0];
    private string _flagStatus = string.Empty;

    public GameFlagsViewModel()
    {
        ApplyGamePresetCommand = new RelayCommand(() =>
        {
            MasterFastFlagSettings.ApplyGamePreset(SelectedGamePreset);
            FlagStatus = string.Format(Strings.Menu_GameFlags_Applied, SelectedGamePreset);
            OnPropertyChanged(string.Empty);
        });
    }

    public static IReadOnlyList<string> GamePresets => MasterFastFlagSettings.GamePresets;

    public string SelectedGamePreset
    {
        get => _selectedGamePreset;
        set
        {
            if (_selectedGamePreset == value) return;
            _selectedGamePreset = value;
            OnPropertyChanged();
        }
    }

    public string FlagStatus
    {
        get => _flagStatus;
        set
        {
            if (_flagStatus == value) return;
            _flagStatus = value;
            OnPropertyChanged();
        }
    }

    public IRelayCommand ApplyGamePresetCommand { get; }
}

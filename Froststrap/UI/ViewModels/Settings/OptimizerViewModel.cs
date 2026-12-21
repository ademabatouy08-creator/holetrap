// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.FastFlags;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class OptimizerViewModel : NotifyPropertyChangedViewModel
{
    public OptimizerViewModel()
    {
        EnableCommand = new RelayCommand(() => PerformanceMode.Enabled = true);
        DisableCommand = new RelayCommand(() => PerformanceMode.Enabled = false);
    }

    public bool Enabled
    {
        get => PerformanceMode.Enabled;
        set
        {
            if (PerformanceMode.Enabled == value)
                return;

            PerformanceMode.Enabled = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(StatusText));
        }
    }

    public string StatusText => Enabled ? Strings.Menu_Optimizer_StatusOn : Strings.Menu_Optimizer_StatusOff;

    public IRelayCommand EnableCommand { get; }
    public IRelayCommand DisableCommand { get; }
}

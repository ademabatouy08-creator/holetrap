// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using CommunityToolkit.Mvvm.Input;
using Froststrap.FastFlags;

namespace Froststrap.UI.ViewModels.Settings;

/// <summary>
/// Console dashboard: games library, performance switch and quick access.
/// </summary>
internal sealed class HomeViewModel : NotifyPropertyChangedViewModel, IDisposable
{
    private readonly MainWindowViewModel _owner;
    private bool _disposed;

    public HomeViewModel(MainWindowViewModel owner, QuickPlayViewModel quickPlay)
    {
        _owner = owner;
        QuickPlay = quickPlay;

        TogglePerformanceCommand = new RelayCommand(() => PerformanceMode.Enabled = !PerformanceMode.Enabled);
        LaunchGameCommand = new RelayCommand(() => _owner.SaveAndLaunchSettings());
        OpenLibraryCommand = new RelayCommand(() => _owner.NavigateToQuickPlayCommand.Execute(null));
        OpenPerformanceCommand = new RelayCommand(() => _owner.NavigateToPerformanceCommand.Execute(null));
        OpenFlagsCommand = new RelayCommand(() => _owner.NavigateToFastFlagsCommand.Execute(null));
        OpenShadersCommand = new RelayCommand(() => _owner.NavigateToShadersCommand.Execute(null));
        OpenOptimizerCommand = new RelayCommand(() => _owner.NavigateToOptimizerCommand.Execute(null));
        OpenGamePresetsCommand = new RelayCommand(() => _owner.NavigateToGameFlagsCommand.Execute(null));
        OpenModsCommand = new RelayCommand(() => _owner.NavigateToPresetModsCommand.Execute(null));
        OpenConsoleCommand = new RelayCommand(() => _owner.NavigateToConsoleCommand.Execute(null));
        OpenAppearanceCommand = new RelayCommand(() => _owner.NavigateToAppearanceCommand.Execute(null));

        PerformanceMode.Changed += OnPerformanceModeChanged;
    }

    public QuickPlayViewModel QuickPlay { get; }

    public bool PerformanceModeEnabled => PerformanceMode.Enabled;

    public string PerfStateLabel => PerformanceModeEnabled
        ? Strings.Menu_Home_PerfOn
        : Strings.Menu_Home_PerfOff;

    public string PerfDescription => PerformanceModeEnabled
        ? Strings.Menu_Home_PerfOnDesc
        : Strings.Menu_Home_PerfOffDesc;

    public string PerfToggleLabel => PerformanceModeEnabled
        ? Strings.Menu_Home_PerfDisable
        : Strings.Menu_Home_PerfEnable;

    public string PerfBadge => string.Format(
        System.Globalization.CultureInfo.InvariantCulture,
        Strings.Menu_Home_PerfBadge,
        MasterFastFlagSettings.PerformanceToggles.Count(MasterFastFlagSettings.IsOn));

    public string PlayerStatus => App.IsPlayerInstalled
        ? Strings.Menu_Home_PlayerReady
        : Strings.Menu_Home_PlayerMissing;

    public IRelayCommand TogglePerformanceCommand { get; }
    public IRelayCommand LaunchGameCommand { get; }
    public IRelayCommand OpenLibraryCommand { get; }
    public IRelayCommand OpenPerformanceCommand { get; }
    public IRelayCommand OpenFlagsCommand { get; }
    public IRelayCommand OpenShadersCommand { get; }
    public IRelayCommand OpenOptimizerCommand { get; }
    public IRelayCommand OpenGamePresetsCommand { get; }
    public IRelayCommand OpenModsCommand { get; }
    public IRelayCommand OpenConsoleCommand { get; }
    public IRelayCommand OpenAppearanceCommand { get; }

    private void OnPerformanceModeChanged()
    {
        OnPropertyChanged(nameof(PerformanceModeEnabled));
        OnPropertyChanged(nameof(PerfStateLabel));
        OnPropertyChanged(nameof(PerfDescription));
        OnPropertyChanged(nameof(PerfToggleLabel));
        OnPropertyChanged(nameof(PerfBadge));
    }

    public override void OnLanguageChanged()
    {
        base.OnLanguageChanged();
        OnPropertyChanged(string.Empty);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        PerformanceMode.Changed -= OnPerformanceModeChanged;
    }
}

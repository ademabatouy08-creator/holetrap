// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Interactivity;
using Froststrap.UI.ViewModels.Settings;

namespace Froststrap.UI.Elements.Settings.Pages;

internal sealed partial class LinuxSettingsPage : UserControl
{
    public LinuxSettingsPage()
    {
        InitializeComponent();

        MainWindow.OnShown(this, () => App.FrostRPC?.SetPage("Sober Settings"));
    }

    private void CustomStretchResolution_LostFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is LinuxSettingsViewModel vm)
            vm.CommitCustomStretchResolution();
    }
}

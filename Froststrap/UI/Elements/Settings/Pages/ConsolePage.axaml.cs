// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;

namespace Froststrap.UI.Elements.Settings.Pages;

internal sealed partial class ConsolePage : UserControl
{
    public ConsolePage()
    {
        InitializeComponent();

        MainWindow.OnShown(this, () =>
        {
            (DataContext as ViewModels.Settings.ConsoleViewModel)?.Refresh();
            App.FrostRPC?.SetPage("Console");
        });
    }
}

// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Froststrap.UI.ViewModels.Settings;

namespace Froststrap.UI.Elements.Settings.Pages
{
    internal sealed partial class HomePage : UserControl
    {
        public HomePage()
        {
            InitializeComponent();
            MainWindow.OnShown(this, () => App.FrostRPC?.SetPage("Home"));
        }
    }
}

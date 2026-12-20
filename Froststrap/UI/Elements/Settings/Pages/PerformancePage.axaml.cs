// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;

namespace Froststrap.UI.Elements.Settings.Pages
{
    internal sealed partial class PerformancePage : UserControl
    {
        public PerformancePage()
        {
            InitializeComponent();
            MainWindow.OnShown(this, () => App.FrostRPC?.SetPage("Performance"));
        }
    }
}

// SPDX-FileCopyrightText: 2026 RoseStrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;

namespace Froststrap.UI.Elements.Settings.Pages
{
    internal sealed partial class FleasionPage : UserControl
    {
        public FleasionPage()
        {
            InitializeComponent();
            MainWindow.OnShown(this, () => App.FrostRPC?.SetPage("Fleasion"));
        }
    }
}

// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Froststrap.UI.ViewModels.Settings;

namespace Froststrap.UI.Elements.Controls;

internal sealed partial class OverlayMenu : UserControl
{
    private readonly MusicPlayerViewModel _music = new();

    public OverlayMenu()
    {
        InitializeComponent();
        DataContext = _music;
    }

    public void Toggle()
    {
        IsVisible = !IsVisible;
    }

    public void ShowOverlay()
    {
        IsVisible = true;
    }

    public void HideOverlay()
    {
        IsVisible = false;
    }

    private void OnCloseClick(object? sender, RoutedEventArgs e) => HideOverlay();

    private void OnBackdropPressed(object? sender, PointerPressedEventArgs e) => HideOverlay();

    private void OnOpenMods(object? sender, RoutedEventArgs e)
    {
        Froststrap.UI.Elements.Settings.MainWindow.Instance?.DataContextAs<MainWindowViewModel>()?.NavigateToPresetModsCommand.Execute(null);
        ShowOverlay();
    }

    private void OnOpenAppearance(object? sender, RoutedEventArgs e)
    {
        Froststrap.UI.Elements.Settings.MainWindow.Instance?.DataContextAs<MainWindowViewModel>()?.NavigateToAppearanceCommand.Execute(null);
        ShowOverlay();
    }

    private void OnOpenFleasion(object? sender, RoutedEventArgs e)
    {
        Froststrap.UI.Elements.Settings.MainWindow.Instance?.DataContextAs<MainWindowViewModel>()?.NavigateToFleasionCommand.Execute(null);
        ShowOverlay();
    }

    private void OnOpenMusic(object? sender, RoutedEventArgs e)
    {
        Froststrap.UI.Elements.Settings.MainWindow.Instance?.DataContextAs<MainWindowViewModel>()?.NavigateToMusicPlayerCommand.Execute(null);
        ShowOverlay();
    }
}

internal static class ControlExtensions
{
    public static T? DataContextAs<T>(this Control? control) where T : class => control?.DataContext as T;
}

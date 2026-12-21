// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

namespace Froststrap.FastFlags;

/// <summary>
/// Global performance mode: turns every performance option on across all pages
/// (Performance, FastFlags, Shaders). Turning it off disables them again.
/// </summary>
internal static class PerformanceMode
{
    public static event Action? Changed;

    public static bool Enabled
    {
        get => App.Settings.Prop.PerformanceMode;
        set
        {
            if (App.Settings.Prop.PerformanceMode == value)
                return;

            App.Settings.Prop.PerformanceMode = value;
            MasterFastFlagSettings.ApplyPerformanceMode(value);
            App.Settings.Save();
            Changed?.Invoke();
        }
    }

    public static void Toggle() => Enabled = !Enabled;
}

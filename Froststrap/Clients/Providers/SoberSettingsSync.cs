// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using Froststrap.Clients.Contracts;
using Froststrap.FastFlags;

namespace Froststrap.Clients.Providers;

internal sealed class SoberSettingsSync : ISettingsSync
{
    private readonly SoberSettingsManager _settings = new();

    public bool Loaded => _settings.Loaded;

    public string? GetPreset(string name) => _settings.GetPreset(name);

    public void SetPreset(string name, object? value) => _settings.SetPreset(name, value);

    public bool HasUnsavedChanges => _settings.Loaded && _settings.HasUnsavedChanges;

    public void Load() => _settings.Load(alertFailure: false);

    public void Save() => _settings.Save();

    public void ApplyGraphicsPreset(SoberGraphicsPreset preset, IReadOnlyDictionary<string, string> normalizedFlags)
    {
        try
        {
            if (!_settings.Loaded)
                _settings.Load(alertFailure: false);

            if (!_settings.Loaded)
            {
                App.Logger.Warn($"Skipping Sober preset '{preset.Name}': Sober config is not available.");
                return;
            }

            _settings.SetPreset("GraphicsOptimizationMode", preset.GraphicsOptimizationMode);
            _settings.SetPreset("UseOpengl", preset.UseOpenGl);
            _settings.SetPreset("EnableGamemode", preset.EnableGamemode);

            var fflags = _settings.GetOrCreateFFlagsContainer();
            fflags.Clear();
            foreach (var pair in normalizedFlags)
            {
                fflags[pair.Key] = pair.Value switch
                {
                    "True" => true,
                    "False" => false,
                    _ when long.TryParse(pair.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out long l) => l,
                    _ when double.TryParse(pair.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) => d,
                    _ => pair.Value
                };
            }

            _settings.Save();
            App.Logger.Info($"Applied Sober graphics preset '{preset.Name}' ({normalizedFlags.Count} flags).");
        }
        catch (Exception ex)
        {
            App.Logger.Error($"Failed to apply Sober preset '{preset.Name}': {ex}");
        }
    }

    public void SyncFastFlags(IReadOnlyDictionary<string, object> flags)
    {
        try
        {
            if (!_settings.Loaded)
                _settings.Load(alertFailure: false);

            var fflagsDict = _settings.GetOrCreateFFlagsContainer();

            foreach (var kvp in flags)
            {
                string val = kvp.Value?.ToString() ?? "";
                if (bool.TryParse(val, out bool boolResult))
                    fflagsDict[kvp.Key] = boolResult;
                else if (long.TryParse(val, out long longResult))
                    fflagsDict[kvp.Key] = longResult;
                else if (double.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out double doubleResult))
                    fflagsDict[kvp.Key] = doubleResult;
                else
                    fflagsDict[kvp.Key] = val;
            }

            _settings.Save();
            App.Logger.Info($"Successfully synced {fflagsDict.Count} flags.");
        }
        catch (Exception ex)
        {
            App.Logger.Error($"Failed to sync flags: {ex}");
        }
    }
}

// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text.Json;

namespace Froststrap.Clients.Providers;

internal sealed class SoberSettingsManager : JsonManager<Dictionary<string, object>>
{
    private static readonly JsonSerializerOptions _writeOptions = new() { WriteIndented = true };
    private static readonly JsonDocumentOptions _documentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    // Sober writes a warning block of // comments above the JSON. Keep it verbatim so a
    // save never strips the user's only reminder that this file is edited by hand.
    private string _commentHeader = string.Empty;

    public override string ClassName => nameof(SoberSettingsManager);
    public override string FileName => "config.json";
    public override string FileLocation => Path.Combine(App.Clients.Player.Install.ConfigDirectory!, FileName);

    public static readonly IReadOnlyDictionary<string, string> PresetKeys = new Dictionary<string, string>
    {
        ["AllowGamepadPermission"] = "allow_gamepad_permission",
        ["EnableGamemode"] = "enable_gamemode",
        ["EnableHiDpi"] = "enable_hidpi",
        ["TouchMode"] = "touch_mode",
        ["UseConsoleExperience"] = "use_console_experience",
        ["UseLibsecret"] = "use_libsecret",
        ["UseOpengl"] = "use_opengl",
        ["GraphicsOptimizationMode"] = "graphics_optimization_mode",
        ["ServerLocationIndicatorEnabled"] = "server_location_indicator_enabled",
        ["DiscordRpcEnabled"] = "discord_rpc_enabled",
        ["DiscordRpcShowJoinButton"] = "discord_rpc_show_join_button",
        ["CloseOnLeave"] = "close_on_leave",
        ["FFlagsContainer"] = "fflags"
    };

    public void SetPreset(string presetName, object? value)
    {
        if (!PresetKeys.TryGetValue(presetName, out string? actualKey))
        {
            App.Logger.Warn($"Unknown preset '{presetName}'");
            return;
        }

        // Convert string values to appropriate types for Sober config
        object? convertedValue = value switch
        {
            string s when s.Equals("true", StringComparison.OrdinalIgnoreCase) => true,
            string s when s.Equals("false", StringComparison.OrdinalIgnoreCase) => false,
            string s when long.TryParse(s, out long l) => l,
            string s when double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double d) => d,
            _ => value
        };

        SetValue(actualKey, convertedValue);
    }

    public string? GetPreset(string name)
    {
        if (PresetKeys.TryGetValue(name, out string? actualKey))
            return GetValue(actualKey);

        App.Logger.Warn($"Unknown preset '{name}'");
        return null;
    }

    public void SetValue(string key, object? value)
    {
        if (value is null)
            Prop.Remove(key);
        else
            Prop[key] = value;
    }

    public string? GetValue(string key)
    {
        if (Prop.TryGetValue(key, out object? val) && val is not null)
        {
            return val switch
            {
                bool b => b ? "true" : "false",
                int i => i.ToString(CultureInfo.InvariantCulture),
                long l => l.ToString(CultureInfo.InvariantCulture),
                double d => d.ToString(CultureInfo.InvariantCulture),
                string s => s,
                _ => val.ToString()
            };
        }
        return null;
    }

    public override bool Load(bool alertFailure = true)
    {
        App.Logger.Info($"Loading from {FileLocation}...");

        if (!File.Exists(FileLocation))
        {
            App.Logger.Warn("Config file does not exist. Sober is not configured.");
            Loaded = false;
            Prop = [];
            return false;
        }

        try
        {
            string contents = File.ReadAllText(FileLocation);
            _commentHeader = ExtractCommentHeader(contents);

            using JsonDocument document = JsonDocument.Parse(contents, _documentOptions);
            Prop = document.RootElement.ValueKind == JsonValueKind.Object
                ? Normalize(document.RootElement) as Dictionary<string, object> ?? []
                : [];
            Loaded = true;
            _savedHash = ComputeHash(Prop);
            App.Logger.Info("Loaded successfully!");
            return true;
        }
        catch (Exception ex)
        {
            App.Logger.Error($"Failed to load! {ex}");
            Loaded = false;
            Prop = [];

            if (alertFailure)
            {
                string message = Strings.JsonManager_SettingsLoadFailed;
                _ = Frontend.ShowMessageBox($"{message}\n\n{ex.Message}", MessageBoxImage.Warning);
            }
            return false;
        }
    }

    public override bool Save()
    {
        if (!HasUnsavedChanges)
        {
            App.Logger.Info("No changes, skipping save.");
            return false;
        }

        if (!Loaded)
        {
            App.Logger.Warn("Save skipped – settings not loaded (non‑Linux or file missing/invalid).");
            return true;
        }

        App.Logger.Info($"Saving to {FileLocation}...");

        try
        {
            string? directory = Path.GetDirectoryName(FileLocation);
            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string contents = _commentHeader + JsonHelper.Serialize(Prop, _writeOptions);
            File.WriteAllText(FileLocation, contents);
            _savedHash = ComputeHash(Prop);
            App.Logger.Info("Save Complete!");
            return true;
        }
        catch (Exception ex)
        {
            App.Logger.Error("Failed to save appStorage.json");
            App.Logger.Error(ex);
            return false;
        }
    }

    public Dictionary<string, object> GetOrCreateFFlagsContainer()
    {
        string containerKey = PresetKeys["FFlagsContainer"];

        if (!Prop.TryGetValue(containerKey, out object? obj) || obj is not Dictionary<string, object> dict)
        {
            dict = [];
            Prop[containerKey] = dict;
        }
        return dict;
    }

    /// <summary>
    /// System.Text.Json hands back <see cref="JsonElement"/> for values typed as
    /// <c>object</c>. Converting them to plain CLR values keeps nested objects (notably
    /// <c>fflags</c>) editable, so a save never silently replaces them with an empty map.
    /// </summary>
    private static object? Normalize(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().ToDictionary(p => p.Name, p => Normalize(p.Value)!),
        JsonValueKind.Array => element.EnumerateArray().Select(e => Normalize(e)!).ToList(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.TryGetInt64(out long integer) ? integer : element.GetDouble(),
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null
    };

    private static string ExtractCommentHeader(string contents)
    {
        var header = new List<string>();
        foreach (ReadOnlySpan<char> line in contents.AsSpan().EnumerateLines())
        {
            string trimmed = line.Trim().ToString();
            if (trimmed.Length == 0 && header.Count == 0)
                continue;
            if (!trimmed.StartsWith("//", StringComparison.Ordinal))
                break;
            header.Add(line.ToString());
        }

        return header.Count == 0 ? string.Empty : string.Join('\n', header) + "\n";
    }
}

// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using Froststrap.Clients.Providers;

namespace Froststrap.FastFlags;

internal sealed record SoberGraphicsPreset(
    string Id,
    string Name,
    string Description,
    string GraphicsOptimizationMode,
    bool UseOpenGl,
    bool EnableGamemode,
    IReadOnlyDictionary<string, object> Flags);

/// <summary>
/// The four built-in presets ported from Chaser (MIT):
/// Competitive FPS, Balanced, Cinematic and Potato.
/// Every flag they set is on Roblox's allowlist.
/// </summary>
internal static class SoberGraphicsPresets
{
    public static readonly SoberGraphicsPreset CompetitiveFps = new(
        "competitive-fps",
        "Competitive FPS",
        "Max frames, minimum eye-candy: lowest render level, no MSAA, no grass, flat sky.",
        "performance",
        UseOpenGl: false,
        EnableGamemode: true,
        new Dictionary<string, object>
        {
            ["DFIntDebugFRMQualityLevelOverride"] = 1,
            ["FIntDebugForceMSAASamples"] = 0,
            ["FIntFRMMaxGrassDistance"] = 0,
            ["FIntFRMMinGrassDistance"] = 0,
            ["DFFlagTextureQualityOverrideEnabled"] = true,
            ["DFIntTextureQualityOverride"] = 0,
            ["FFlagDebugSkyGray"] = true,
            ["FFlagDebugDisableOTAMaterialTexture"] = true,
            ["FIntDebugTextureManagerSkipMips"] = 16,
            ["DFIntDebugTextureManagerSkipMips"] = 16,
            ["TM2SkipMipsForUnstreamable2"] = true
        });

    public static readonly SoberGraphicsPreset Balanced = new(
        "balanced",
        "Balanced",
        "Sensible defaults. Pins the render level so it cannot drift, and leaves the rest alone.",
        "balanced",
        UseOpenGl: false,
        EnableGamemode: true,
        new Dictionary<string, object>
        {
            ["DFIntDebugFRMQualityLevelOverride"] = 10
        });

    public static readonly SoberGraphicsPreset Cinematic = new(
        "cinematic",
        "Cinematic",
        "Highest fidelity: top render level, best textures, full anti-aliasing.",
        "quality",
        UseOpenGl: false,
        EnableGamemode: true,
        new Dictionary<string, object>
        {
            ["DFIntDebugFRMQualityLevelOverride"] = 21,
            ["DFFlagTextureQualityOverrideEnabled"] = true,
            ["DFIntTextureQualityOverride"] = 3,
            ["FIntDebugForceMSAASamples"] = 4
        });

    // OpenGL mode in Sober fails to compile Roblox's GLSL shaders on several NVIDIA
    // drivers (C7011 implicit cast errors), which results in a black game window.
    // Vulkan is Sober's default and renders those shaders cleanly, so presets must
    // never force OpenGL on users. It stays available as an opt-in in Linux settings.
    public static readonly SoberGraphicsPreset Potato = new(
        "potato",
        "Potato",
        "Rescue mode for very weak GPUs: lowest everything, no grass, frozen lighting, aggressive geometry LOD.",
        "performance",
        UseOpenGl: false,
        EnableGamemode: true,
        new Dictionary<string, object>
        {
            ["DFIntDebugFRMQualityLevelOverride"] = 1,
            ["DFFlagTextureQualityOverrideEnabled"] = true,
            ["DFIntTextureQualityOverride"] = 0,
            ["FIntDebugForceMSAASamples"] = 0,
            ["FIntFRMMaxGrassDistance"] = 0,
            ["FIntFRMMinGrassDistance"] = 0,
            ["FFlagDebugSkyGray"] = true,
            ["DFFlagDebugPauseVoxelizer"] = true,
            ["DFIntCSGLevelOfDetailSwitchingDistance"] = 50
        });

    public static readonly SoberGraphicsPreset DirtyRoblox = new(
        "dirty-roblox",
        "Dirty Roblox",
        "Potato mode with a dirty twist: absolute minimum graphics, no grass, frozen lighting, aggressive geometry LOD.",
        "performance",
        UseOpenGl: false,
        EnableGamemode: true,
        Potato.Flags);

    public static readonly IReadOnlyList<SoberGraphicsPreset> All =
    [
        CompetitiveFps,
        Balanced,
        Cinematic,
        Potato,
        DirtyRoblox
    ];

    public static void Apply(SoberGraphicsPreset preset)
    {
        App.Logger.Info($"Applying graphics preset '{preset.Name}'");

        var normalized = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var pair in preset.Flags)
        {
            normalized[pair.Key] = pair.Value switch
            {
                bool b => b ? "True" : "False",
                IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
                _ => pair.Value.ToString() ?? string.Empty
            };
        }

        // Write the managed Sober config keys (renderer, optimization mode, gamemode) and
        // replace the fflags object so stale flags from a previous preset cannot linger.
        if (App.Clients.Player.SettingsSync is SoberSettingsSync soberSync)
            soberSync.ApplyGraphicsPreset(preset, normalized);

        // Keep HoleStrap's own FastFlag manager (the editor and ClientAppSettings) in sync.
        if (App.FastFlags is not null)
        {
            App.FastFlags.suspendUndoSnapshot = true;
            App.FastFlags.SaveUndoSnapshot();
            var props = new Dictionary<string, object>(StringComparer.Ordinal);
            foreach (var pair in normalized)
                props[pair.Key] = pair.Value;

            App.FastFlags.Prop = props;
            App.FastFlags.suspendUndoSnapshot = false;
            App.FastFlags.Save();
        }
    }
}

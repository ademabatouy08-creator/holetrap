// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

namespace Froststrap.FastFlags;

/// <summary>
/// What the Roblox client will actually do with a FastFlag override.
/// Since 2025-09-29 the client only honours flags on its published allowlist;
/// everything else is silently ignored.
/// </summary>
internal enum FlagVerdict
{
    /// <summary>Real and allowlisted. The client honours it.</summary>
    Live,
    /// <summary>Looks like an engine flag, but is not allowlisted, so the client ignores it.</summary>
    Ignored,
    /// <summary>Flag-shaped name with an unexpected prefix (for example a lowercase <c>fflag</c>).</summary>
    WrongPrefix,
    /// <summary>Does not look like a Roblox flag at all.</summary>
    Unknown
}

internal static class FlagAllowlist
{
    /// <summary>
    /// Roblox's official allowlist for local client configuration via Fast Flags.
    /// Source: https://devforum.roblox.com/t/allowlist-for-local-client-configuration-via-fast-flags/3966569
    /// </summary>
    public static readonly IReadOnlyList<string> Flags =
    [
        // Geometry
        "DFIntCSGLevelOfDetailSwitchingDistance",
        "DFIntCSGLevelOfDetailSwitchingDistanceL12",
        "DFIntCSGLevelOfDetailSwitchingDistanceL23",
        "DFIntCSGLevelOfDetailSwitchingDistanceL34",
        // Rendering
        "FFlagHandleAltEnterFullscreenManually",
        "DFFlagTextureQualityOverrideEnabled",
        "DFIntTextureQualityOverride",
        "FIntDebugForceMSAASamples",
        "DFFlagDisableDPIScale",
        "FFlagDebugGraphicsPreferD3D11",
        "FFlagDebugSkyGray",
        "DFFlagDebugPauseVoxelizer",
        "DFIntDebugFRMQualityLevelOverride",
        "FIntFRMMaxGrassDistance",
        "FIntFRMMinGrassDistance",
        "FFlagDebugGraphicsPreferVulkan",
        "FFlagDebugGraphicsPreferOpenGL",
        // User Interface
        "FIntGrassMovementReducedMotionFactor"
    ];

    private static readonly HashSet<string> Allowlist = new(Flags, StringComparer.Ordinal);

    private static readonly string[] Prefixes =
    [
        "DFInt64", "FFlag64", "DFFlag", "FInt64", "DFInt", "FFlag", "FInt", "DFBool", "FBool",
        "DFString", "FString", "DFVector", "FVector", "DFloat", "FFloat", "DInt", "Int"
    ];

    public static bool IsAllowlisted(string? name) => name is not null && Allowlist.Contains(name);

    public static FlagVerdict GetVerdict(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return FlagVerdict.Unknown;

        if (Allowlist.Contains(name))
            return FlagVerdict.Live;

        foreach (string prefix in Prefixes)
        {
            if (name.StartsWith(prefix, StringComparison.Ordinal) && name.Length > prefix.Length)
                return FlagVerdict.Ignored;

            if (name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && name.Length > prefix.Length)
                return FlagVerdict.WrongPrefix;
        }

        return FlagVerdict.Unknown;
    }

    public static string GetLabel(FlagVerdict verdict) => verdict switch
    {
        FlagVerdict.Live => "Live",
        FlagVerdict.Ignored => "Ignored",
        FlagVerdict.WrongPrefix => "Wrong prefix",
        _ => "Unknown"
    };
}

// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

namespace Froststrap.FastFlags;

internal sealed record MasterFlagDefinition(
    string Key,
    string Category,
    string DefaultValue,
    string Description,
    bool WasPremium = false);

/// <summary>
/// Flag catalogue ported from Masterstrap. Flags that were sold as premium
/// there are flagged <see cref="MasterFlagDefinition.WasPremium"/> and are
/// unlocked for everybody here: HoleStrap never gates them.
/// </summary>
internal static class MasterFlagCatalog
{
    public const string AllCategory = "All";

    public static readonly IReadOnlyList<string> Categories =
    [
        AllCategory,
        "Graphics",
        "Internet",
        "Optimizer",
        "Physics",
        "Audio",
        "Telemetry",
        "Debug",
        "Memory/Cache",
        "Avatar/Character",
        "Security",
        "Other"
    ];

    public static readonly IReadOnlyList<MasterFlagDefinition> All =
    [
        // ── Graphics ────────────────────────────────────────────────
        new("DFIntDebugFRMQualityLevelOverride", "Graphics", "10", "Override the Roblox render quality level (1-21)."),
        new("DFFlagTextureQualityOverrideEnabled", "Graphics", "True", "Enable the texture quality override."),
        new("DFIntTextureQualityOverride", "Graphics", "0", "Texture quality level (0-3)."),
        new("FIntDebugForceMSAASamples", "Graphics", "0", "Force MSAA sample count (0, 1, 2, 4)."),
        new("DFIntDebugForceMSAASamples", "Graphics", "0", "Alternate MSAA sample override.", true),
        new("DFFlagDisableDPIScale", "Graphics", "True", "Disable DPI scaling to keep rendering resolution sharp."),
        new("DFIntCSGLevelOfDetailSwitchingDistance", "Graphics", "0", "CSG level-of-detail switching distance."),
        new("DFIntCSGLevelOfDetailSwitchingDistanceL12", "Graphics", "0", "CSG LOD distance between levels 1 and 2."),
        new("DFIntCSGLevelOfDetailSwitchingDistanceL23", "Graphics", "0", "CSG LOD distance between levels 2 and 3."),
        new("DFIntCSGLevelOfDetailSwitchingDistanceL34", "Graphics", "0", "CSG LOD distance between levels 3 and 4."),
        new("DFIntCSGLevelOfDetailSwitchingDistanceStatic", "Graphics", "0", "Static CSG LOD switching distance.", true),
        new("FIntFRMMaxGrassDistance", "Graphics", "0", "Maximum grass render distance (0 removes grass)."),
        new("FIntFRMMinGrassDistance", "Graphics", "0", "Minimum grass render distance."),
        new("FIntRenderGrassDetailStrands", "Graphics", "0", "Number of grass detail strands."),
        new("FIntGrassMovementReducedMotionFactor", "Graphics", "0", "Reduces grass movement / motion."),
        new("FFlagDebugSkyGray", "Graphics", "True", "Render a flat gray sky."),
        new("FFlagDebugForceDisableShadows", "Graphics", "True", "Force shadows off.", true),
        new("FIntRenderShadowIntensity", "Graphics", "0", "Shadow intensity (0 disables shadows)."),
        new("FIntRenderShadowmapBias", "Graphics", "-1", "Shadow map bias."),
        new("FFlagDisablePostFx", "Graphics", "True", "Disable post-processing effects."),
        new("FFlagDebugDisableRenderingPostEffects", "Graphics", "True", "Disable rendering post effects.", true),
        new("FFlagDebugDisableOTAMaterialTexture", "Graphics", "True", "Disable OTA material textures."),
        new("FIntTerrainArraySliceSize", "Graphics", "0", "Terrain texture array slice size (0 disables terrain textures)."),
        new("FStringTerrainMaterialTable2022", "Graphics", "", "Override the 2022 terrain material table."),
        new("FStringTerrainMaterialTablePre2022", "Graphics", "", "Override the pre-2022 terrain material table."),
        new("DFFlagDebugPauseVoxelizer", "Graphics", "True", "Freeze voxelizer lighting updates."),
        new("FFlagDebugForceFutureIsBrightPhase2", "Graphics", "True", "Force ShadowMap lighting technology."),
        new("FFlagDebugForceFutureIsBrightPhase3", "Graphics", "True", "Force Future lighting technology."),
        new("DFFlagDebugRenderForceTechnologyVoxel", "Graphics", "True", "Force Voxel lighting technology."),
        new("FFlagRenderUnifiedLighting14", "Graphics", "True", "Force Unified lighting technology."),
        new("FFlagDebugGraphicsPreferD3D11", "Graphics", "True", "Prefer the Direct3D 11 renderer."),
        new("FFlagDebugGraphicsPreferVulkan", "Graphics", "True", "Prefer the Vulkan renderer."),
        new("FFlagDebugGraphicsPreferOpenGL", "Graphics", "True", "Prefer the OpenGL renderer."),
        new("FFlagDebugGraphicsDisableDirect3D11", "Graphics", "True", "Disable the Direct3D 11 renderer."),
        new("DFIntDebugDynamicRenderKiloPixels", "Graphics", "922", "Dynamic resolution target in kilopixels."),
        new("FFlagHandleAltEnterFullscreenManually", "Graphics", "False", "Let Roblox handle Alt+Enter fullscreen itself."),
        new("FFlagHandleAltEnterFullscreen", "Graphics", "True", "Alternate Alt+Enter fullscreen handling.", true),
        new("DFIntTextureCompositorActiveJobs", "Graphics", "0", "Number of active texture compositor jobs.", true),
        new("FIntDebugTextureManagerSkipMips", "Graphics", "8", "Texture manager mip skip level.", true),
        new("DFIntDebugTextureManagerSkipMips", "Graphics", "8", "Texture manager mip skip level (double).", true),
        new("TM2SkipMipsForUnstreamable2", "Graphics", "True", "Skip mips for unstreamable textures.", true),
        new("FIntTextureCompositorLowResFactor", "Graphics", "512", "Low resolution factor for the texture compositor.", true),
        new("FIntRenderTextureProcessingBudgetMilliseconds", "Graphics", "0", "Texture processing budget in milliseconds.", true),
        new("FIntRenderTextureTotalBudgetCount", "Graphics", "0", "Total texture processing budget count.", true),
        new("FIntMaxCloudAssetDimension", "Graphics", "4", "Maximum cloud asset dimension.", true),
        new("FFlagDebugRenderForceFullbright", "Graphics", "True", "Render the world fully bright.", true),
        new("FFlagFixOutdatedParticles2", "Graphics", "False", "Legacy particle fix toggle."),
        new("FFlagFixOutdatedTimeScaleParticles", "Graphics", "False", "Legacy particle time scale fix."),
        new("FFlagFixParticleAttachmentCulling", "Graphics", "False", "Legacy particle attachment culling."),
        new("FFlagFixParticleEmissionBias2", "Graphics", "False", "Particle emission bias fix."),
        new("FFlagDebugRenderingSetDeterministic", "Graphics", "True", "Deterministic rendering mode.", true),
        new("FFlagDebugDisableDRS632", "Graphics", "True", "Disable dynamic resolution scaling.", true),
        new("FIntViewportFrameMaxSize", "Graphics", "1024", "Maximum viewport frame size.", true),
        new("FFlagRenderDynamicResolutionScale12", "Graphics", "True", "Enable dynamic resolution scaling."),

        // ── Internet ────────────────────────────────────────────────
        new("DFIntBandwidthManagerApplicationDefaultBps", "Internet", "796850000", "Default bandwidth manager rate."),
        new("DFIntBandwidthManagerDataSenderMaxWorkCatchupMs", "Internet", "5", "Bandwidth sender catch-up window."),
        new("DFIntNetworkStopProducingPacketsToProcessThresholdMs", "Internet", "0", "Packet processing threshold."),
        new("DFIntMaxWaitTimeBeforeForcePacketProcessMS", "Internet", "0", "Force packet processing wait time."),
        new("DFIntClientPacketMaxDelayMs", "Internet", "1", "Maximum client packet delay."),
        new("DFIntRccMaxPayloadSnd", "Internet", "2147483647", "RCC max send payload."),
        new("DFIntCliMaxPayloadRcv", "Internet", "2147483647", "Client max receive payload."),
        new("DFIntCliMaxPayloadSnd", "Internet", "2147483647", "Client max send payload."),
        new("DFIntRccMaxPayloadRcv", "Internet", "2147483647", "RCC max receive payload."),
        new("DFIntCliTcMaxPayloadRcv", "Internet", "2147483647", "Client TC max receive payload."),
        new("DFIntRccTcMaxPayloadRcv", "Internet", "2147483647", "RCC TC max receive payload."),
        new("DFIntCliTcMaxPayloadSnd", "Internet", "2147483647", "Client TC max send payload."),
        new("DFIntRccTcMaxPayloadSnd", "Internet", "2147483647", "RCC TC max send payload."),
        new("DFIntMaxDataPayloadSize", "Internet", "2147483647", "Maximum data payload size."),
        new("DFIntMaxUREPayloadSingleLimit", "Internet", "2147483647", "Maximum single URE payload size."),
        new("DFIntTotalRepPayloadLimit", "Internet", "2147483647", "Maximum replication payload total."),
        new("FFlagLargeReplicatorEnabled7", "Internet", "True", "Enable the large replicator."),
        new("FFlagLargeReplicatorWrite5", "Internet", "True", "Large replicator write path.", true),
        new("FFlagLargeReplicatorRead5", "Internet", "True", "Large replicator read path.", true),
        new("FFlagLargeReplicatorSerializeRead3", "Internet", "True", "Large replicator serialization read.", true),
        new("FFlagLargeReplicatorSerializeWrite3", "Internet", "True", "Large replicator serialization write.", true),
        new("DFIntMegaReplicatorNumParallelTasks", "Internet", "4", "Parallel tasks for the mega replicator.", true),
        new("DFIntNetworkClusterPacketCacheNumParallelTasks", "Internet", "4", "Parallel tasks for the packet cache.", true),
        new("DFIntReplicationDataCacheNumParallelTasks", "Internet", "4", "Parallel tasks for the replication cache.", true),
        new("DFIntNetworkSendRate", "Internet", "60", "Network send rate.", true),
        new("DFIntNetworkSendForceMSAASamples", "Internet", "0", "Network send sample override.", true),
        new("DFIntBandwidthManagerFeedbackInfluxHundredthsPercentage", "Internet", "100", "Bandwidth manager feedback influx percentage."),
        new("DFIntClientPacketMinMicroseconds", "Internet", "1", "Minimum client packet processing time in microseconds."),
        new("DFIntClientPacketExcessMicroseconds", "Internet", "1", "Excess client packet processing time in microseconds."),
        new("DFIntClientPacketMaxFrameMicroseconds", "Internet", "1", "Maximum client packet frame time in microseconds."),
        new("DFIntMaxProcessPacketsJobScaling", "Internet", "10000", "Packet processing job scaling."),
        new("DFIntMaxProcessPacketsStepsAccumulated", "Internet", "0", "Accumulated packet processing steps."),
        new("DFIntMaxProcessPacketsStepsPerCyclic", "Internet", "5000", "Packet processing steps per cycle."),

        // ── Optimizer ───────────────────────────────────────────────
        new("DFIntRuntimeConcurrency", "Optimizer", "7", "Runtime worker concurrency.", true),
        new("FIntTaskSchedulerAutoThreadLimit", "Optimizer", "7", "Auto thread limit for the task scheduler.", true),
        new("DFIntInterpolationNumParallelTasks", "Optimizer", "8", "Parallel tasks for interpolation.", true),
        new("FIntTaskSchedulerAsyncTasksMinimumThreadCount", "Optimizer", "3", "Minimum async task worker count.", true),
        new("FIntLuaGcParallelMinMultiTasks", "Optimizer", "8", "Minimum parallel Lua GC tasks.", true),
        new("FIntSmoothClusterTaskQueueMaxParallelTasks", "Optimizer", "8", "Smooth cluster task queue parallelism.", true),
        new("FFlagDebugCheckRenderThreading", "Optimizer", "True", "Render threading diagnostics."),
        new("FFlagRenderDebugCheckThreading2", "Optimizer", "True", "Render threading diagnostics v2."),
        new("DFIntTaskSchedulerTargetFps", "Optimizer", "240", "Target frame rate for the task scheduler."),
        new("FIntTaskSchedulerTargetFps", "Optimizer", "240", "Alternate target frame rate flag.", true),
        new("DFIntDebugRestrictGCDistance", "Optimizer", "32", "Restrict GC distance.", true),
        new("DFFlagTaskSchedulerAvoidSleep", "Optimizer", "True", "Stop the task scheduler from sleeping between ticks."),
        new("FFlagOptimizeCFrameUpdates4", "Optimizer", "True", "Enable the optimized CFrame update path."),
        new("FFlagOptimizeCFrameUpdatesIC4", "Optimizer", "True", "Enable the optimized inverse CFrame update path."),
        new("DFFlagPerformanceControlEnableMemoryProbing3", "Optimizer", "True", "Enable memory probing performance control."),
        new("DFIntMemoryUtilityCurveBaseHundrethsPercent", "Optimizer", "0", "Memory utility curve base percentage."),
        new("DFIntMemoryUtilityCurveFinalDeltaHundredths", "Optimizer", "1", "Memory utility curve final delta."),
        new("DFIntMemoryUtilityCurveInitialDeltaHundredths", "Optimizer", "1", "Memory utility curve initial delta."),
        new("DFIntMemoryUtilityCurveNumSegments", "Optimizer", "3", "Memory utility curve segment count."),
        new("DFIntMemoryUtilityCurvePenaltyBuffer", "Optimizer", "2000000000", "Memory utility curve penalty buffer."),
        new("DFIntMemoryUtilityCurveSlopeMultiplierHundreths", "Optimizer", "1", "Memory utility curve slope multiplier."),
        new("DFIntMemoryUtilityCurveTotalMemoryReserve", "Optimizer", "102400", "Memory utility curve total memory reserve."),
        new("FFlagDebugDisplayFPS", "Debug", "True", "Display the FPS counter."),
        new("DebugDisplayFPS", "Debug", "True", "Legacy FPS counter flag."),

        // ── Physics ─────────────────────────────────────────────────
        new("DFIntPhysicsReceiveNumParallelTasks", "Physics", "4", "Parallel physics receive tasks.", true),
        new("FIntSimWorldTaskQueueParallelTasks", "Physics", "4", "Simulation world task queue parallelism.", true),
        new("FFlagDebugSimForceAdaptiveTimeStepping", "Physics", "True", "Force adaptive physics time stepping.", true),
        new("DFIntSimTimestepMultiplierDebounceCount", "Physics", "-1", "Physics timestep debounce count.", true),
        new("FFlagDebugSimAdaptiveEnable60HzHumanoids", "Physics", "True", "Adaptive 60 Hz humanoid stepping.", true),
        new("DFIntTimestepArbiterBoundingBoxIntersectionThresholdThou1", "Physics", "900", "Physics timestep arbiter threshold."),
        new("DFIntTimestepArbiterBoundingBoxIntersectionThresholdThou2", "Physics", "900", "Physics timestep arbiter threshold 2."),

        // ── Audio ───────────────────────────────────────────────────
        new("DFFlagEnableSoundPreloading", "Audio", "True", "Preload game sounds."),
        new("DFFlagEnableFmodErrorsTelemetry", "Audio", "False", "FMOD error telemetry."),
        new("DFFlagCollectAudioPluginTelemetry", "Audio", "False", "Audio plugin telemetry."),
        new("DFFlagRccLoadSoundLengthTelemetryEnabled", "Audio", "False", "Sound length telemetry."),

        // ── Telemetry ───────────────────────────────────────────────
        new("DFStringTelemetryV2Url", "Telemetry", "0.0.0.0", "Redirect telemetry endpoint."),
        new("FLogRobloxTelemetry", "Telemetry", "0", "Log Roblox telemetry."),
        new("FFlagEnableTelemetryProtocol", "Telemetry", "False", "Enable telemetry protocol."),
        new("FFlagEnableTelemetryService1", "Telemetry", "False", "Enable telemetry service."),
        new("FFlagPropertiesEnableTelemetry", "Telemetry", "False", "Enable properties telemetry."),
        new("FFlagOpenTelemetryEnabled", "Telemetry", "False", "Enable OpenTelemetry."),
        new("DFFlagGraphicsQualityUsageTelemetry", "Telemetry", "False", "Graphics quality telemetry."),
        new("DFFlagGpuVsCpuBoundTelemetry", "Telemetry", "False", "GPU vs CPU telemetry."),
        new("DFFlagSendRenderFidelityTelemetry", "Telemetry", "False", "Render fidelity telemetry."),
        new("DFFlagReportRenderDistanceTelemetry", "Telemetry", "False", "Render distance telemetry."),
        new("DFFlagReportAssetRequestV1Telemetry", "Telemetry", "False", "Asset request telemetry."),
        new("DFFlagRobloxTelemetryAddDeviceRAMPointsV2", "Telemetry", "False", "Device RAM telemetry."),
        new("DFFlagEnableTelemetryV2FRMStats", "Telemetry", "False", "FRM stats telemetry."),
        new("DFFlagEnableSkipUpdatingGlobalTelemetryInfo2", "Telemetry", "False", "Global telemetry info."),
        new("DFFlagEmitSafetyTelemetryInCallbackEnable", "Telemetry", "False", "Safety telemetry."),
        new("DFFlagRobloxTelemetryV2PointEncoding", "Telemetry", "False", "Telemetry encoding."),
        new("DFFlagDSTelemetryV2ReplaceSeparator", "Telemetry", "False", "Telemetry separator."),
        new("FFlagAdServiceEnabled", "Telemetry", "False", "Enable Roblox ads service."),
        new("FFlagEnableSponsoredAdsGameCarouselTooltip3", "Telemetry", "False", "Sponsored game carousel."),
        new("FFlagLuaAppSponsoredGridTiles", "Telemetry", "False", "Sponsored grid tiles."),
        new("FFlagEnableSponsoredAdsPerTileTooltipExperienceFooter", "Telemetry", "False", "Sponsored ads per-tile experience footer."),
        new("FFlagEnableSponsoredAdsSeeAllGamesListTooltip", "Telemetry", "False", "Sponsored ads see-all games list tooltip."),
        new("FFlagEnableSponsoredTooltipForAvatarCatalog2", "Telemetry", "False", "Sponsored tooltip for the avatar catalog."),
        new("FStringTencentAuthPath", "Telemetry", "/tencent/", "Tencent authentication path."),
        new("DFFlagPolicyServiceReportIsNotSubjectToChinaPolicies", "Telemetry", "True", "Bypass China policy reporting."),

        // ── Memory/Cache ────────────────────────────────────────────
        new("DFIntFileCacheReserveSize", "Memory/Cache", "1036372536", "Reserve size for the file cache.", true),
        new("DFIntHttpCacheCleanScheduleAfterMs", "Memory/Cache", "1036372536", "HTTP cache cleaning schedule.", true),
        new("DFIntMemCacheMaxCapacityMB", "Memory/Cache", "1024", "Maximum memory cache capacity in MB.", true),
        new("DFIntThirdPartyInMemoryCacheCapacity", "Memory/Cache", "1036372536", "Third-party in-memory cache capacity.", true),
        new("DFFlagEnableMeshPreloading2", "Memory/Cache", "True", "Preload meshes."),
        new("DFFlagEnableTexturePreloading", "Memory/Cache", "True", "Preload textures."),
        new("DFFlagTeleportClientAssetPreloadingEnabled9", "Memory/Cache", "True", "Preload assets on teleport."),
        new("DFIntNumAssetsMaxToPreload", "Memory/Cache", "2147483647", "Maximum assets to preload."),
        new("FFlagPreloadAllFonts", "Memory/Cache", "True", "Preload all fonts."),
        new("FFlagPreloadTextureItemsOption4", "Memory/Cache", "True", "Preload texture items."),
        new("FFlagClearCacheableContentProviderOnGameLaunch", "Memory/Cache", "True", "Clear cacheable content on launch."),

        // ── Avatar/Character ────────────────────────────────────────
        new("DFIntLCCageDeformLimit", "Avatar/Character", "0", "Layered clothing cage deform limit."),
        new("FFlagEnablePlayerNamesEnabledSetting", "Avatar/Character", "True", "Enable the player names setting."),

        // ── Security ────────────────────────────────────────────────
        new("FFlagReconnectDisabled", "Security", "True", "Disable automatic reconnect."),
        new("FStringReconnectDisabledReason", "Security", "Disconnected by Masterstrap", "Message shown when reconnect is disabled."),

        // ── Other / UI ──────────────────────────────────────────────
        new("FIntRobloxGuiBlurIntensity", "Other", "0", "Roblox GUI background blur intensity."),
        new("FIntCameraMaxZoomDistance", "Other", "2147483647", "Maximum camera zoom distance."),
        new("DFIntCanHideGuiGroupId", "Other", "32380007", "Hide GUI group id."),
        new("FFlagEnableInGameMenuChrome", "Other", "True", "Enable in-game menu chrome."),
        new("FStringGetPlayerImageDefaultTimeout", "Other", "1", "Timeout for player image fetching.")
    ];

    private static readonly Dictionary<string, MasterFlagDefinition> ByKey =
        All.GroupBy(d => d.Key).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    private static readonly string[] GraphicsKeywords =
    [
        "Rendering", "Render", "Texture", "Shader", "Graphics", "Grass", "Shadow", "Sky", "PostFx", "PostEffects",
        "DPIScale", "FRMQuality", "MSAA", "CSG", "Lighting", "Terrain", "Particle", "Voxel", "Fullscreen", "FPS",
        "DisplayFPS", "Viewport", "Material", "Bloom", "Glass", "Quality", "Mip", "Cloud", "DRS", "Vulkan", "OpenGL",
        "D3D", "Direct3D", "Bright"
    ];

    private static readonly string[] InternetKeywords =
    [
        "Network", "Packet", "Replicator", "Payload", "Bandwidth", "RakNet", "SignalR", "MTU", "SendRate", "Replication",
        "ClusterPacket", "HttpCache", "Remote"
    ];

    private static readonly string[] OptimizerKeywords =
    [
        "TaskScheduler", "RuntimeConcurrency", "ParallelTasks", "MultiTasks", "Thread", "TaskQueue", "Latency", "Scheduler",
        "Async", "Concurrency"
    ];

    private static readonly string[] PhysicsKeywords = ["Physics", "Sim", "Humanoid", "Timestep", "Mechanism"];
    private static readonly string[] AudioKeywords = ["Audio", "Sound", "Voice", "Fmod"];
    private static readonly string[] TelemetryKeywords = ["Telemetry", "Analytics", "AdService", "Ads", "Tencent", "Policy", "Tracking", "Sponsored"];
    private static readonly string[] DebugKeywords = ["Debug", "MicroProfiler", "Crash", "Visualizer"];
    private static readonly string[] MemoryKeywords = ["Memory", "MemCache", "Cache", "GC", "Alloc", "Preload", "Reserve"];
    private static readonly string[] AvatarKeywords = ["Avatar", "Character", "LuaApp", "Layered", "PlayerNames", "Cage", "Anim", "Rig"];
    private static readonly string[] SecurityKeywords = ["Security", "Trust", "Cert", "Auth", "Reconnect", "Credential"];

    public static MasterFlagDefinition? Find(string key)
        => ByKey.TryGetValue(key, out var def) ? def : null;

    public static string GetCategory(string key)
    {
        if (ByKey.TryGetValue(key, out var def))
            return def.Category;

        string k = key;
        if (GraphicsKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Graphics";
        if (InternetKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Internet";
        if (OptimizerKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Optimizer";
        if (PhysicsKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Physics";
        if (AudioKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Audio";
        if (TelemetryKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Telemetry";
        if (MemoryKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Memory/Cache";
        if (AvatarKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Avatar/Character";
        if (SecurityKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Security";
        if (DebugKeywords.Any(w => k.Contains(w, StringComparison.OrdinalIgnoreCase)))
            return "Debug";
        return "Other";
    }
}

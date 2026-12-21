// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

namespace Froststrap.FastFlags;

/// <summary>
/// Masterstrap "FastFlag Settings" preset builder and persistence helper.
/// Every option exposed there is available here for free.
/// </summary>
internal static class MasterFastFlagSettings
{
    public static readonly IReadOnlyList<string> ProcessorOptions =
        ["Automatic", "1", "2", "3", "4", "6", "8", "10", "12", "16", "32", "64"];

    public static readonly IReadOnlyList<string> AsyncThreadOptions =
        ["Automatic", "1", "2", "3", "4", "6", "8", "12", "16"];

    public static readonly IReadOnlyList<string> DynamicResolutionOptions =
        ["Default", "240p", "360p", "480p", "720p", "1080p", "2K", "4K"];

    public static readonly IReadOnlyList<string> LightingOptions =
        ["Default", "Voxel", "ShadowMap", "Future", "Unified"];

    public static readonly IReadOnlyList<string> RenderApiOptions =
        ["Auto", "D3D11", "Vulkan", "OpenGL"];

    public static readonly IReadOnlyList<string> TextureSkippingOptions =
        ["Default", "3", "8", "16"];

    public static readonly IReadOnlyList<string> GamePresets =
    [
        "All Game Lite", "All Game Balanced", "All Game Performance", "All Game Ultra",
        "All Game Ultra No Texture", "All Game Best Desync",
        "Rivals", "The Strongest Battlegrounds", "Blox Fruits", "Volleyball Legends",
        "Volleyball 4.2", "Blade Ball", "Cyan: Volleyball Rivals", "Blue Lock Rivals",
        "BedWars", "Jujutsu Shenanigans", "Boxing Beta", "Touch Football", "TPS Street Soccer",
        "Sailor Piece", "Attack on Titan", "Massacre", "Die of Death", "Timebomb Duels",
        "Murder Mystery 2", "JailBreak", "Da Hood", "Forsaken", "Prison Life", "Pure Soccer"
    ];

    public static readonly IReadOnlyList<string> ResolutionOptions =
        ["Default", "696x392", "768x432", "852x480", "960x540", "1096x616", "1152x648",
         "1280x720", "1440x810", "1536x864", "1920x1080", "2560x1440", "3840x2160"];

    private static readonly string[] PayloadFlags =
    [
        "DFIntRccMaxPayloadSnd", "DFIntCliMaxPayloadRcv", "DFIntCliMaxPayloadSnd",
        "DFIntRccMaxPayloadRcv", "DFIntCliTcMaxPayloadRcv", "DFIntRccTcMaxPayloadRcv",
        "DFIntCliTcMaxPayloadSnd", "DFIntRccTcMaxPayloadSnd", "DFIntMaxDataPayloadSize",
        "DFIntMaxUREPayloadSingleLimit", "DFIntTotalRepPayloadLimit"
    ];

    private static readonly string[] TelemetryFlags =
    [
        "FFlagEnableTelemetryProtocol", "DFFlagGraphicsQualityUsageTelemetry",
        "DFFlagGpuVsCpuBoundTelemetry", "DFFlagSendRenderFidelityTelemetry",
        "DFFlagReportRenderDistanceTelemetry", "DFFlagCollectAudioPluginTelemetry",
        "DFFlagEnableFmodErrorsTelemetry", "DFFlagRccLoadSoundLengthTelemetryEnabled",
        "DFFlagReportAssetRequestV1Telemetry", "DFFlagRobloxTelemetryAddDeviceRAMPointsV2",
        "DFFlagEnableTelemetryV2FRMStats", "DFFlagEnableSkipUpdatingGlobalTelemetryInfo2",
        "DFFlagEmitSafetyTelemetryInCallbackEnable", "DFFlagRobloxTelemetryV2PointEncoding",
        "DFFlagDSTelemetryV2ReplaceSeparator", "FFlagEnableTelemetryService1",
        "FFlagPropertiesEnableTelemetry", "FFlagOpenTelemetryEnabled"
    ];

    private static readonly string[] CpuFlags =
    [
        "DFIntRuntimeConcurrency", "FIntTaskSchedulerAutoThreadLimit",
        "DFIntInterpolationNumParallelTasks", "DFIntMegaReplicatorNumParallelTasks",
        "DFIntNetworkClusterPacketCacheNumParallelTasks", "DFIntReplicationDataCacheNumParallelTasks",
        "FIntLuaGcParallelMinMultiTasks", "FIntSmoothClusterTaskQueueMaxParallelTasks",
        "DFIntPhysicsReceiveNumParallelTasks", "FIntSimWorldTaskQueueParallelTasks"
    ];

    private static readonly string[] LightingFlags =
    [
        "DFFlagDebugRenderForceTechnologyVoxel", "FFlagDebugForceFutureIsBrightPhase2",
        "FFlagDebugForceFutureIsBrightPhase3", "FFlagRenderUnifiedLighting14"
    ];

    private static readonly string[] RenderApiFlags =
    [
        "FFlagDebugGraphicsPreferD3D11", "FFlagDebugGraphicsPreferVulkan",
        "FFlagDebugGraphicsPreferOpenGL", "FFlagDebugGraphicsDisableDirect3D11"
    ];

    public static bool IsOn(IReadOnlyDictionary<string, string> state, string key)
        => state.TryGetValue(key, out string? value)
           && (string.Equals(value, "True", StringComparison.OrdinalIgnoreCase)
               || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
               || value == "1");

    public static string Get(IReadOnlyDictionary<string, string> state, string key, string fallback)
        => state.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value) ? value : fallback;

    public static bool IsOn(string key)
    {
        var state = App.Settings.Prop.MasterFastFlagSettings;
        return IsOn(state, key);
    }

    public static string Get(string key, string fallback)
    {
        var state = App.Settings.Prop.MasterFastFlagSettings;
        return Get(state, key, fallback);
    }

    public static void Set(string key, string value)
    {
        var state = App.Settings.Prop.MasterFastFlagSettings;
        if (state.TryGetValue(key, out string? existing) && existing == value)
            return;

        state[key] = value;
        App.Settings.Save();
        Apply();
    }

    public static void SetCombo(string key, string value)
        => Set(key, string.IsNullOrWhiteSpace(value) ? "Automatic" : value);

    public static void SetToggle(string key, bool value)
        => Set(key, value ? "True" : "False");

    public static Dictionary<string, string> BuildPresets(IReadOnlyDictionary<string, string> state)
    {
        var f = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        string cpuTag = Get(state, "FFSForceLogicalProcessorsCombo", "Automatic");
        if (cpuTag != "Automatic" && int.TryParse(cpuTag, out int cores))
        {
            int tl = Math.Max(cores - 1, 1);
            f["DFIntRuntimeConcurrency"] = tl.ToString();
            f["FIntTaskSchedulerAutoThreadLimit"] = tl.ToString();
            f["DFIntInterpolationNumParallelTasks"] = cores.ToString();
            f["DFIntMegaReplicatorNumParallelTasks"] = cores.ToString();
            f["DFIntNetworkClusterPacketCacheNumParallelTasks"] = cores.ToString();
            f["DFIntReplicationDataCacheNumParallelTasks"] = cores.ToString();
            f["FIntLuaGcParallelMinMultiTasks"] = cores.ToString();
            f["FIntSmoothClusterTaskQueueMaxParallelTasks"] = cores.ToString();
            f["DFIntPhysicsReceiveNumParallelTasks"] = cores.ToString();
            f["FIntSimWorldTaskQueueParallelTasks"] = cores.ToString();
        }

        string asyncTag = Get(state, "FFSForceAsyncThreadsCombo", "Automatic");
        if (asyncTag != "Automatic" && int.TryParse(asyncTag, out int asyncCores))
            f["FIntTaskSchedulerAsyncTasksMinimumThreadCount"] = Math.Max(asyncCores - 1, 1).ToString();

        if (IsOn(state, "FFSHyperThreadingToggle"))
        {
            f["FFlagDebugCheckRenderThreading"] = "True";
            f["FFlagRenderDebugCheckThreading2"] = "True";
        }

        if (IsOn(state, "FFSAvoidSleepToggle"))
            f["DFFlagTaskSchedulerAvoidSleep"] = "True";

        if (IsOn(state, "FFSOptimizeCFrameToggle"))
        {
            f["FFlagOptimizeCFrameUpdates4"] = "True";
            f["FFlagOptimizeCFrameUpdatesIC4"] = "True";
        }

        if (IsOn(state, "FFSMemoryProbingToggle"))
        {
            f["DFFlagPerformanceControlEnableMemoryProbing3"] = "True";
            f["DFIntMemoryUtilityCurveBaseHundrethsPercent"] = "0";
            f["DFIntMemoryUtilityCurveFinalDeltaHundredths"] = "1";
            f["DFIntMemoryUtilityCurveInitialDeltaHundredths"] = "1";
            f["DFIntMemoryUtilityCurveNumSegments"] = "3";
            f["DFIntMemoryUtilityCurvePenaltyBuffer"] = "2000000000";
            f["DFIntMemoryUtilityCurveSlopeMultiplierHundreths"] = "1";
            f["DFIntMemoryUtilityCurveTotalMemoryReserve"] = "102400";
        }

        if (IsOn(state, "FFSEnableGraySkyToggle"))
            f["FFlagDebugSkyGray"] = "True";

        if (IsOn(state, "FFSFixDisplayScalingToggle"))
            f["DFFlagDisableDPIScale"] = "True";

        if (IsOn(state, "FFSLowPolyMeshesToggle"))
        {
            f["DFIntCSGLevelOfDetailSwitchingDistance"] = "0";
            f["DFIntCSGLevelOfDetailSwitchingDistanceL12"] = "0";
            f["DFIntCSGLevelOfDetailSwitchingDistanceL23"] = "0";
            f["DFIntCSGLevelOfDetailSwitchingDistanceL34"] = "0";
        }

        string dr = Get(state, "FFSDynamicResCombo", "Default");
        if (dr != "Default")
        {
            string? kp = dr switch
            {
                "240p" => "30", "360p" => "77", "480p" => "230", "720p" => "410",
                "1080p" => "922", "2K" => "2074", "4K" => "3686", _ => null
            };
            if (kp != null)
            {
                f["DFIntDebugDynamicRenderKiloPixels"] = kp;
                f["FFlagRenderDynamicResolutionScale12"] = "True";
            }
        }

        switch (Get(state, "FFSLightingCombo", "Default"))
        {
            case "Voxel": f["DFFlagDebugRenderForceTechnologyVoxel"] = "True"; break;
            case "ShadowMap": f["FFlagDebugForceFutureIsBrightPhase2"] = "True"; break;
            case "Future": f["FFlagDebugForceFutureIsBrightPhase3"] = "True"; break;
            case "Unified": f["FFlagRenderUnifiedLighting14"] = "True"; break;
        }

        switch (Get(state, "FFSRenderApiCombo", "Auto"))
        {
            case "D3D11":
                f["FFlagDebugGraphicsPreferD3D11"] = "True";
                break;
            case "Vulkan":
                f["FFlagDebugGraphicsPreferVulkan"] = "True";
                f["FFlagDebugGraphicsDisableDirect3D11"] = "True";
                break;
            case "OpenGL":
                f["FFlagDebugGraphicsPreferOpenGL"] = "True";
                f["FFlagDebugGraphicsDisableDirect3D11"] = "True";
                break;
        }

        if (IsOn(state, "FFSDisableShadowsToggle"))
        {
            f["FIntRenderShadowIntensity"] = "0";
            f["DFFlagDebugPauseVoxelizer"] = "True";
            f["FIntRenderShadowmapBias"] = "-1";
        }

        if (IsOn(state, "FFSDisablePostFxToggle"))
            f["FFlagDisablePostFx"] = "True";

        if (IsOn(state, "FFSDisableTerrainToggle"))
            f["FIntTerrainArraySliceSize"] = "0";

        if (IsOn(state, "FFSLessLagToggle"))
        {
            f["DFIntBandwidthManagerApplicationDefaultBps"] = "796850000";
            f["DFIntBandwidthManagerDataSenderMaxWorkCatchupMs"] = "5";
            f["DFIntBandwidthManagerFeedbackInfluxHundredthsPercentage"] = "100";
        }

        if (IsOn(state, "FFSNoPayloadLimitToggle"))
            foreach (string pf in PayloadFlags)
                f[pf] = "2147483647";

        if (IsOn(state, "FFSLargeReplicatorToggle"))
        {
            f["FFlagLargeReplicatorEnabled7"] = "True";
            f["FFlagLargeReplicatorWrite5"] = "True";
            f["FFlagLargeReplicatorRead5"] = "True";
            f["FFlagLargeReplicatorSerializeRead3"] = "True";
            f["FFlagLargeReplicatorSerializeWrite3"] = "True";
        }

        if (IsOn(state, "FFSBetterPacketToggle"))
        {
            f["DFIntNetworkStopProducingPacketsToProcessThresholdMs"] = "0";
            f["DFIntMaxWaitTimeBeforeForcePacketProcessMS"] = "0";
            f["DFIntClientPacketMaxDelayMs"] = "1";
            f["DFIntClientPacketMinMicroseconds"] = "1";
            f["DFIntClientPacketExcessMicroseconds"] = "1";
            f["DFIntClientPacketMaxFrameMicroseconds"] = "1";
            f["DFIntMaxProcessPacketsJobScaling"] = "10000";
            f["DFIntMaxProcessPacketsStepsAccumulated"] = "0";
            f["DFIntMaxProcessPacketsStepsPerCyclic"] = "5000";
        }

        if (IsOn(state, "FFSDisableTelemetryToggle"))
        {
            f["DFStringTelemetryV2Url"] = "0.0.0.0";
            foreach (string tf in TelemetryFlags)
                f[tf] = "False";
            f["FLogRobloxTelemetry"] = "0";
        }

        if (IsOn(state, "FFSDisableAdsToggle"))
        {
            f["FFlagAdServiceEnabled"] = "False";
            f["FFlagEnableSponsoredAdsGameCarouselTooltip3"] = "False";
            f["FFlagLuaAppSponsoredGridTiles"] = "False";
            f["FFlagEnableSponsoredAdsPerTileTooltipExperienceFooter"] = "False";
            f["FFlagEnableSponsoredAdsSeeAllGamesListTooltip"] = "False";
            f["FFlagEnableSponsoredTooltipForAvatarCatalog2"] = "False";
        }

        if (IsOn(state, "FFSBlockTencentToggle"))
        {
            f["FStringTencentAuthPath"] = "/tencent/";
            f["DFFlagPolicyServiceReportIsNotSubjectToChinaPolicies"] = "True";
        }

        if (IsOn(state, "FFSNoGuiBlurToggle"))
            f["FIntRobloxGuiBlurIntensity"] = "0";

        if (IsOn(state, "FFSUnlimitedZoomToggle"))
            f["FIntCameraMaxZoomDistance"] = "2147483647";

        if (IsOn(state, "FFSCustomDisconnectToggle"))
        {
            f["FFlagReconnectDisabled"] = "True";
            f["FStringReconnectDisabledReason"] = Get(state, "FFSCustomDisconnectText", "Disconnected by HoleStrap");
        }

        // ── Optimizer toolbox (Masterstrap 3.4.x) ─────────────────────
        if (IsOn(state, "FFSBiggerCacheToggle"))
        {
            f["DFIntFileCacheReserveSize"] = "1036372536";
            f["DFIntHttpCacheCleanScheduleAfterMs"] = "1036372536";
            f["DFIntMemCacheMaxCapacityMB"] = "1024";
            f["DFIntThirdPartyInMemoryCacheCapacity"] = "1036372536";
        }

        if (IsOn(state, "FFSPreloadToggle"))
        {
            f["FFlagEnableMeshPreloading2"] = "True";
            f["FFlagEnableTexturePreloading"] = "True";
            f["FFlagTeleportClientAssetPreloadingEnabled9"] = "True";
            f["DFIntNumAssetsMaxToPreload"] = "2147483647";
            f["FFlagPreloadAllFonts"] = "True";
            f["FFlagPreloadTextureItemsOption4"] = "True";
        }

        if (IsOn(state, "FFSFasterLoadingToggle"))
        {
            f["FFlagEnableMeshPreloading2"] = "True";
            f["FFlagEnableTexturePreloading"] = "True";
            f["FFlagTeleportClientAssetPreloadingEnabled9"] = "True";
            f["FFlagPreloadAllFonts"] = "True";
            f["FFlagClearCacheableContentProviderOnGameLaunch"] = "True";
        }

        if (IsOn(state, "FFSNoLayeredClothingToggle"))
            f["DFIntLCCageDeformLimit"] = "0";

        if (IsOn(state, "FFSRemoveParticlesToggle"))
        {
            f["FFlagFixOutdatedParticles2"] = "False";
            f["FFlagFixOutdatedTimeScaleParticles"] = "False";
            f["FFlagFixParticleAttachmentCulling"] = "False";
            f["FFlagFixParticleEmissionBias2"] = "False";
        }

        if (IsOn(state, "FFSMinimalRenderingToggle"))
        {
            f["FFlagDisablePostFx"] = "True";
            f["FIntTerrainArraySliceSize"] = "0";
            f["FFlagDebugDisableOTAMaterialTexture"] = "True";
            f["FFlagDebugRenderingSetDeterministic"] = "True";
        }

        if (IsOn(state, "FFSFasterSpeedPhysicsToggle"))
        {
            f["FFlagDebugSimForceAdaptiveTimeStepping"] = "True";
            f["DFIntSimTimestepMultiplierDebounceCount"] = "-1";
            f["FFlagDebugSimAdaptiveEnable60HzHumanoids"] = "True";
            f["DFIntTimestepArbiterBoundingBoxIntersectionThresholdThou1"] = "900";
            f["DFIntTimestepArbiterBoundingBoxIntersectionThresholdThou2"] = "900";
        }

        if (IsOn(state, "FFSPlayerNamesToggle"))
            f["FFlagEnablePlayerNamesEnabledSetting"] = "True";

        string skip = Get(state, "FFSTextureSkippingCombo", "Default");
        if (skip != "Default" && int.TryParse(skip, out int skipMips))
        {
            f["FIntDebugTextureManagerSkipMips"] = skipMips.ToString();
            f["DFIntDebugTextureManagerSkipMips"] = skipMips.ToString();
            f["TM2SkipMipsForUnstreamable2"] = "True";

            // Maximum texture stripping: no textures, only flat colours remain.
            if (skipMips >= 16)
            {
                f["DFFlagTextureQualityOverrideEnabled"] = "True";
                f["DFIntTextureQualityOverride"] = "0";
                f["FFlagDebugDisableOTAMaterialTexture"] = "True";
                f["DFIntTextureCompositorActiveJobs"] = "0";
                f["FIntRenderTextureProcessingBudgetMilliseconds"] = "0";
                f["FIntRenderTextureTotalBudgetCount"] = "0";
            }
        }

        return f;
    }

    public static List<string> BuildRemovals(IReadOnlyDictionary<string, string> state)
    {
        var remove = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (Get(state, "FFSForceLogicalProcessorsCombo", "Automatic") == "Automatic")
            remove.UnionWith(CpuFlags);
        if (Get(state, "FFSForceAsyncThreadsCombo", "Automatic") == "Automatic")
            remove.Add("FIntTaskSchedulerAsyncTasksMinimumThreadCount");
        if (Get(state, "FFSDynamicResCombo", "Default") == "Default")
            remove.UnionWith(["DFIntDebugDynamicRenderKiloPixels", "FFlagRenderDynamicResolutionScale12"]);
        if (Get(state, "FFSLightingCombo", "Default") == "Default")
            remove.UnionWith(LightingFlags);
        if (Get(state, "FFSRenderApiCombo", "Auto") == "Auto")
            remove.UnionWith(RenderApiFlags);
        if (!IsOn(state, "FFSHyperThreadingToggle"))
            remove.UnionWith(["FFlagDebugCheckRenderThreading", "FFlagRenderDebugCheckThreading2"]);
        if (!IsOn(state, "FFSAvoidSleepToggle"))
            remove.Add("DFFlagTaskSchedulerAvoidSleep");
        if (!IsOn(state, "FFSOptimizeCFrameToggle"))
            remove.UnionWith(["FFlagOptimizeCFrameUpdates4", "FFlagOptimizeCFrameUpdatesIC4"]);
        if (!IsOn(state, "FFSMemoryProbingToggle"))
            remove.UnionWith(["DFFlagPerformanceControlEnableMemoryProbing3", "DFIntMemoryUtilityCurveBaseHundrethsPercent",
                "DFIntMemoryUtilityCurveFinalDeltaHundredths", "DFIntMemoryUtilityCurveInitialDeltaHundredths",
                "DFIntMemoryUtilityCurveNumSegments", "DFIntMemoryUtilityCurvePenaltyBuffer",
                "DFIntMemoryUtilityCurveSlopeMultiplierHundreths", "DFIntMemoryUtilityCurveTotalMemoryReserve"]);
        if (!IsOn(state, "FFSEnableGraySkyToggle"))
            remove.Add("FFlagDebugSkyGray");
        if (!IsOn(state, "FFSFixDisplayScalingToggle"))
            remove.Add("DFFlagDisableDPIScale");
        if (!IsOn(state, "FFSLowPolyMeshesToggle"))
            remove.UnionWith(["DFIntCSGLevelOfDetailSwitchingDistance", "DFIntCSGLevelOfDetailSwitchingDistanceL12",
                "DFIntCSGLevelOfDetailSwitchingDistanceL23", "DFIntCSGLevelOfDetailSwitchingDistanceL34"]);
        if (!IsOn(state, "FFSDisableShadowsToggle"))
            remove.UnionWith(["FIntRenderShadowIntensity", "DFFlagDebugPauseVoxelizer", "FIntRenderShadowmapBias"]);
        if (!IsOn(state, "FFSDisablePostFxToggle"))
            remove.Add("FFlagDisablePostFx");
        if (!IsOn(state, "FFSDisableTerrainToggle"))
            remove.Add("FIntTerrainArraySliceSize");
        if (!IsOn(state, "FFSLessLagToggle"))
            remove.UnionWith(["DFIntBandwidthManagerApplicationDefaultBps", "DFIntBandwidthManagerDataSenderMaxWorkCatchupMs",
                "DFIntBandwidthManagerFeedbackInfluxHundredthsPercentage"]);
        if (!IsOn(state, "FFSNoPayloadLimitToggle"))
            remove.UnionWith(PayloadFlags);
        if (!IsOn(state, "FFSLargeReplicatorToggle"))
            remove.UnionWith(["FFlagLargeReplicatorEnabled7", "FFlagLargeReplicatorWrite5", "FFlagLargeReplicatorRead5",
                "FFlagLargeReplicatorSerializeRead3", "FFlagLargeReplicatorSerializeWrite3"]);
        if (!IsOn(state, "FFSBetterPacketToggle"))
            remove.UnionWith(["DFIntNetworkStopProducingPacketsToProcessThresholdMs", "DFIntMaxWaitTimeBeforeForcePacketProcessMS", "DFIntClientPacketMaxDelayMs",
                "DFIntClientPacketMinMicroseconds", "DFIntClientPacketExcessMicroseconds", "DFIntClientPacketMaxFrameMicroseconds",
                "DFIntMaxProcessPacketsJobScaling", "DFIntMaxProcessPacketsStepsAccumulated", "DFIntMaxProcessPacketsStepsPerCyclic"]);
        if (!IsOn(state, "FFSDisableTelemetryToggle"))
        {
            remove.Add("DFStringTelemetryV2Url");
            remove.UnionWith(TelemetryFlags);
            remove.Add("FLogRobloxTelemetry");
        }
        if (!IsOn(state, "FFSDisableAdsToggle"))
            remove.UnionWith(["FFlagAdServiceEnabled", "FFlagEnableSponsoredAdsGameCarouselTooltip3", "FFlagLuaAppSponsoredGridTiles",
                "FFlagEnableSponsoredAdsPerTileTooltipExperienceFooter", "FFlagEnableSponsoredAdsSeeAllGamesListTooltip",
                "FFlagEnableSponsoredTooltipForAvatarCatalog2"]);
        if (!IsOn(state, "FFSBlockTencentToggle"))
            remove.UnionWith(["FStringTencentAuthPath", "DFFlagPolicyServiceReportIsNotSubjectToChinaPolicies"]);
        if (!IsOn(state, "FFSNoGuiBlurToggle"))
            remove.Add("FIntRobloxGuiBlurIntensity");
        if (!IsOn(state, "FFSUnlimitedZoomToggle"))
            remove.Add("FIntCameraMaxZoomDistance");
        if (!IsOn(state, "FFSCustomDisconnectToggle"))
            remove.UnionWith(["FFlagReconnectDisabled", "FStringReconnectDisabledReason"]);

        if (!IsOn(state, "FFSBiggerCacheToggle"))
            remove.UnionWith(["DFIntFileCacheReserveSize", "DFIntHttpCacheCleanScheduleAfterMs", "DFIntMemCacheMaxCapacityMB", "DFIntThirdPartyInMemoryCacheCapacity"]);
        if (!IsOn(state, "FFSPreloadToggle"))
            remove.UnionWith(["FFlagEnableMeshPreloading2", "FFlagEnableTexturePreloading", "FFlagTeleportClientAssetPreloadingEnabled9", "DFIntNumAssetsMaxToPreload", "FFlagPreloadAllFonts", "FFlagPreloadTextureItemsOption4"]);
        if (!IsOn(state, "FFSFasterLoadingToggle"))
            remove.UnionWith(["FFlagClearCacheableContentProviderOnGameLaunch"]);
        if (!IsOn(state, "FFSNoLayeredClothingToggle"))
            remove.Add("DFIntLCCageDeformLimit");
        if (!IsOn(state, "FFSRemoveParticlesToggle"))
            remove.UnionWith(["FFlagFixOutdatedParticles2", "FFlagFixOutdatedTimeScaleParticles", "FFlagFixParticleAttachmentCulling", "FFlagFixParticleEmissionBias2"]);
        if (!IsOn(state, "FFSMinimalRenderingToggle"))
            remove.UnionWith(["FFlagDebugDisableOTAMaterialTexture", "FFlagDebugRenderingSetDeterministic"]);
        if (!IsOn(state, "FFSFasterSpeedPhysicsToggle"))
            remove.UnionWith(["FFlagDebugSimForceAdaptiveTimeStepping", "DFIntSimTimestepMultiplierDebounceCount", "FFlagDebugSimAdaptiveEnable60HzHumanoids",
                "DFIntTimestepArbiterBoundingBoxIntersectionThresholdThou1", "DFIntTimestepArbiterBoundingBoxIntersectionThresholdThou2"]);
        if (!IsOn(state, "FFSPlayerNamesToggle"))
            remove.Add("FFlagEnablePlayerNamesEnabledSetting");
        if (Get(state, "FFSTextureSkippingCombo", "Default") == "Default")
            remove.UnionWith(["FIntDebugTextureManagerSkipMips", "DFIntDebugTextureManagerSkipMips", "TM2SkipMipsForUnstreamable2"]);
        if (Get(state, "FFSTextureSkippingCombo", "Default") != "16")
            remove.UnionWith(["DFFlagTextureQualityOverrideEnabled", "DFIntTextureQualityOverride", "DFIntTextureCompositorActiveJobs",
                "FIntRenderTextureProcessingBudgetMilliseconds", "FIntRenderTextureTotalBudgetCount"]);

        return remove.ToList();
    }

    public static void ApplyGamePreset(string preset)
    {
        if (string.IsNullOrWhiteSpace(preset) || App.FastFlags is null)
            return;

        string name = preset.Trim();
        bool isLite = name.Contains("Lite", StringComparison.OrdinalIgnoreCase);
        bool isBalanced = name.Contains("Balanced", StringComparison.OrdinalIgnoreCase);
        bool isUltra = name.Contains("Ultra", StringComparison.OrdinalIgnoreCase);
        bool isNoTexture = name.Contains("No Texture", StringComparison.OrdinalIgnoreCase);
        bool isDesync = name.Contains("Desync", StringComparison.OrdinalIgnoreCase);
        bool isPerf = name.Contains("Performance", StringComparison.OrdinalIgnoreCase) || (!isLite && !isBalanced);

        var state = App.Settings.Prop.MasterFastFlagSettings;

        // Start from a sane profile based on the preset family.
        state["FFSLessLagToggle"] = "True";
        state["FFSBetterPacketToggle"] = isLite ? "False" : "True";
        state["FFSNoPayloadLimitToggle"] = isLite ? "False" : "True";
        state["FFSLargeReplicatorToggle"] = isLite ? "False" : "True";
        state["FFSPreloadToggle"] = isLite ? "False" : "True";
        state["FFSBiggerCacheToggle"] = isLite ? "False" : "True";
        state["FFSFasterLoadingToggle"] = "True";
        state["FFSRemoveParticlesToggle"] = isLite ? "False" : "True";
        state["FFSDisableShadowsToggle"] = isLite ? "False" : "True";
        state["FFSDisablePostFxToggle"] = isLite ? "False" : "True";
        state["FFSDisableTerrainToggle"] = isLite ? "False" : "True";
        state["FFSMinimalRenderingToggle"] = isLite ? "False" : "True";
        state["FFSNoLayeredClothingToggle"] = isBalanced ? "False" : "True";
        state["FFSRemoveParticlesToggle"] = isLite ? "False" : "True";
        state["FFSDisableTelemetryToggle"] = "True";
        state["FFSDisableAdsToggle"] = "True";
        state["FFSNoGuiBlurToggle"] = "True";
        state["FFSDynamicResCombo"] = isLite ? "720p" : (isBalanced ? "720p" : "480p");
        state["FFSTextureSkippingCombo"] = isNoTexture ? "16" : (isPerf ? "8" : "Default");
        state["FFSFasterSpeedPhysicsToggle"] = (isDesync || isUltra) ? "True" : "False";
        state["FFSPlayerNamesToggle"] = isPerf ? "True" : "False";

        int cores = Math.Max(Environment.ProcessorCount, 2);
        string cpu = cores >= 16 ? "16" : cores >= 12 ? "12" : cores >= 8 ? "8" : cores >= 6 ? "6" : cores >= 4 ? "4" : "2";
        state["FFSForceLogicalProcessorsCombo"] = isLite ? "Automatic" : cpu;
        state["FFSForceAsyncThreadsCombo"] = isLite ? "Automatic" : Math.Min(cores, 8).ToString();

        App.Settings.Save();
        Apply();

        // Extra FFlags for specific profiles.
        App.FastFlags.suspendUndoSnapshot = true;
        try
        {
            if (isPerf)
            {
                App.FastFlags.Prop["FFlagDebugForceDisableShadows"] = "True";
                App.FastFlags.Prop["FFlagDebugDisplayFPS"] = "True";
                App.FastFlags.Prop["DebugDisplayFPS"] = "True";
                App.FastFlags.Prop["DFIntDebugFRMQualityLevelOverride"] = isUltra ? "1" : "3";
            }
            if (isNoTexture)
            {
                App.FastFlags.Prop["DFFlagTextureQualityOverrideEnabled"] = "True";
                App.FastFlags.Prop["DFIntTextureQualityOverride"] = "0";
                App.FastFlags.Prop["FFlagDebugDisableOTAMaterialTexture"] = "True";
                App.FastFlags.Prop["FIntDebugTextureManagerSkipMips"] = "16";
                App.FastFlags.Prop["DFIntDebugTextureManagerSkipMips"] = "16";
            }
            if (isDesync)
            {
                App.FastFlags.Prop["DFIntNetworkStopProducingPacketsToProcessThresholdMs"] = "0";
                App.FastFlags.Prop["DFIntMaxWaitTimeBeforeForcePacketProcessMS"] = "0";
                App.FastFlags.Prop["DFIntClientPacketMaxDelayMs"] = "1";
                App.FastFlags.Prop["DFFlagDebugSimForceAdaptiveTimeStepping"] = "True";
            }
            App.FastFlags.Prop["DFIntTaskSchedulerTargetFps"] = isUltra ? "240" : "144";
        }
        finally
        {
            App.FastFlags.suspendUndoSnapshot = false;
        }
        App.FastFlags.Save();
    }

    public static readonly string[] PerformanceToggles =
    [
        "FFSHyperThreadingToggle", "FFSAvoidSleepToggle", "FFSOptimizeCFrameToggle",
        "FFSMemoryProbingToggle", "FFSEnableGraySkyToggle", "FFSFixDisplayScalingToggle",
        "FFSLowPolyMeshesToggle", "FFSDisableShadowsToggle", "FFSDisablePostFxToggle",
        "FFSDisableTerrainToggle", "FFSLessLagToggle", "FFSNoPayloadLimitToggle",
        "FFSLargeReplicatorToggle", "FFSBetterPacketToggle", "FFSPingBoostToggle",
        "FFSDscpQosToggle", "FFSDisableTelemetryToggle", "FFSDisableAdsToggle",
        "FFSNoGuiBlurToggle", "FFSBiggerCacheToggle", "FFSPreloadToggle",
        "FFSFasterLoadingToggle", "FFSNoLayeredClothingToggle", "FFSRemoveParticlesToggle",
        "FFSMinimalRenderingToggle", "FFSFasterSpeedPhysicsToggle"
    ];

    /// <summary>
    /// Global performance mode: sets all performance toggles and the fastest
    /// presets, then applies the Competitive FPS graphics preset.
    /// </summary>
    public static void ApplyPerformanceMode(bool enabled)
    {
        var state = App.Settings.Prop.MasterFastFlagSettings;

        foreach (string toggle in PerformanceToggles)
            state[toggle] = enabled ? "True" : "False";

        if (enabled)
        {
            state["FFSDynamicResCombo"] = "480p";
            state["FFSLightingCombo"] = "Voxel";
            state["FFSTextureSkippingCombo"] = "16";

            int cores = Math.Max(Environment.ProcessorCount, 2);
            string cpu = cores >= 16 ? "16" : cores >= 12 ? "12" : cores >= 8 ? "8" : cores >= 6 ? "6" : cores >= 4 ? "4" : "2";
            state["FFSForceLogicalProcessorsCombo"] = cpu;
            state["FFSForceAsyncThreadsCombo"] = Math.Min(cores, 8).ToString();
        }
        else
        {
            state["FFSDynamicResCombo"] = "Default";
            state["FFSLightingCombo"] = "Default";
            state["FFSTextureSkippingCombo"] = "Default";
            state["FFSForceLogicalProcessorsCombo"] = "Automatic";
            state["FFSForceAsyncThreadsCombo"] = "Automatic";
        }

        App.Settings.Save();

        SoberGraphicsPresets.Apply(enabled ? SoberGraphicsPresets.CompetitiveFps : SoberGraphicsPresets.Balanced);
        Apply();
    }

    public static void Apply()
    {
        if (App.FastFlags is null)
            return;

        var state = App.Settings.Prop.MasterFastFlagSettings;
        var presets = BuildPresets(state);
        var removals = BuildRemovals(state);

        App.FastFlags.suspendUndoSnapshot = true;
        try
        {
            foreach (string key in removals)
                App.FastFlags.Prop.Remove(key);

            foreach (var (key, value) in presets)
                App.FastFlags.Prop[key] = value;
        }
        finally
        {
            App.FastFlags.suspendUndoSnapshot = false;
        }

        App.FastFlags.Save();
    }
}

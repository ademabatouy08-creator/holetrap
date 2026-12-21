// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Froststrap.FastFlags;
using Froststrap.Models.SettingTasks;
using Froststrap.Utility;

namespace Froststrap.Fleasion;

/// <summary>
/// Import and local-only application of Fleasion data. Everything that relied on
/// Fleasion's proxy (asset IDs, CDN URLs, TLS splicing, host rewriting) is deliberately
/// not implemented: only local files copied into <c>asset_overlay</c> are supported.
/// </summary>
internal static class FleasionService
{
    private static readonly string[] SkyFiles =
    [
        "sky512_ft.tex", "sky512_bk.tex", "sky512_lf.tex",
        "sky512_rt.tex", "sky512_up.tex", "sky512_dn.tex"
    ];

    private static readonly JsonDocumentOptions DocumentOptions = new()
    {
        CommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static string DataRoot => Path.Combine(Paths.ConfigRoot, "Fleasion");
    public static string RulesPath => Path.Combine(DataRoot, "rules.json");
    public static string ManifestPath => Path.Combine(DataRoot, "overlay_manifest.json");
    public static string OriginalsRoot => Path.Combine(DataRoot, "Originals");
    public static string FastFlagProfilesDirectory => Path.Combine(DataRoot, "FastFlagProfiles");
    public static string CustomFastFlagsDirectory => Path.Combine(DataRoot, "CustomFastFlags");
    public static string SoberAppDataRoot => Path.Combine(Paths.UserProfile, ".var", "app", "org.vinegarhq.Sober", "data", "sober", "appData");

    public static void EnsureCustomFastFlagsDirectory() => Directory.CreateDirectory(CustomFastFlagsDirectory);

    public static Dictionary<string, string> LoadCustomFastFlagFiles()
    {
        var merged = new Dictionary<string, string>(StringComparer.Ordinal);
        try
        {
            if (!Directory.Exists(CustomFastFlagsDirectory))
                return merged;

            foreach (string file in Directory.GetFiles(CustomFastFlagsDirectory, "*.json"))
            {
                try
                {
                    foreach (KeyValuePair<string, string> pair in ParseFastFlagJson(File.ReadAllText(file)))
                        merged[pair.Key] = pair.Value;
                }
                catch (Exception ex)
                {
                    App.Logger.Warn($"Skipping custom FastFlag file '{file}': {ex.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"Could not read custom FastFlag folder: {ex.Message}");
        }

        return merged;
    }

    public static void CreateCustomFastFlagTemplate()
    {
        EnsureCustomFastFlagsDirectory();
        string path = Path.Combine(CustomFastFlagsDirectory, "custom_fflags.example.json");
        if (File.Exists(path))
            return;

        var example = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["FFlagDebugSkyGray"] = "True",
            ["DFFlagDisableDPIScale"] = "True"
        };
        File.WriteAllText(path, JsonHelper.Serialize(example));
    }

    public static List<string> ListFastFlagProfiles()
    {
        try
        {
            if (!Directory.Exists(FastFlagProfilesDirectory))
                return [];

            return Directory.GetFiles(FastFlagProfilesDirectory, "*.json")
                .Select(Path.GetFileNameWithoutExtension)
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => name!)
                .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"Could not list FastFlag profiles: {ex.Message}");
            return [];
        }
    }

    public static string NormalizeProfileName(string name)
    {
        string normalized = (name ?? string.Empty).Trim();
        if (normalized.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            normalized = normalized[..^5].Trim();
        if (normalized.Length == 0)
            throw new ArgumentException("Profile name cannot be empty.");
        if (normalized is "." or ".." || normalized.IndexOfAny(['\\', '/', ':', '*', '?', '"', '<', '>', '|']) >= 0)
            throw new ArgumentException("Profile name contains an invalid character.");
        return normalized;
    }

    public static void SaveFastFlagProfile(string name, IReadOnlyDictionary<string, object> flags)
    {
        string normalized = NormalizeProfileName(name);
        Directory.CreateDirectory(FastFlagProfilesDirectory);
        var payload = flags.ToDictionary(pair => pair.Key, pair => pair.Value?.ToString() ?? string.Empty, StringComparer.Ordinal);
        File.WriteAllText(Path.Combine(FastFlagProfilesDirectory, normalized + ".json"), JsonHelper.Serialize(payload));
    }

    public static Dictionary<string, string> LoadFastFlagProfile(string name)
    {
        string path = Path.Combine(FastFlagProfilesDirectory, NormalizeProfileName(name) + ".json");
        if (!File.Exists(path))
            throw new FileNotFoundException("Profile no longer exists.");

        return ParseFastFlagJson(File.ReadAllText(path));
    }

    public static void DeleteFastFlagProfile(string name)
    {
        string path = Path.Combine(FastFlagProfilesDirectory, NormalizeProfileName(name) + ".json");
        if (File.Exists(path))
            File.Delete(path);
    }

    public static Dictionary<string, string> ParseFastFlagJson(string json)
    {
        using JsonDocument document = JsonDocument.Parse(json, DocumentOptions);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            throw new FormatException("The FastFlag JSON must contain name/value pairs.");

        foreach (string wrapper in new[] { "custom_fflags", "fast_flags", "fflags" })
        {
            if (root.TryGetProperty(wrapper, out JsonElement wrapped) && wrapped.ValueKind == JsonValueKind.Object)
            {
                root = wrapped;
                break;
            }
        }

        var flags = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonProperty property in root.EnumerateObject())
        {
            flags[property.Name] = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString() ?? string.Empty,
                JsonValueKind.True => "True",
                JsonValueKind.False => "False",
                JsonValueKind.Number => property.Value.GetRawText(),
                _ => throw new FormatException($"FastFlag '{property.Name}' needs a string, number or boolean value.")
            };
        }

        return flags;
    }

    public static string ExportFastFlagsJson(IReadOnlyDictionary<string, object> flags)
        => JsonHelper.Serialize(flags.ToDictionary(pair => pair.Key, pair => pair.Value?.ToString() ?? string.Empty, StringComparer.Ordinal));

    public static (int Removed, string? Error) ClearRobloxCache()
    {
        try
        {
            if (!Directory.Exists(SoberAppDataRoot))
                return (0, "Dossier de cache Sober introuvable.");

            string[] targets =
            [
                Path.Combine(SoberAppDataRoot, "rbx-storage.db"),
                Path.Combine(SoberAppDataRoot, "rbx-storage.db-wal"),
                Path.Combine(SoberAppDataRoot, "rbx-storage.db-shm"),
                Path.Combine(SoberAppDataRoot, "rbx-storage")
            ];

            int removed = 0;
            foreach (string target in targets)
            {
                if (File.Exists(target))
                {
                    File.Delete(target);
                    removed++;
                }
                else if (Directory.Exists(target))
                {
                    Directory.Delete(target, true);
                    removed++;
                }
            }

            return (removed, null);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Clearing Roblox cache failed");
            return (0, ex.Message);
        }
    }

    public static string FleasionConfigDir
    {
        get
        {
            string xdg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME")
                ?? Path.Combine(Paths.UserProfile, ".config");
            return Path.Combine(xdg, "Fleasion");
        }
    }

    public static bool IsFleasionDataDetected =>
        File.Exists(Path.Combine(FleasionConfigDir, "settings.json"))
        || Directory.Exists(Path.Combine(FleasionConfigDir, "configs"));

    public static string OverlayRoot => App.Clients.Player.Install.ContentRoot;

    public static List<FleasionRule> LoadRules()
    {
        try
        {
            if (!File.Exists(RulesPath))
                return [];

            var config = JsonHelper.Deserialize<FleasionConfig>(File.ReadAllText(RulesPath));
            return config?.ReplacementRules ?? [];
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"Could not read Fleasion rules: {ex.Message}");
            return [];
        }
    }

    public static void SaveRules(IEnumerable<FleasionRule> rules)
    {
        Directory.CreateDirectory(DataRoot);
        var config = new FleasionConfig { ReplacementRules = rules.ToList() };
        File.WriteAllText(RulesPath, JsonHelper.Serialize(config));
    }

    public static FleasionImportResult ImportFromFleasion()
    {
        var result = new FleasionImportResult();
        try
        {
            ImportFleasionFlags(result);
            ImportFleasionConfigs(result);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Fleasion import failed");
            result.Error = ex.Message;
        }

        return result;
    }

    private static void ImportFleasionFlags(FleasionImportResult result)
    {
        string settingsPath = Path.Combine(FleasionConfigDir, "settings.json");
        if (!File.Exists(settingsPath) || App.FastFlags is null)
            return;

        using JsonDocument document = JsonDocument.Parse(File.ReadAllText(settingsPath), DocumentOptions);
        JsonElement root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
            return;

        var disabled = new HashSet<string>(StringComparer.Ordinal);
        if (root.TryGetProperty("custom_fflag_disabled", out JsonElement disabledElement)
            && disabledElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in disabledElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { } name)
                    disabled.Add(name);
            }
        }

        if (root.TryGetProperty("custom_fflags_enabled", out JsonElement enabledElement)
            && enabledElement.ValueKind == JsonValueKind.False)
        {
            App.Logger.Info("Fleasion custom FFlags are disabled; skipping flag import.");
            return;
        }

        if (!root.TryGetProperty("custom_fflags", out JsonElement fflagsElement)
            || fflagsElement.ValueKind != JsonValueKind.Object)
            return;

        var disabledFolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (root.TryGetProperty("custom_fflag_disabled_folders", out JsonElement disabledFoldersElement)
            && disabledFoldersElement.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement item in disabledFoldersElement.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String && item.GetString() is { } folder)
                    disabledFolders.Add(folder);
            }
        }

        if (disabledFolders.Count > 0
            && root.TryGetProperty("custom_fflag_folders", out JsonElement foldersElement)
            && foldersElement.ValueKind == JsonValueKind.Object)
        {
            foreach (JsonProperty folder in foldersElement.EnumerateObject())
            {
                if (!disabledFolders.Contains(folder.Name))
                    continue;

                JsonElement flags = folder.Value;
                if (flags.ValueKind == JsonValueKind.Object
                    && flags.TryGetProperty("flags", out JsonElement nested))
                    flags = nested;

                if (flags.ValueKind != JsonValueKind.Array)
                    continue;

                foreach (JsonElement flag in flags.EnumerateArray())
                {
                    if (flag.ValueKind == JsonValueKind.String && flag.GetString() is { } name)
                        disabled.Add(name);
                }
            }
        }

        App.FastFlags.suspendUndoSnapshot = true;
        App.FastFlags.SaveUndoSnapshot();

        foreach (JsonProperty property in fflagsElement.EnumerateObject())
        {
            if (disabled.Contains(property.Name))
                continue;

            string? value = property.Value.ValueKind switch
            {
                JsonValueKind.String => property.Value.GetString(),
                JsonValueKind.True => "True",
                JsonValueKind.False => "False",
                JsonValueKind.Number => property.Value.GetRawText(),
                _ => null
            };

            if (value is null)
                continue;

            App.FastFlags.Prop[property.Name] = value;
            result.FlagsImported++;
        }

        App.FastFlags.suspendUndoSnapshot = false;
        App.FastFlags.Save();
    }

    private static void ImportFleasionConfigs(FleasionImportResult result)
    {
        string configsDir = Path.Combine(FleasionConfigDir, "configs");
        if (!Directory.Exists(configsDir))
            return;

        var imported = LoadRules();
        var existing = new HashSet<string>(imported.Select(DescribeRule), StringComparer.OrdinalIgnoreCase);

        foreach (string file in Directory.GetFiles(configsDir, "*.json"))
        {
            try
            {
                List<FleasionRule> rules = ParseFleasionConfig(File.ReadAllText(file));
                result.ConfigsRead++;

                foreach (FleasionRule rule in rules)
                {
                    string key = DescribeRule(rule);
                    if (!existing.Add(key))
                        continue;

                    imported.Add(rule);
                    result.RulesImported++;
                }
            }
            catch (Exception ex)
            {
                App.Logger.Warn($"Skipping Fleasion config '{file}': {ex.Message}");
            }
        }

        SaveRules(imported);
    }

    public static List<FleasionRule> ParseFleasionConfig(string json)
    {
        var rules = new List<FleasionRule>();
        using JsonDocument document = JsonDocument.Parse(json, DocumentOptions);
        if (document.RootElement.ValueKind != JsonValueKind.Object)
            return rules;

        if (!document.RootElement.TryGetProperty("replacement_rules", out JsonElement array)
            || array.ValueKind != JsonValueKind.Array)
            return rules;

        foreach (JsonElement item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
                continue;

            var rule = new FleasionRule
            {
                Type = GetString(item, "type") ?? "profile",
                Name = GetString(item, "name") ?? string.Empty,
                Enabled = !item.TryGetProperty("enabled", out JsonElement enabled) || enabled.ValueKind != JsonValueKind.False,
                Mode = GetString(item, "mode") ?? "local",
                WithId = GetString(item, "with_id"),
                CdnUrl = GetString(item, "cdn_url"),
                LocalPath = GetString(item, "local_path")
            };

            if (item.TryGetProperty("replace_ids", out JsonElement ids) && ids.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement id in ids.EnumerateArray())
                {
                    string? text = id.ValueKind switch
                    {
                        JsonValueKind.String => id.GetString(),
                        JsonValueKind.Number => id.GetRawText(),
                        _ => null
                    };
                    if (!string.IsNullOrWhiteSpace(text))
                        rule.ReplaceIds.Add(text);
                }
            }

            if (item.TryGetProperty("filters", out JsonElement filters) && filters.ValueKind == JsonValueKind.Object)
            {
                rule.Filters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (JsonProperty property in filters.EnumerateObject())
                {
                    string? value = property.Value.ValueKind switch
                    {
                        JsonValueKind.String => property.Value.GetString(),
                        JsonValueKind.True => "true",
                        JsonValueKind.False => "false",
                        JsonValueKind.Number => property.Value.GetRawText(),
                        _ => null
                    };
                    if (value is not null)
                        rule.Filters[property.Name] = value;
                }
            }

            rules.Add(rule);
        }

        return rules;
    }

    private static string? GetString(JsonElement element, string name)
        => element.TryGetProperty(name, out JsonElement value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    public static string DescribeRule(FleasionRule rule)
        => $"{rule.Type}|{rule.Name}|{rule.Mode}|{rule.LocalPath}|{rule.WithId}|{rule.CdnUrl}|{string.Join(',', rule.ReplaceIds)}";

    public static FleasionApplyResult ApplyRules(IEnumerable<FleasionRule> rules)
    {
        var result = new FleasionApplyResult();

        try
        {
            FleasionManifest manifest = LoadManifest();
            var entries = manifest.Entries.ToDictionary(e => e.RelativePath, StringComparer.Ordinal);

            foreach (FleasionRule rule in rules)
            {
                if (!rule.Enabled)
                    continue;

                if (rule.RequiresProxy)
                {
                    result.RulesSkippedProxy++;
                    continue;
                }

                string? localPath = rule.LocalPath;
                if (string.IsNullOrWhiteSpace(localPath) || !File.Exists(localPath) && !Directory.Exists(localPath))
                {
                    result.RulesSkippedMissing++;
                    continue;
                }

                if (Directory.Exists(localPath))
                {
                    int before = result.AppliedFiles;
                    foreach (string source in Directory.GetFiles(localPath, "*", SearchOption.AllDirectories))
                    {
                        string relative = Path.GetRelativePath(localPath, source);
                        if (CopyWithBackup(relative, source, manifest, entries))
                            result.AppliedFiles++;
                    }

                    if (result.AppliedFiles > before)
                        result.RulesApplied++;
                }
                else
                {
                    string? relative = ResolveTargetPath(rule);
                    if (relative is null)
                    {
                        result.RulesSkippedUnresolved++;
                        continue;
                    }

                    if (CopyWithBackup(relative, localPath, manifest, entries))
                    {
                        result.AppliedFiles++;
                        result.RulesApplied++;
                    }
                }
            }

            SaveManifest(manifest);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Applying Fleasion rules failed");
            result.Error = $"Erreur lors de l'application : {ex.Message}";
        }

        return result;
    }

    private static string? ResolveTargetPath(FleasionRule rule)
    {
        if (rule.Filters is not null)
        {
            foreach (string key in new[] { "target", "path", "relative_path", "destination" })
            {
                if (rule.Filters.TryGetValue(key, out string? target) && !string.IsNullOrWhiteSpace(target))
                    return NormalizeRelative(target);
            }
        }

        string[] known = [".tex", ".png", ".jpg", ".jpeg", ".dds", ".ttf", ".otf", ".json", ".xml", ".ogg", ".mp3", ".wav"];
        foreach (string id in rule.ReplaceIds)
        {
            if (string.IsNullOrWhiteSpace(id))
                continue;

            bool looksLikePath = id.Contains('/') || id.Contains('\\')
                || known.Any(ext => id.EndsWith(ext, StringComparison.OrdinalIgnoreCase));

            if (looksLikePath)
                return NormalizeRelative(id);
        }

        return null;
    }

    private static string? NormalizeRelative(string path)
    {
        string normalized = path.Replace('\\', '/').Trim();
        while (normalized.StartsWith("./", StringComparison.Ordinal))
            normalized = normalized[2..];
        normalized = normalized.TrimStart('/');
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }

    public static FleasionApplyResult ApplySky(string directory)
    {
        var result = new FleasionApplyResult();

        try
        {
            if (!Directory.Exists(directory))
            {
                result.Error = "Dossier de ciel introuvable.";
                return result;
            }

            string[] missing = SkyFiles.Where(f => !File.Exists(Path.Combine(directory, f))).ToArray();
            if (missing.Length > 0)
            {
                result.Error = "Fichiers de ciel manquants : " + string.Join(", ", missing);
                return result;
            }

            FleasionManifest manifest = LoadManifest();
            var entries = manifest.Entries.ToDictionary(e => e.RelativePath, StringComparer.Ordinal);

            foreach (string file in SkyFiles)
            {
                string relative = $"android/textures/sky/{file}";
                if (CopyWithBackup(relative, Path.Combine(directory, file), manifest, entries))
                    result.AppliedFiles++;
            }

            result.RulesApplied = 1;
            SaveManifest(manifest);
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Applying custom sky failed");
            result.Error = $"Erreur lors de l'application du ciel : {ex.Message}";
        }

        return result;
    }

    public static int RestoreSky() => RestoreWhere(relative => relative.StartsWith("android/textures/sky/", StringComparison.OrdinalIgnoreCase));

    public static int RestoreAll() => RestoreWhere(_ => true);

    private static int RestoreWhere(Func<string, bool> filter)
    {
        int restored = 0;

        try
        {
            FleasionManifest manifest = LoadManifest();
            string overlayRoot = Path.GetFullPath(OverlayRoot);

            foreach (FleasionManifestEntry entry in manifest.Entries.Where(e => filter(e.RelativePath)).ToList())
            {
                if (!TryGetOverlayFile(overlayRoot, entry.RelativePath, out string destination))
                    continue;

                if (entry.HadOriginal)
                {
                    string backup = Path.Combine(OriginalsRoot, entry.RelativePath);
                    if (!File.Exists(backup))
                    {
                        App.Logger.Warn($"Original backup missing for '{entry.RelativePath}'; leaving overlay entry untouched");
                        continue;
                    }

                    Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                    Filesystem.AssertReadOnly(destination);
                    File.Copy(backup, destination, true);
                    File.Delete(backup);
                }
                else if (File.Exists(destination))
                {
                    Filesystem.AssertReadOnly(destination);
                    File.Delete(destination);
                }

                manifest.Entries.Remove(entry);
                restored++;
            }

            SaveManifest(manifest);

            if (restored > 0)
                App.Logger.Info($"Restored {restored} overlay file(s) from HoleStrap's Fleasion backups.");
        }
        catch (Exception ex)
        {
            App.Logger.Error(ex, "Restoring overlay failed");
        }

        return restored;
    }

    public static bool HasOverlayBackups()
    {
        try
        {
            return LoadManifest().Entries.Count > 0;
        }
        catch
        {
            return false;
        }
    }

    public static int BackupCount()
    {
        try
        {
            return LoadManifest().Entries.Count;
        }
        catch
        {
            return 0;
        }
    }

    public static void ApplyCustomFont(string fontPath)
    {
        var task = new FontModPresetTask { NewState = fontPath };
        task.Execute();
        App.PendingSettingTasks.Remove(task.Name);
    }

    public static void RemoveCustomFont()
    {
        var task = new FontModPresetTask { NewState = string.Empty };
        task.Execute();
        App.PendingSettingTasks.Remove(task.Name);
    }

    private static bool CopyWithBackup(
        string relativePath,
        string sourcePath,
        FleasionManifest manifest,
        Dictionary<string, FleasionManifestEntry> entries)
    {
        if (!TryGetOverlayRoot(out string overlayRoot))
            return false;

        if (!TryGetOverlayFile(overlayRoot, relativePath, out string destination))
        {
            App.Logger.Warn($"Skipping unsafe overlay path '{relativePath}'");
            return false;
        }

        string normalized = NormalizeRelative(relativePath) ?? relativePath;

        if (!entries.TryGetValue(normalized, out FleasionManifestEntry? entry))
        {
            entry = new FleasionManifestEntry
            {
                RelativePath = normalized,
                HadOriginal = File.Exists(destination)
            };

            if (entry.HadOriginal)
            {
                string backup = Path.Combine(OriginalsRoot, normalized);
                Directory.CreateDirectory(Path.GetDirectoryName(backup)!);
                File.Copy(destination, backup, true);
            }

            manifest.Entries.Add(entry);
            entries[normalized] = entry;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        Filesystem.AssertReadOnly(destination);
        File.Copy(sourcePath, destination, true);
        App.Logger.Info($"Fleasion overlay applied: {normalized}");
        return true;
    }

    private static bool TryGetOverlayRoot(out string overlayRoot)
    {
        overlayRoot = string.Empty;
        try
        {
            overlayRoot = Path.GetFullPath(OverlayRoot);
            Directory.CreateDirectory(overlayRoot);
            return true;
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"asset_overlay not available: {ex.Message}");
            return false;
        }
    }

    private static bool TryGetOverlayFile(string overlayRoot, string relativePath, out string destination)
    {
        destination = string.Empty;
        if (string.IsNullOrWhiteSpace(relativePath))
            return false;

        string? normalized = NormalizeRelative(relativePath);
        if (normalized is null)
            return false;

        string candidate = Path.GetFullPath(Path.Combine(overlayRoot, normalized));
        string rootWithSeparator = overlayRoot.EndsWith(Path.DirectorySeparatorChar)
            ? overlayRoot
            : overlayRoot + Path.DirectorySeparatorChar;

        if (!candidate.StartsWith(rootWithSeparator, StringComparison.Ordinal))
            return false;

        destination = candidate;
        return true;
    }

    private static FleasionManifest LoadManifest()
    {
        try
        {
            if (!File.Exists(ManifestPath))
                return new FleasionManifest();

            return JsonHelper.Deserialize<FleasionManifest>(File.ReadAllText(ManifestPath))
                ?? new FleasionManifest();
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"Could not read Fleasion manifest: {ex.Message}");
            return new FleasionManifest();
        }
    }

    private static void SaveManifest(FleasionManifest manifest)
    {
        Directory.CreateDirectory(DataRoot);
        File.WriteAllText(ManifestPath, JsonHelper.Serialize(manifest));
    }
}

// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Serialization;

namespace Froststrap.Fleasion;

/// <summary>
/// A single Fleasion replacement rule. Only <c>local</c> rules can be honoured without
/// the proxy; the other modes are kept so configs round-trip unchanged.
/// </summary>
internal sealed class FleasionRule
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "profile";

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("enabled")]
    public bool Enabled { get; set; } = true;

    [JsonPropertyName("replace_ids")]
    public List<string> ReplaceIds { get; set; } = [];

    [JsonPropertyName("mode")]
    public string Mode { get; set; } = "local";

    [JsonPropertyName("with_id")]
    public string? WithId { get; set; }

    [JsonPropertyName("cdn_url")]
    public string? CdnUrl { get; set; }

    [JsonPropertyName("local_path")]
    public string? LocalPath { get; set; }

    [JsonPropertyName("filters")]
    public Dictionary<string, string>? Filters { get; set; }

    [JsonIgnore]
    public bool RequiresProxy => !string.Equals(Mode, "local", StringComparison.OrdinalIgnoreCase);
}

internal sealed class FleasionConfig
{
    [JsonPropertyName("replacement_rules")]
    public List<FleasionRule> ReplacementRules { get; set; } = [];
}

internal sealed class FleasionManifest
{
    [JsonPropertyName("entries")]
    public List<FleasionManifestEntry> Entries { get; set; } = [];
}

internal sealed class FleasionManifestEntry
{
    [JsonPropertyName("relative_path")]
    public string RelativePath { get; set; } = string.Empty;

    [JsonPropertyName("had_original")]
    public bool HadOriginal { get; set; }
}

internal sealed class FleasionApplyResult
{
    public int AppliedFiles { get; set; }
    public int RulesApplied { get; set; }
    public int RulesSkippedProxy { get; set; }
    public int RulesSkippedMissing { get; set; }
    public int RulesSkippedUnresolved { get; set; }
    public string? Error { get; set; }

    public string Describe()
    {
        if (Error is not null)
            return Error;

        var parts = new List<string>
        {
            $"{AppliedFiles} fichier(s) appliqué(s) dans asset_overlay"
        };

        if (RulesSkippedProxy > 0)
            parts.Add($"{RulesSkippedProxy} règle(s) ignorée(s) (mode nécessitant le proxy)");
        if (RulesSkippedMissing > 0)
            parts.Add($"{RulesSkippedMissing} règle(s) sans fichier local");
        if (RulesSkippedUnresolved > 0)
            parts.Add($"{RulesSkippedUnresolved} règle(s) sans chemin cible résoluble sans proxy");

        return string.Join(", ", parts) + ".";
    }
}

internal sealed class FleasionImportResult
{
    public int FlagsImported { get; set; }
    public int RulesImported { get; set; }
    public int ConfigsRead { get; set; }
    public string? Error { get; set; }
}

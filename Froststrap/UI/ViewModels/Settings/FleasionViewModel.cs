// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using Froststrap.Fleasion;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class FleasionRuleItem : NotifyPropertyChangedViewModel
{
    private readonly Action _changed;
    private readonly Action _remove;

    public FleasionRule Rule { get; }

    public FleasionRuleItem(FleasionRule rule, Action changed, Action remove)
    {
        Rule = rule;
        _changed = changed;
        _remove = remove;
    }

    public string Name
    {
        get => Rule.Name;
        set
        {
            if (Rule.Name == value) return;
            Rule.Name = value;
            OnPropertyChanged();
            _changed();
        }
    }

    public bool Enabled
    {
        get => Rule.Enabled;
        set
        {
            if (Rule.Enabled == value) return;
            Rule.Enabled = value;
            OnPropertyChanged();
            _changed();
        }
    }

    public string ModeLabel => Rule.Mode.ToLowerInvariant() switch
    {
        "local" => "local",
        "cdn" => "cdn — proxy requis",
        "id" => "id — proxy requis",
        "remove" => "remove — proxy requis",
        _ => $"{Rule.Mode} — proxy requis"
    };

    public bool CanEditTarget => !Rule.RequiresProxy;

    public string LocalPath => Rule.LocalPath ?? string.Empty;

    public string TargetPath
    {
        get
        {
            if (Rule.Filters is not null && Rule.Filters.TryGetValue("target", out string? target))
                return target;
            if (Rule.Filters is not null && Rule.Filters.TryGetValue("path", out string? path))
                return path;
            return Rule.ReplaceIds.FirstOrDefault() ?? string.Empty;
        }
        set
        {
            string trimmed = value?.Trim() ?? string.Empty;
            Rule.Filters ??= new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            Rule.Filters.Remove("path");
            Rule.Filters["target"] = trimmed;
            if (Rule.ReplaceIds.Count == 0 && !string.IsNullOrEmpty(trimmed))
                Rule.ReplaceIds.Add(trimmed);
            OnPropertyChanged();
            _changed();
        }
    }

    public string Status
    {
        get
        {
            if (Rule.RequiresProxy)
                return "Nécessite le proxy — ignorée";
            if (string.IsNullOrWhiteSpace(Rule.LocalPath))
                return "Chemin local manquant";
            if (!File.Exists(Rule.LocalPath) && !Directory.Exists(Rule.LocalPath))
                return "Fichier local introuvable";
            return "Prête";
        }
    }

    public IRelayCommand RemoveCommand => new RelayCommand(_remove);
}

internal sealed class FleasionViewModel : NotifyPropertyChangedViewModel
{
    public ObservableCollection<FleasionRuleItem> Rules { get; } = [];

    public IAsyncRelayCommand ImportFromFleasionCommand { get; }
    public IAsyncRelayCommand ImportConfigCommand { get; }
    public IAsyncRelayCommand ExportConfigCommand { get; }
    public IAsyncRelayCommand AddLocalFolderCommand { get; }
    public IAsyncRelayCommand AddLocalFileCommand { get; }
    public IRelayCommand ApplyRulesCommand { get; }
    public IRelayCommand RestoreOverlayCommand { get; }
    public IAsyncRelayCommand ChooseSkyFolderCommand { get; }
    public IRelayCommand RemoveSkyCommand { get; }
    public IAsyncRelayCommand ChooseFontCommand { get; }
    public IRelayCommand RemoveFontCommand { get; }
    public IRelayCommand AddCustomFlagCommand { get; }
    public IAsyncRelayCommand ImportFlagsCommand { get; }
    public IAsyncRelayCommand ExportFlagsCommand { get; }
    public IRelayCommand SaveFastFlagProfileCommand { get; }
    public IRelayCommand LoadFastFlagProfileCommand { get; }
    public IRelayCommand DeleteFastFlagProfileCommand { get; }
    public IRelayCommand ClearCacheCommand { get; }
    public IRelayCommand JoinGameCommand { get; }
    public IAsyncRelayCommand ChooseCustomModificationSourceCommand { get; }
    public IRelayCommand AddCustomModificationCommand { get; }
    public IRelayCommand OpenCustomFastFlagsFolderCommand { get; }
    public IRelayCommand ImportCustomFastFlagsFolderCommand { get; }
    public IRelayCommand CreateCustomFastFlagTemplateCommand { get; }

    public string CustomFastFlagsPath => FleasionService.CustomFastFlagsDirectory;

    public ObservableCollection<string> FastFlagProfileNames { get; } = [];

    private string? _selectedFastFlagProfile;
    public string? SelectedFastFlagProfile
    {
        get => _selectedFastFlagProfile;
        set => SetProperty(ref _selectedFastFlagProfile, value);
    }

    private string _fastFlagProfileName = string.Empty;
    public string FastFlagProfileName
    {
        get => _fastFlagProfileName;
        set => SetProperty(ref _fastFlagProfileName, value);
    }

    private bool _replaceFlagsOnLoad = true;
    public bool ReplaceFlagsOnLoad
    {
        get => _replaceFlagsOnLoad;
        set => SetProperty(ref _replaceFlagsOnLoad, value);
    }

    private string _customModificationName = string.Empty;
    public string CustomModificationName
    {
        get => _customModificationName;
        set => SetProperty(ref _customModificationName, value);
    }

    private string _customModificationTarget = string.Empty;
    public string CustomModificationTarget
    {
        get => _customModificationTarget;
        set => SetProperty(ref _customModificationTarget, value);
    }

    private string _customModificationSource = string.Empty;
    public string CustomModificationSource
    {
        get => _customModificationSource;
        set => SetProperty(ref _customModificationSource, value);
    }

    private string _joinPlaceId = string.Empty;
    public string JoinPlaceId
    {
        get => _joinPlaceId;
        set => SetProperty(ref _joinPlaceId, value);
    }

    private string _joinJobId = string.Empty;
    public string JoinJobId
    {
        get => _joinJobId;
        set => SetProperty(ref _joinJobId, value);
    }

    public bool GraySky
    {
        get => GetFlagPreset("Graphic.GraySky") == "True";
        set
        {
            SetFlagPreset("Graphic.GraySky", value ? "True" : null);
            OnPropertyChanged();
        }
    }

    public bool PauseVoxelizer
    {
        get => GetFlagPreset("Rendering.PauseVoxerlizer") == "True";
        set
        {
            SetFlagPreset("Rendering.PauseVoxerlizer", value ? "True" : null);
            OnPropertyChanged();
        }
    }

    public bool RemoveGrass
    {
        get => GetFlagPreset("Rendering.RemoveGrass1") == "0"
            && GetFlagPreset("Rendering.RemoveGrass2") == "0"
            && GetFlagPreset("Rendering.RemoveGrass3") == "0";
        set
        {
            SetFlagPreset("Rendering.RemoveGrass", value ? "0" : null);
            OnPropertyChanged();
        }
    }

    public bool DisableDpiScale
    {
        get => GetFlagPreset("Rendering.DisableScaling") == "True";
        set
        {
            SetFlagPreset("Rendering.DisableScaling", value ? "True" : null);
            OnPropertyChanged();
        }
    }

    private string _customFlagName = string.Empty;
    public string CustomFlagName
    {
        get => _customFlagName;
        set => SetProperty(ref _customFlagName, value);
    }

    private string _customFlagValue = "True";
    public string CustomFlagValue
    {
        get => _customFlagValue;
        set => SetProperty(ref _customFlagValue, value);
    }

    private string _statusMessage = string.Empty;
    public string StatusMessage
    {
        get => _statusMessage;
        set => SetProperty(ref _statusMessage, value);
    }

    public bool IsFleasionDetected => FleasionService.IsFleasionDataDetected;
    public string OverlayPath => FleasionService.OverlayRoot;
    public bool HasRules => Rules.Count > 0;
    public bool HasCustomFont => File.Exists(Paths.CustomFont);
    public string BackupSummary => $"{FleasionService.BackupCount()} fichier(s) dans asset_overlay suivis par HoleStrap";
    public bool HasBackups => FleasionService.HasOverlayBackups();

    private static readonly Dictionary<string, byte[]> FontHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        { "TTF", [0x00, 0x01, 0x00, 0x00] },
        { "OTF", "OTTO"u8.ToArray() },
        { "TTC", "ttcf"u8.ToArray() }
    };

    public FleasionViewModel()
    {
        ImportFromFleasionCommand = new AsyncRelayCommand(ImportFromFleasionAsync);
        ImportConfigCommand = new AsyncRelayCommand(ImportConfigAsync);
        ExportConfigCommand = new AsyncRelayCommand(ExportConfigAsync);
        AddLocalFolderCommand = new AsyncRelayCommand(AddLocalFolderAsync);
        AddLocalFileCommand = new AsyncRelayCommand(AddLocalFileAsync);
        ApplyRulesCommand = new RelayCommand(ApplyRules);
        RestoreOverlayCommand = new RelayCommand(RestoreOverlay);
        ChooseSkyFolderCommand = new AsyncRelayCommand(ChooseSkyFolderAsync);
        RemoveSkyCommand = new RelayCommand(RemoveSky);
        ChooseFontCommand = new AsyncRelayCommand(ChooseFontAsync);
        RemoveFontCommand = new RelayCommand(RemoveFont);
        AddCustomFlagCommand = new RelayCommand(AddCustomFlag);
        ImportFlagsCommand = new AsyncRelayCommand(ImportFlagsAsync);
        ExportFlagsCommand = new AsyncRelayCommand(ExportFlagsAsync);
        SaveFastFlagProfileCommand = new RelayCommand(SaveFastFlagProfile);
        LoadFastFlagProfileCommand = new RelayCommand(LoadFastFlagProfile);
        DeleteFastFlagProfileCommand = new RelayCommand(DeleteFastFlagProfile);
        ClearCacheCommand = new RelayCommand(ClearCache);
        JoinGameCommand = new RelayCommand(JoinGame);
        ChooseCustomModificationSourceCommand = new AsyncRelayCommand(ChooseCustomModificationSourceAsync);
        AddCustomModificationCommand = new RelayCommand(AddCustomModification);
        OpenCustomFastFlagsFolderCommand = new RelayCommand(OpenCustomFastFlagsFolder);
        ImportCustomFastFlagsFolderCommand = new RelayCommand(ImportCustomFastFlagsFolder);
        CreateCustomFastFlagTemplateCommand = new RelayCommand(CreateCustomFastFlagTemplate);

        ReloadRules();
        ReloadFastFlagProfiles(null);

        StatusMessage = IsFleasionDetected
            ? "Fleasion détecté : vous pouvez importer ses FFlags et ses configurations."
            : "Ajoutez des règles locales ou importez une configuration Fleasion.";
    }

    private void ReloadRules()
    {
        Rules.Clear();
        foreach (FleasionRule rule in FleasionService.LoadRules())
            Rules.Add(CreateItem(rule));

        OnPropertyChanged(nameof(HasRules));
        NotifyStateChanged();
    }

    private FleasionRuleItem CreateItem(FleasionRule rule)
    {
        FleasionRuleItem? item = null;
        item = new FleasionRuleItem(
            rule,
            () => FleasionService.SaveRules(Rules.Select(r => r.Rule)),
            () =>
            {
                Rules.Remove(item!);
                FleasionService.SaveRules(Rules.Select(r => r.Rule));
                OnPropertyChanged(nameof(HasRules));
            });
        return item;
    }

    private void NotifyStateChanged()
    {
        OnPropertyChanged(nameof(HasCustomFont));
        OnPropertyChanged(nameof(HasBackups));
        OnPropertyChanged(nameof(BackupSummary));
        OnPropertyChanged(nameof(OverlayPath));
        OnPropertyChanged(nameof(IsFleasionDetected));
    }

    private Task ImportFromFleasionAsync()
    {
        FleasionImportResult result = FleasionService.ImportFromFleasion();
        ReloadRules();
        StatusMessage = result.Error is not null
            ? $"Échec de l'import Fleasion : {result.Error}"
            : $"Import Fleasion : {result.FlagsImported} FFlag(s), {result.RulesImported} règle(s) depuis {result.ConfigsRead} configuration(s).";
        return Task.CompletedTask;
    }

    private async Task ImportConfigAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Importer une configuration Fleasion",
            FileTypeFilter = [new FilePickerFileType("Configuration Fleasion") { Patterns = ["*.json"] }],
            AllowMultiple = false
        });

        string? path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            List<FleasionRule> incoming = FleasionService.ParseFleasionConfig(await File.ReadAllTextAsync(path));
            if (incoming.Count == 0)
            {
                StatusMessage = "Aucune règle trouvée dans ce fichier.";
                return;
            }

            List<FleasionRule> existing = FleasionService.LoadRules();
            var known = new HashSet<string>(existing.Select(FleasionService.DescribeRule), StringComparer.OrdinalIgnoreCase);
            int added = 0;
            foreach (FleasionRule rule in incoming)
            {
                if (known.Add(FleasionService.DescribeRule(rule)))
                {
                    existing.Add(rule);
                    added++;
                }
            }

            FleasionService.SaveRules(existing);
            ReloadRules();
            StatusMessage = $"{added} règle(s) importée(s) depuis {Path.GetFileName(path)}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Import impossible : {ex.Message}";
        }
    }

    private async Task ExportConfigAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter la configuration Fleasion",
            SuggestedFileName = "HoleStrap-Fleasion-rules.json",
            FileTypeChoices = [new FilePickerFileType("Configuration Fleasion") { Patterns = ["*.json"] }]
        });

        string? path = file?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            var config = new FleasionConfig { ReplacementRules = Rules.Select(r => r.Rule).ToList() };
            await File.WriteAllTextAsync(path, JsonHelper.Serialize(config));
            StatusMessage = $"Configuration exportée vers {path}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export impossible : {ex.Message}";
        }
    }

    private async Task AddLocalFolderAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var folders = await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Choisir un dossier à copier dans asset_overlay",
            AllowMultiple = false
        });

        string? path = folders.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        AddRule(new FleasionRule
        {
            Name = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar)),
            Mode = "local",
            LocalPath = path,
            Type = "profile",
            Enabled = true
        });
    }

    private async Task AddLocalFileAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir un fichier à copier dans asset_overlay",
            FileTypeFilter = [new FilePickerFileType("Tous les fichiers") { Patterns = ["*"] }],
            AllowMultiple = false
        });

        string? path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        AddRule(new FleasionRule
        {
            Name = Path.GetFileNameWithoutExtension(path),
            Mode = "local",
            LocalPath = path,
            Type = "profile",
            Enabled = true,
            Filters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["target"] = Path.GetFileName(path)
            }
        });
    }

    private void AddRule(FleasionRule rule)
    {
        List<FleasionRule> rules = FleasionService.LoadRules();
        rules.Add(rule);
        FleasionService.SaveRules(rules);
        Rules.Add(CreateItem(rule));
        OnPropertyChanged(nameof(HasRules));
        StatusMessage = "Règle ajoutée. Vérifiez le chemin cible puis appliquez.";
    }

    private void ApplyRules()
    {
        FleasionApplyResult result = FleasionService.ApplyRules(Rules.Select(r => r.Rule));
        StatusMessage = result.Describe();
        NotifyStateChanged();
    }

    private void RestoreOverlay()
    {
        int restored = FleasionService.RestoreAll();
        NotifyStateChanged();
        StatusMessage = restored > 0
            ? $"{restored} fichier(s) restauré(s) dans asset_overlay."
            : "Aucune sauvegarde HoleStrap à restaurer dans asset_overlay.";
    }

    private async Task ChooseSkyFolderAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var folders = await window.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Dossier contenant les 6 textures sky512_*.tex",
            AllowMultiple = false
        });

        string? path = folders.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        FleasionApplyResult result = FleasionService.ApplySky(path);
        NotifyStateChanged();
        StatusMessage = result.Error is not null
            ? result.Error
            : $"Ciel personnalisé appliqué ({result.AppliedFiles} textures).";
    }

    private void RemoveSky()
    {
        int restored = FleasionService.RestoreSky();
        NotifyStateChanged();
        StatusMessage = restored > 0
            ? "Ciel personnalisé retiré (textures d'origine restaurées)."
            : "Aucun ciel personnalisé géré par HoleStrap.";
    }

    private async Task ChooseFontAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir une police personnalisée",
            FileTypeFilter = [new FilePickerFileType("Polices") { Patterns = ["*.ttf", "*.otf", "*.ttc"] }],
            AllowMultiple = false
        });

        string? path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string extension = Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
            byte[] header = new byte[4];
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 4096, true))
                await stream.ReadExactlyAsync(header.AsMemory(0, 4));

            if (!FontHeaders.TryGetValue(extension, out byte[]? expected) || !expected.SequenceEqual(header))
            {
                StatusMessage = "Fichier de police invalide (TTF, OTF ou TTC attendu).";
                return;
            }

            FleasionService.ApplyCustomFont(path);
            NotifyStateChanged();
            StatusMessage = $"Police personnalisée appliquée : {Path.GetFileName(path)}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Police invalide : {ex.Message}";
        }
    }

    private void AddCustomFlag()
    {
        string name = CustomFlagName.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            StatusMessage = "Entrez d'abord un nom de FastFlag.";
            return;
        }

        string value = CustomFlagValue.Trim();
        if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase))
            value = "True";
        else if (string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
            value = "False";

        if (App.FastFlags is null)
            return;

        App.FastFlags.SetValue(name, value);
        App.FastFlags.Save();

        CustomFlagName = string.Empty;
        StatusMessage = $"FFlag {name} = {value} ajouté sans vérifier la whitelist de Roblox.";
    }

    private void RemoveFont()
    {
        FleasionService.RemoveCustomFont();
        NotifyStateChanged();
        StatusMessage = "Police personnalisée retirée.";
    }

    private static string? GetFlagPreset(string name) => App.FastFlags?.GetPreset(name);

    private static void SetFlagPreset(string name, object? value)
    {
        if (App.FastFlags is null)
            return;

        App.FastFlags.SetPreset(name, value);
        App.FastFlags.Save();
    }

    private void NotifyModificationFlagsChanged()
    {
        OnPropertyChanged(nameof(GraySky));
        OnPropertyChanged(nameof(PauseVoxelizer));
        OnPropertyChanged(nameof(RemoveGrass));
        OnPropertyChanged(nameof(DisableDpiScale));
    }

    private void ReloadFastFlagProfiles(string? select)
    {
        FastFlagProfileNames.Clear();
        foreach (string name in FleasionService.ListFastFlagProfiles())
            FastFlagProfileNames.Add(name);

        SelectedFastFlagProfile = select is not null && FastFlagProfileNames.Contains(select)
            ? select
            : FastFlagProfileNames.FirstOrDefault();
    }

    private void ApplyFastFlags(Dictionary<string, string> flags, bool replace)
    {
        if (App.FastFlags is null)
            return;

        App.FastFlags.suspendUndoSnapshot = true;
        App.FastFlags.SaveUndoSnapshot();
        if (replace)
            App.FastFlags.Prop.Clear();
        foreach (KeyValuePair<string, string> pair in flags)
            App.FastFlags.Prop[pair.Key] = pair.Value;
        App.FastFlags.suspendUndoSnapshot = false;
        App.FastFlags.Save();
        NotifyModificationFlagsChanged();
    }

    private void SaveFastFlagProfile()
    {
        if (App.FastFlags is null)
            return;

        try
        {
            string name = FleasionService.NormalizeProfileName(FastFlagProfileName);
            FleasionService.SaveFastFlagProfile(name, App.FastFlags.Prop);
            ReloadFastFlagProfiles(name);
            FastFlagProfileName = string.Empty;
            StatusMessage = $"Profil FastFlags « {name} » enregistré ({App.FastFlags.Prop.Count} flag(s)).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Profil impossible à enregistrer : {ex.Message}";
        }
    }

    private void LoadFastFlagProfile()
    {
        if (string.IsNullOrWhiteSpace(SelectedFastFlagProfile))
        {
            StatusMessage = "Choisissez d'abord un profil FastFlags.";
            return;
        }

        try
        {
            Dictionary<string, string> flags = FleasionService.LoadFastFlagProfile(SelectedFastFlagProfile);
            ApplyFastFlags(flags, ReplaceFlagsOnLoad);
            StatusMessage = $"Profil « {SelectedFastFlagProfile} » chargé ({flags.Count} flag(s)).";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Profil impossible à charger : {ex.Message}";
        }
    }

    private void DeleteFastFlagProfile()
    {
        if (string.IsNullOrWhiteSpace(SelectedFastFlagProfile))
            return;

        try
        {
            string name = SelectedFastFlagProfile;
            FleasionService.DeleteFastFlagProfile(name);
            ReloadFastFlagProfiles(null);
            StatusMessage = $"Profil « {name} » supprimé.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Profil impossible à supprimer : {ex.Message}";
        }
    }

    private async Task ImportFlagsAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Importer des FastFlags",
            FileTypeFilter = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }],
            AllowMultiple = false
        });

        string? path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            Dictionary<string, string> flags = FleasionService.ParseFastFlagJson(await File.ReadAllTextAsync(path));
            ApplyFastFlags(flags, ReplaceFlagsOnLoad);
            StatusMessage = $"{flags.Count} FastFlag(s) importé(s) depuis {Path.GetFileName(path)}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Import des FastFlags impossible : {ex.Message}";
        }
    }

    private async Task ExportFlagsAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var file = await window.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Exporter les FastFlags",
            SuggestedFileName = "FastFlags.json",
            FileTypeChoices = [new FilePickerFileType("JSON") { Patterns = ["*.json"] }]
        });

        string? path = file?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        try
        {
            string json = FleasionService.ExportFastFlagsJson(App.FastFlags?.Prop ?? new Dictionary<string, object>());
            await File.WriteAllTextAsync(path, json);
            StatusMessage = $"FastFlags exportés vers {path}.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export des FastFlags impossible : {ex.Message}";
        }
    }

    private async Task ChooseCustomModificationSourceAsync()
    {
        Window? window = GetDialogTopLevel();
        if (window is null) return;

        var files = await window.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Choisir le fichier source de la modification",
            FileTypeFilter = [new FilePickerFileType("Tous les fichiers") { Patterns = ["*"] }],
            AllowMultiple = false
        });

        string? path = files.FirstOrDefault()?.TryGetLocalPath();
        if (string.IsNullOrEmpty(path)) return;

        CustomModificationSource = path;
        if (string.IsNullOrWhiteSpace(CustomModificationName))
            CustomModificationName = Path.GetFileNameWithoutExtension(path);
    }

    private void AddCustomModification()
    {
        string target = CustomModificationTarget.Trim();
        string source = CustomModificationSource.Trim();

        if (string.IsNullOrWhiteSpace(target))
        {
            StatusMessage = "Entrez le chemin cible dans asset_overlay (ex. content/sounds/oof.ogg).";
            return;
        }

        if (string.IsNullOrWhiteSpace(source) || !File.Exists(source))
        {
            StatusMessage = "Choisissez un fichier source valide.";
            return;
        }

        var rule = new FleasionRule
        {
            Name = string.IsNullOrWhiteSpace(CustomModificationName)
                ? Path.GetFileNameWithoutExtension(source)
                : CustomModificationName.Trim(),
            Mode = "local",
            Type = "profile",
            Enabled = true,
            LocalPath = source,
            Filters = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["target"] = target
            }
        };

        List<FleasionRule> rules = FleasionService.LoadRules();
        rules.Add(rule);
        FleasionService.SaveRules(rules);
        Rules.Add(CreateItem(rule));
        OnPropertyChanged(nameof(HasRules));

        FleasionApplyResult result = FleasionService.ApplyRules([rule]);
        NotifyStateChanged();
        StatusMessage = result.Error is not null
            ? result.Error
            : result.RulesApplied > 0
                ? $"Modification « {rule.Name} » appliquée dans asset_overlay."
                : "Modification ajoutée, mais rien n'a été copié (vérifiez le chemin cible).";

        CustomModificationName = string.Empty;
        CustomModificationTarget = string.Empty;
        CustomModificationSource = string.Empty;
    }

    private void ClearCache()
    {
        try
        {
            if (App.Clients.Player.Processes.IsRunning())
            {
                StatusMessage = "Fermez Roblox avant de vider le cache.";
                return;
            }
        }
        catch
        {
            // Process detection is best effort; the file delete below reports real errors.
        }

        (int removed, string? error) = FleasionService.ClearRobloxCache();
        StatusMessage = error is not null
            ? $"Cache Roblox : {error}"
            : removed > 0
                ? $"Cache Roblox vidé ({removed} élément(s) supprimé(s))."
                : "Le cache Roblox est déjà vide.";
    }

    private void OpenCustomFastFlagsFolder()
    {
        try
        {
            FleasionService.EnsureCustomFastFlagsDirectory();
            Process.Start(new ProcessStartInfo(FleasionService.CustomFastFlagsDirectory) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            StatusMessage = $"Impossible d'ouvrir le dossier : {ex.Message}";
        }
    }

    private void ImportCustomFastFlagsFolder()
    {
        try
        {
            Dictionary<string, string> flags = FleasionService.LoadCustomFastFlagFiles();
            if (flags.Count == 0)
            {
                StatusMessage = "Aucun fichier JSON trouvé dans le dossier de FastFlags personnalisés.";
                return;
            }

            ApplyFastFlags(flags, false);
            StatusMessage = $"{flags.Count} FastFlag(s) importé(s) depuis le dossier personnalisé.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Import impossible : {ex.Message}";
        }
    }

    private void CreateCustomFastFlagTemplate()
    {
        try
        {
            FleasionService.CreateCustomFastFlagTemplate();
            StatusMessage = "Fichier modèle créé dans le dossier de FastFlags personnalisés.";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Création du modèle impossible : {ex.Message}";
        }
    }

    private void JoinGame()
    {
        string place = JoinPlaceId.Trim();
        string job = JoinJobId.Trim();

        if (!long.TryParse(place, out long placeId) || placeId <= 0)
        {
            StatusMessage = "Entrez un ID de jeu (Place ID) valide.";
            return;
        }

        string deeplink = $"roblox://experiences/start?placeId={placeId}";
        if (!string.IsNullOrEmpty(job))
            deeplink += $"&gameInstanceId={Uri.EscapeDataString(job)}";

        try
        {
            Process.Start(new ProcessStartInfo(deeplink) { UseShellExecute = true });
            StatusMessage = $"Rejoindre le jeu {placeId}" + (job.Length > 0 ? $" (serveur {job})" : string.Empty) + "...";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Impossible de rejoindre la partie : {ex.Message}";
        }
    }

    private static Window? GetDialogTopLevel()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
    }
}

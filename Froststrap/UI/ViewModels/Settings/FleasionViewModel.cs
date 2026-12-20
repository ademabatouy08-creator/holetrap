// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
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

        ReloadRules();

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

    private static Window? GetDialogTopLevel()
    {
        if (Application.Current?.ApplicationLifetime is not IClassicDesktopStyleApplicationLifetime desktop)
            return null;

        return desktop.Windows.FirstOrDefault(w => w.IsActive) ?? desktop.MainWindow;
    }
}

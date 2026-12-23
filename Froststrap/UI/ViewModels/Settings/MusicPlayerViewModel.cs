// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using CommunityToolkit.Mvvm.Input;
using Froststrap.Utility;

namespace Froststrap.UI.ViewModels.Settings;

internal sealed class MusicPlayerViewModel : NotifyPropertyChangedViewModel
{
    private string _urlInput = "";
    private string _status = "Ajoute des fichiers locaux ou un lien SoundCloud/URL. Pour Spotify, ouvre Spotify puis utilise les contrôles Spotify.";

    public MusicService Music => MusicService.Instance;
    public ObservableCollection<MusicTrack> Queue => MusicService.Instance.Queue;

    public string UrlInput { get => _urlInput; set { _urlInput = value; OnPropertyChanged(); } }
    public string Status { get => _status; set { _status = value; OnPropertyChanged(); } }

    public IRelayCommand PlayPauseCommand { get; }
    public IRelayCommand NextCommand { get; }
    public IRelayCommand PreviousCommand { get; }
    public IRelayCommand StopCommand { get; }
    public IRelayCommand ClearCommand { get; }
    public IRelayCommand AddUrlCommand { get; }
    public IAsyncRelayCommand AddFilesCommand { get; }
    public IRelayCommand<MusicTrack?> PlayTrackCommand { get; }
    public IRelayCommand<MusicTrack?> RemoveTrackCommand { get; }

    // Spotify (playerctl) controls
    public IRelayCommand SpotifyPlayPauseCommand { get; }
    public IRelayCommand SpotifyNextCommand { get; }
    public IRelayCommand SpotifyPrevCommand { get; }
    public IRelayCommand OpenSpotifyCommand { get; }

    public MusicPlayerViewModel()
    {
        PlayPauseCommand = new RelayCommand(() => Music.PlayPause());
        NextCommand = new RelayCommand(() => Music.Next());
        PreviousCommand = new RelayCommand(() => Music.Previous());
        StopCommand = new RelayCommand(() => Music.Stop());
        ClearCommand = new RelayCommand(() => { Music.ClearQueue(); Status = "File d'attente vidée."; });
        AddUrlCommand = new RelayCommand(AddUrl);
        AddFilesCommand = new AsyncRelayCommand(AddFilesAsync);
        PlayTrackCommand = new RelayCommand<MusicTrack?>(t =>
        {
            if (t is null) return;
            int idx = Queue.IndexOf(t);
            if (idx >= 0) Music.PlayIndex(idx);
        });
        RemoveTrackCommand = new RelayCommand<MusicTrack?>(t =>
        {
            if (t is null) return;
            int idx = Queue.IndexOf(t);
            if (idx >= 0) Music.RemoveAt(idx);
        });

        SpotifyPlayPauseCommand = new RelayCommand(() => RunPlayerctl("play-pause", "Spotify play/pause"));
        SpotifyNextCommand = new RelayCommand(() => RunPlayerctl("next", "Spotify suivant"));
        SpotifyPrevCommand = new RelayCommand(() => RunPlayerctl("previous", "Spotify précédent"));
        OpenSpotifyCommand = new RelayCommand(OpenSpotify);

        Music.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MusicService.CurrentTitle) || e.PropertyName == nameof(MusicService.IsPlaying))
                OnPropertyChanged(nameof(NowPlaying));
        };
    }

    public string NowPlaying => Music.CurrentTitle;

    private void AddUrl()
    {
        string url = (UrlInput ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(url))
        {
            Status = "Colle un lien (SoundCloud, URL audio directe, etc.).";
            return;
        }

        if (url.Contains("spotify.com", StringComparison.OrdinalIgnoreCase))
        {
            Status = "Lien Spotify détecté : Spotify ne permet pas la lecture directe ici (DRM). Ouvre-le dans Spotify et utilise les boutons Spotify, ou colle un lien SoundCloud/MP3.";
            // still add as reference
            Music.AddUrl(url);
            UrlInput = "";
            return;
        }

        Music.AddUrl(url);
        UrlInput = "";
        Status = "Lien ajouté à la file. (SoundCloud sera résolu via yt-dlp au moment de la lecture.)";
        if (Queue.Count == 1)
            Music.PlayIndex(0);
    }

    private async Task AddFilesAsync()
    {
        try
        {
            var window = Froststrap.UI.Elements.Settings.MainWindow.Instance;
            if (window?.StorageProvider is not { } sp) return;

            var files = await sp.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Choisir des musiques",
                AllowMultiple = true,
                FileTypeFilter =
                [
                    new FilePickerFileType("Audio") { Patterns = ["*.mp3", "*.ogg", "*.wav", "*.flac", "*.m4a", "*.opus", "*.aac"] },
                    new FilePickerFileType("Tous les fichiers") { Patterns = ["*"] }
                ]
            });

            var paths = files.Select(f => f.TryGetLocalPath()).Where(p => !string.IsNullOrWhiteSpace(p)).Cast<string>().ToList();
            if (paths.Count == 0) return;
            Music.AddLocalFiles(paths);
            Status = $"{paths.Count} fichier(s) ajouté(s).";
            if (!Music.IsPlaying)
                Music.PlayIndex(Math.Max(0, Queue.Count - paths.Count));
        }
        catch (Exception ex)
        {
            Status = $"Erreur: {ex.Message}";
        }
    }

    private void RunPlayerctl(string command, string label)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "playerctl",
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-p");
            psi.ArgumentList.Add("spotify");
            psi.ArgumentList.Add(command);
            using var proc = Process.Start(psi);
            if (proc is null)
            {
                Status = "playerctl introuvable.";
                return;
            }
            proc.WaitForExit(2000);
            Status = proc.ExitCode == 0 ? $"{label} OK." : $"{label}: Spotify pas détecté (ouvre Spotify d'abord).";
        }
        catch (Exception ex)
        {
            Status = $"Spotify: {ex.Message}";
        }
    }

    private void OpenSpotify()
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = "xdg-open", Arguments = "https://open.spotify.com", UseShellExecute = false, CreateNoWindow = true });
            Status = "Spotify ouvert dans le navigateur.";
        }
        catch (Exception ex)
        {
            Status = $"Impossible d'ouvrir Spotify: {ex.Message}";
        }
    }
}

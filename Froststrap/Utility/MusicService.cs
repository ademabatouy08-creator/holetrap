// SPDX-FileCopyrightText: 2026 HoleStrap
//
// SPDX-License-Identifier: MPL-2.0

using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Text.Json.Nodes;

namespace Froststrap.Utility;

internal sealed class MusicTrack
{
    public string Title { get; init; } = "";
    public string Source { get; init; } = ""; // local path or URL
    public string Kind { get; init; } = "Local"; // Local, URL, SoundCloud, Spotify
    public string Display => string.IsNullOrWhiteSpace(Title) ? Source : Title;
}

internal sealed class MusicService : NotifyPropertyChangedViewModel
{
    public static MusicService Instance { get; } = new();

    private readonly object _lock = new();
    private Process? _process;
    private CancellationTokenSource? _playCts;
    private bool _isPaused;
    private bool _isPlaying;
    private string _currentTitle = "Aucune musique";
    private int _currentIndex = -1;
    private double _volume = 80;

    public ObservableCollection<MusicTrack> Queue { get; } = new();

    public bool IsPlaying { get => _isPlaying; private set { _isPlaying = value; OnPropertyChanged(); OnPropertyChanged(nameof(PlayPauseLabel)); } }
    public bool IsPaused { get => _isPaused; private set { _isPaused = value; OnPropertyChanged(); OnPropertyChanged(nameof(PlayPauseLabel)); } }
    public string CurrentTitle { get => _currentTitle; private set { _currentTitle = value; OnPropertyChanged(); } }
    public int CurrentIndex { get => _currentIndex; private set { _currentIndex = value; OnPropertyChanged(); } }
    public string PlayPauseLabel => IsPlaying && !IsPaused ? "Pause" : "Play";

    public double Volume
    {
        get => _volume;
        set
        {
            _volume = Math.Clamp(value, 0, 100);
            OnPropertyChanged();
            // ffplay doesn't support live volume change; applied on next track/start.
        }
    }

    private MusicService() { }

    public void AddLocalFiles(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            if (string.IsNullOrWhiteSpace(path)) continue;
            if (!File.Exists(path)) continue;
            Queue.Add(new MusicTrack
            {
                Title = Path.GetFileNameWithoutExtension(path),
                Source = path,
                Kind = "Local"
            });
        }
        OnPropertyChanged(nameof(Queue));
    }

    public void AddUrl(string url, string? title = null)
    {
        if (string.IsNullOrWhiteSpace(url)) return;
        url = url.Trim();
        string kind = url.Contains("soundcloud.com", StringComparison.OrdinalIgnoreCase) ? "SoundCloud"
            : url.Contains("spotify.com", StringComparison.OrdinalIgnoreCase) ? "SpotifyLink"
            : "URL";
        Queue.Add(new MusicTrack
        {
            Title = string.IsNullOrWhiteSpace(title) ? GuessTitle(url, kind) : title!,
            Source = url,
            Kind = kind
        });
    }

    private static string GuessTitle(string url, string kind)
    {
        try
        {
            var uri = new Uri(url);
            string last = uri.Segments.LastOrDefault()?.Trim('/') ?? url;
            if (!string.IsNullOrWhiteSpace(last))
                return Uri.UnescapeDataString(last).Replace('-', ' ');
        }
        catch { }
        return kind == "SoundCloud" ? "SoundCloud track" : "Lien audio";
    }

    public void PlayIndex(int index)
    {
        if (index < 0 || index >= Queue.Count) return;
        CurrentIndex = index;
        _ = PlayTrackAsync(Queue[index]);
    }

    public void PlayPause()
    {
        lock (_lock)
        {
            if (_process is { HasExited: false })
            {
                if (_isPaused)
                {
                    TrySignal(_process, "-CONT");
                    IsPaused = false;
                    IsPlaying = true;
                }
                else
                {
                    TrySignal(_process, "-STOP");
                    IsPaused = true;
                }
                return;
            }
        }

        if (Queue.Count == 0) return;
        if (CurrentIndex < 0 || CurrentIndex >= Queue.Count) CurrentIndex = 0;
        PlayIndex(CurrentIndex);
    }

    public void Next()
    {
        if (Queue.Count == 0) return;
        int next = CurrentIndex + 1;
        if (next >= Queue.Count) next = 0;
        PlayIndex(next);
    }

    public void Previous()
    {
        if (Queue.Count == 0) return;
        int prev = CurrentIndex - 1;
        if (prev < 0) prev = Queue.Count - 1;
        PlayIndex(prev);
    }

    public void Stop()
    {
        _playCts?.Cancel();
        KillProcess();
        IsPlaying = false;
        IsPaused = false;
        CurrentTitle = "Arrêté";
    }

    public void ClearQueue()
    {
        Stop();
        Queue.Clear();
        CurrentIndex = -1;
        CurrentTitle = "Aucune musique";
    }

    public void RemoveAt(int index)
    {
        if (index < 0 || index >= Queue.Count) return;
        bool wasCurrent = index == CurrentIndex;
        Queue.RemoveAt(index);
        if (wasCurrent)
        {
            Stop();
            CurrentIndex = Math.Min(index, Queue.Count - 1);
        }
        else if (index < CurrentIndex)
        {
            CurrentIndex--;
        }
    }

    private async Task PlayTrackAsync(MusicTrack track)
    {
        Stop();
        var cts = new CancellationTokenSource();
        _playCts = cts;

        try
        {
            CurrentTitle = $"Chargement: {track.Display}";
            string? source = await ResolveSourceAsync(track, cts.Token);
            if (string.IsNullOrWhiteSpace(source))
            {
                CurrentTitle = $"Impossible de lire: {track.Display}";
                IsPlaying = false;
                return;
            }

            var psi = new ProcessStartInfo
            {
                FileName = "ffplay",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-nodisp");
            psi.ArgumentList.Add("-autoexit");
            psi.ArgumentList.Add("-loglevel");
            psi.ArgumentList.Add("error");
            psi.ArgumentList.Add("-volume");
            psi.ArgumentList.Add(((int)Math.Clamp(Volume, 0, 100)).ToString());
            psi.ArgumentList.Add(source);

            var proc = Process.Start(psi);
            if (proc is null)
            {
                CurrentTitle = "ffplay introuvable";
                return;
            }

            lock (_lock) _process = proc;
            IsPlaying = true;
            IsPaused = false;
            CurrentTitle = track.Display;

            // drain output to avoid deadlocks
            _ = proc.StandardError.ReadToEndAsync(cts.Token);
            _ = proc.StandardOutput.ReadToEndAsync(cts.Token);

            await proc.WaitForExitAsync(cts.Token);

            lock (_lock)
            {
                if (ReferenceEquals(_process, proc))
                    _process = null;
            }

            if (!cts.IsCancellationRequested)
            {
                IsPlaying = false;
                IsPaused = false;
                // auto-next
                if (CurrentIndex >= 0 && CurrentIndex < Queue.Count - 1)
                    Next();
                else
                    CurrentTitle = "Terminé";
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            App.Logger.Warn($"Music playback failed: {ex.Message}");
            CurrentTitle = $"Erreur: {track.Display}";
            IsPlaying = false;
            IsPaused = false;
        }
    }

    private static async Task<string?> ResolveSourceAsync(MusicTrack track, CancellationToken ct)
    {
        if (track.Kind == "Local")
            return File.Exists(track.Source) ? track.Source : null;

        if (track.Kind == "SpotifyLink")
            return null; // DRM/protected; handled by UI message

        // For SoundCloud/URL: try yt-dlp to resolve a direct stream URL.
        string? resolved = await TryYtDlpAsync(track.Source, ct);
        if (!string.IsNullOrWhiteSpace(resolved))
            return resolved;

        // fallback: maybe ffplay can play it directly
        if (Uri.TryCreate(track.Source, UriKind.Absolute, out var uri) &&
            (uri.Scheme == "http" || uri.Scheme == "https"))
            return track.Source;

        return null;
    }

    private static async Task<string?> TryYtDlpAsync(string url, CancellationToken ct)
    {
        try
        {
            string? exe = ResolveYtDlp();
            if (exe is null) return null;

            var psi = new ProcessStartInfo
            {
                FileName = exe,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add("-g");
            psi.ArgumentList.Add("-f");
            psi.ArgumentList.Add("bestaudio/best");
            psi.ArgumentList.Add("--no-playlist");
            psi.ArgumentList.Add(url);

            using var proc = Process.Start(psi);
            if (proc is null) return null;
            string output = await proc.StandardOutput.ReadToEndAsync(ct);
            _ = await proc.StandardError.ReadToEndAsync(ct);
            await proc.WaitForExitAsync(ct);
            if (proc.ExitCode != 0) return null;

            string? line = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
            return string.IsNullOrWhiteSpace(line) ? null : line;
        }
        catch
        {
            return null;
        }
    }

    private static string? ResolveYtDlp()
    {
        // Prefer explicit nix-store path (known on this system), then PATH.
        string[] candidates =
        [
            "/nix/store/mvid2kvhzvwhp4lpnngjcg41q7lr3qy3-yt-dlp-2026.11.23/bin/yt-dlp",
            "yt-dlp"
        ];

        foreach (string name in candidates)
        {
            if (Path.IsPathRooted(name))
            {
                if (File.Exists(name))
                    return name;
            }
            else
            {
                return name; // let Process.Start resolve from PATH
            }
        }

        return null;
    }

    private void KillProcess()
    {
        Process? proc;
        lock (_lock)
        {
            proc = _process;
            _process = null;
        }
        try
        {
            if (proc is { HasExited: false })
            {
                try { proc.Kill(entireProcessTree: true); } catch { try { proc.Kill(); } catch { } }
            }
        }
        catch { }
        finally
        {
            proc?.Dispose();
        }
    }

    private static void TrySignal(Process proc, string signal)
    {
        try
        {
            // use kill to send signal to process
            var psi = new ProcessStartInfo
            {
                FileName = "kill",
                UseShellExecute = false,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            psi.ArgumentList.Add(signal);
            psi.ArgumentList.Add(proc.Id.ToString());
            using var p = Process.Start(psi);
            p?.WaitForExit(1000);
        }
        catch { }
    }
}

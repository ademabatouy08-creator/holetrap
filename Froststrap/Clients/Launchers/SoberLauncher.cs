// SPDX-FileCopyrightText: 2026 Froststrap
//
// SPDX-License-Identifier: MPL-2.0

using Froststrap.Clients.Contracts;
using Froststrap.Clients.Model;
using Froststrap.Clients.Providers;

namespace Froststrap.Clients.Launchers;

internal sealed class SoberLauncher(IClientLayout layout, FlatpakProcessService processes, ISettingsSync settings) : IClientLauncher
{
    private const string LatestLogName = "latest.log";
    private const int ReadyPollIntervalMs = 50;

    private static readonly TimeSpan ReadyTimeout = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan ServiceStartTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ServiceProcessTimeout = ReadyTimeout;

    private static readonly string[] DisplayVariables = ["DISPLAY", "WAYLAND_DISPLAY", "XAUTHORITY"];

    // NVIDIA PRIME offload for the GTX GPU. Do not add __GLX_VENDOR_LIBRARY_NAME=nvidia here:
    // inside the Flatpak sandbox it makes Vulkan fail to load and Sober shows a black screen.
    private const string FlatpakEnvArgs =
        "--env=__NV_PRIME_RENDER_OFFLOAD=1 --env=__VK_LAYER_NV_optimus=NVIDIA_only";

    public async Task<LaunchResult> LaunchAsync(
        ClientInstall install,
        LaunchRequest request,
        CancellationToken cancellationToken = default)
    {
        ApplyLaunchSettings();

        KillPreviousGamescope();

        // Only kill Sober if it is actually running; avoid the flatpak subprocess and wait otherwise.
        if (processes.IsRunning())
        {
            processes.KillApp();
            await Task.Delay(250, cancellationToken);
        }

        string commandLine = request.CommandLine ?? string.Empty;

        if (request.JoinData is not null && BuildSoberUri(request.JoinData) is { } soberUri)
        {
            App.Logger.Info($"Translating launch command for Sober: {soberUri}");
            commandLine = soberUri;
        }
        App.Logger.Debug($"Launching Sober via flatpak with args: {commandLine}");

        var launchTime = DateTime.UtcNow;

        int pid;
        if (BuildStretchLaunch(commandLine, processes.FlatpakId) is { } stretch)
        {
            App.Logger.Info($"Launching Sober with custom stretch ({App.Settings.Prop.CustomStretchResolution}) via gamescope");
            pid = Launch(stretch.FileName, stretch.Arguments);
        }
        else
        {
            pid = await TryLaunchAsServiceAsync(commandLine, launchTime, cancellationToken) ?? LaunchDirectly(commandLine);
        }

        App.Logger.Info($"Sober launched with PID {pid}");

        string latestLog = Path.Combine(install.LogsRoot!, LatestLogName);

        return new LaunchResult
        {
            Started = true,
            Pid = pid,
            WaitUntilReadyAsync = token => WaitForReadySignalAsync(latestLog, launchTime, token)
        };
    }

    private int LaunchDirectly(string commandLine)
        => Launch("flatpak", $"run {FlatpakEnvArgs} {processes.FlatpakId} {commandLine}");

    /// <summary>
    /// Stops a gamescope instance that HoleStrap started for Sober before, so a new
    /// stretch resolution is not hidden behind the old fullscreen window.
    /// </summary>
    private static string NormalizeStretchFilter(string? filter)
    {
        return (filter ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "fsr" => "fsr",
            "nis" => "nis",
            "linear" => "linear",
            "nearest" => "nearest",
            "pixel" => "pixel",
            _ => "fsr"
        };
    }

    private static void KillPreviousGamescope()
    {
        if (!OperatingSystem.IsLinux())
            return;

        try
        {
            foreach (string directory in Directory.EnumerateDirectories("/proc"))
            {
                if (!int.TryParse(Path.GetFileName(directory), out int pid) || pid == Environment.ProcessId)
                    continue;

                string cmdline;
                try
                {
                    cmdline = File.ReadAllText(Path.Combine(directory, "cmdline")).Replace('\0', ' ');
                }
                catch
                {
                    continue;
                }

                if (!cmdline.Contains("gamescope", StringComparison.OrdinalIgnoreCase)
                    || !cmdline.Contains("org.vinegarhq.Sober", StringComparison.Ordinal))
                    continue;

                try
                {
                    using Process process = Process.GetProcessById(pid);
                    process.Kill();
                    if (!process.WaitForExit(2000))
                        App.Logger.Warn($"Previous gamescope instance (PID {pid}) did not exit within 2 seconds.");
                    else
                        App.Logger.Info($"Stopped previous gamescope instance (PID {pid}).");
                }
                catch
                {
                }
            }
        }
        catch (Exception ex)
        {
            App.Logger.Warn($"Could not stop previous gamescope instance: {ex.Message}");
        }
    }

    private static int Launch(string fileName, string arguments)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            UseShellExecute = false,
        };

        using var process = Process.Start(startInfo)!;
        return process.Id;
    }

    /// <summary>
    /// Builds a gamescope command that renders the game at the custom resolution and stretches
    /// it to the full screen. Returns null when the option is off, the resolution is invalid
    /// or gamescope is not installed.
    /// </summary>
    private static (string FileName, string Arguments)? BuildStretchLaunch(string commandLine, string flatpakId)
    {
        if (!App.Settings.Prop.CustomStretchEnabled)
            return null;

        string resolution = App.Settings.Prop.CustomStretchResolution;
        if (!TryParseResolution(resolution, out int width, out int height))
        {
            App.Logger.Warn($"Custom stretch is on but '{resolution}' is not a valid resolution (for example 1280x960). Launching Sober without stretch.");
            return null;
        }

        if (ResolveGamescope() is not { } gamescope)
        {
            App.Logger.Warn("Custom stretch is on but gamescope was not found. Launching Sober without stretch.");
            return null;
        }

        (int outputWidth, int outputHeight) = ResolveOutputResolution();

        bool waylandSession = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("WAYLAND_DISPLAY"));
        bool hasX11 = !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY"));

        var options = new List<string>
        {
            "-w", width.ToString(CultureInfo.InvariantCulture),
            "-h", height.ToString(CultureInfo.InvariantCulture),
            "-W", outputWidth.ToString(CultureInfo.InvariantCulture),
            "-H", outputHeight.ToString(CultureInfo.InvariantCulture),
            "-S", "stretch",
            "-f",
        };

        string filter = NormalizeStretchFilter(App.Settings.Prop.CustomStretchFilter);
        if (!string.IsNullOrEmpty(filter))
        {
            options.Add("-F");
            options.Add(filter);
        }

        // On Hyprland/Wayland, run gamescope as a native Wayland client (default backend)
        // and expose its Wayland socket so Sober can use it for stable pointer lock.
        // Avoid --force-grab-cursor: it can make the camera snap back on some setups.
        // (The old SDL/X11 nesting avoided a pointer-lock freeze but caused tearing.)
        if (waylandSession)
            options.Add("--expose-wayland");

        string arguments = $"{string.Join(' ', options)} -- flatpak run {FlatpakEnvArgs} {flatpakId} {commandLine}";
        App.Logger.Debug($"Gamescope stretch command: {gamescope} {arguments}");
        return (gamescope, arguments);
    }

    /// <summary>
    /// Returns the resolution of the monitor that holds the launcher window, used as the
    /// gamescope output size (-W/-H). On X11 Avalonia reports the whole virtual screen
    /// (every monitor combined), so this asks xrandr for the individual monitors first.
    /// Falls back to 1920x1080 when no window/screen is available.
    /// </summary>
    private static (int Width, int Height) ResolveOutputResolution()
    {
        try
        {
            (int Width, int Height) ReadScreens()
            {
                var lifetime = Avalonia.Application.Current?.ApplicationLifetime as Avalonia.Controls.ApplicationLifetimes.IClassicDesktopStyleApplicationLifetime;
                var window = lifetime?.MainWindow ?? lifetime?.Windows.FirstOrDefault();

                if (OperatingSystem.IsLinux() && TryReadXrandrOutput(window, out int xrandrWidth, out int xrandrHeight))
                    return (xrandrWidth, xrandrHeight);

                var bounds = window?.Screens.Primary?.Bounds ?? window?.Screens.All.FirstOrDefault()?.Bounds;
                if (bounds is { Width: > 0, Height: > 0 } b)
                    return (b.Width, b.Height);
                return (1920, 1080);
            }

            return Avalonia.Threading.Dispatcher.UIThread.CheckAccess()
                ? ReadScreens()
                : Avalonia.Threading.Dispatcher.UIThread.Invoke(ReadScreens);
        }
        catch
        {
            return (1920, 1080);
        }
    }

    /// <summary>
    /// Parses `xrandr --query` and returns the size of the connected monitor that contains
    /// the launcher window. Avoids the combined X11 screen size when several monitors are attached.
    /// </summary>
    private static bool TryReadXrandrOutput(Avalonia.Controls.Window? window, out int width, out int height)
    {
        width = 0;
        height = 0;

        (int X, int Y)? point = null;
        try
        {
            if (window is not null)
            {
                double scaling = window.RenderScaling;
                var position = window.Position;
                point = (
                    position.X + (int)(window.ClientSize.Width * scaling / 2),
                    position.Y + (int)(window.ClientSize.Height * scaling / 2));
            }
        }
        catch
        {
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = "xrandr",
                Arguments = "--query",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            using var process = Process.Start(startInfo);
            if (process is null)
                return false;

            string output = process.StandardOutput.ReadToEnd();
            if (!process.WaitForExit(1000))
            {
                try { process.Kill(); } catch { }
                return false;
            }

            if (process.ExitCode != 0)
                return false;

            var monitors = new List<(int Width, int Height, int X, int Y, bool Primary)>();
            var regex = new Regex(@"^\S+ connected( primary)? (\d+)x(\d+)\+(-?\d+)\+(-?\d+)", RegexOptions.Multiline);

            foreach (Match match in regex.Matches(output))
            {
                int monitorWidth = int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture);
                int monitorHeight = int.Parse(match.Groups[3].Value, CultureInfo.InvariantCulture);
                int monitorX = int.Parse(match.Groups[4].Value, CultureInfo.InvariantCulture);
                int monitorY = int.Parse(match.Groups[5].Value, CultureInfo.InvariantCulture);

                if (monitorWidth > 0 && monitorHeight > 0)
                    monitors.Add((monitorWidth, monitorHeight, monitorX, monitorY, match.Groups[1].Success));
            }

            if (monitors.Count == 0)
                return false;

            int index = -1;

            if (point is { } p)
                index = monitors.FindIndex(m => p.X >= m.X && p.X < m.X + m.Width && p.Y >= m.Y && p.Y < m.Y + m.Height);

            if (index < 0)
                index = monitors.FindIndex(m => m.Primary);

            if (index < 0)
                index = 0;

            (width, height) = (monitors[index].Width, monitors[index].Height);
            return true;
        }
        catch (Exception ex)
        {
            App.Logger.Debug($"xrandr output resolution lookup failed: {ex.Message}");
            return false;
        }
    }

    private static string? ResolveGamescope()
    {
        if (ResolveOnPath("gamescope") is { } onPath)
            return onPath;

        string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        string[] candidates =
        [
            "/run/current-system/sw/bin/gamescope",
            "/usr/bin/gamescope",
            "/usr/local/bin/gamescope",
            Path.Combine(home, ".nix-profile/bin/gamescope"),
            Path.Combine(home, ".local/bin/gamescope")
        ];

        return candidates.FirstOrDefault(File.Exists);
    }

    private static bool TryParseResolution(string? text, out int width, out int height)
    {
        width = 0;
        height = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        string[] parts = text.ToLowerInvariant().Replace('×', 'x').Split('x');
        if (parts.Length != 2)
            return false;

        if (!int.TryParse(parts[0].Trim(), out width) || !int.TryParse(parts[1].Trim(), out height))
            return false;

        return width is >= 160 and <= 7680 && height is >= 160 and <= 7680;
    }

    private async Task<int?> TryLaunchAsServiceAsync(string commandLine, DateTime launchTime, CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsLinux()
            || ResolveOnPath("systemd-run") is not { } systemdRun
            || ResolveOnPath("flatpak") is not { } flatpak)
            return null;

        string passthrough = string.Concat(DisplayVariables
            .Where(name => !string.IsNullOrEmpty(Environment.GetEnvironmentVariable(name)))
            .Select(name => $" --setenv={name}"));

        string unit = $"froststrap-sober-{DateTime.UtcNow:yyyyMMddHHmmssfff}";

        var startInfo = new ProcessStartInfo
        {
            FileName = systemdRun,
            Arguments = $"--user --collect --quiet --expand-environment=no --unit={unit} "
                + $"\"--description=Roblox (Sober), launched by Froststrap\"{passthrough} "
                + $"\"{flatpak}\" run {FlatpakEnvArgs} {processes.FlatpakId} {commandLine}",
            UseShellExecute = false,
            RedirectStandardError = true,
        };

        try
        {
            using var runner = Process.Start(startInfo);
            if (runner is null)
                return null;

            Task<string> stderr = runner.StandardError.ReadToEndAsync(cancellationToken);

            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
            {
                timeout.CancelAfter(ServiceStartTimeout);

                try
                {
                    await runner.WaitForExitAsync(timeout.Token);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    runner.Kill();
                    App.Logger.Warn($"systemd-run didn't start Sober within {ServiceStartTimeout.TotalSeconds:F0}s, launching it directly");
                    return null;
                }
            }

            if (runner.ExitCode != 0)
            {
                App.Logger.Warn($"systemd-run couldn't start Sober (exit {runner.ExitCode}): {(await stderr).Trim()}. Launching it directly");
                return null;
            }
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            App.Logger.Warn($"systemd-run couldn't be started ({ex.Message}), launching Sober directly");
            return null;
        }

        App.Logger.Info($"Started Sober as systemd user service {unit}.service");

        var deadline = DateTime.UtcNow + ServiceProcessTimeout;
        while (DateTime.UtcNow < deadline)
        {
            if (FindSoberProcess(launchTime) is { } pid)
                return pid;

            await Task.Delay(ReadyPollIntervalMs, cancellationToken);
        }

        App.Logger.Warn($"Sober's service started but its process didn't appear within {ServiceProcessTimeout.TotalSeconds:F0}s, so it won't be tracked");
        return 0;
    }

    private int? FindSoberProcess(DateTime launchTime)
    {
        var running = processes.FindAllPlayer();
        try
        {
            return running
                .Select(process => (process.Id, Started: TryGetStartTime(process)))
                .Where(p => p.Started is null || p.Started >= launchTime.AddSeconds(-2))
                .OrderBy(p => p.Started ?? DateTime.MaxValue)
                .Select(p => (int?)p.Id)
                .FirstOrDefault();
        }
        finally
        {
            foreach (var process in running)
                process.Dispose();
        }
    }

    private static DateTime? TryGetStartTime(Process process)
    {
        try
        {
            return process.StartTime.ToUniversalTime();
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
        {
            return null;
        }
    }

    private static string? ResolveOnPath(string executable)
        => (Environment.GetEnvironmentVariable("PATH") ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(Path.IsPathFullyQualified)
            .Select(directory => Path.Combine(directory, executable))
            .FirstOrDefault(File.Exists);

    /// Rebuilds parsed launch data into a <c>roblox://experiences/start</c> deeplink,
    /// the only launch format Sober understands. Returns null when there is nothing
    /// to join, so the original launch command is left untouched.
    private static string? BuildSoberUri(GameJoinData joinData)
    {
        if (joinData.PlaceId is not long placeId || placeId <= 0)
            return null;

        bool isPlayTogether = joinData.JoinType == GameJoinType.RequestPlayTogetherGame;
        string uri = $"roblox://experiences/start?placeId={placeId}";

        if (joinData.AccessCode is not null)
            uri += $"&accessCode={joinData.AccessCode}";
        else if (!isPlayTogether && joinData.JobId is not null)
            uri += $"&gameInstanceId={joinData.JobId}";
        return uri;
    }

    private void ApplyLaunchSettings()
    {
        if (App.Settings.Prop.EnableActivityTracking && App.Settings.Prop.ShowServerDetails)
            settings.SetPreset("ServerLocationIndicatorEnabled", "false");

        if (App.Settings.Prop.EnableActivityTracking && App.Settings.Prop.UseDiscordRichPresence)
        {
            settings.SetPreset("DiscordRpcEnabled", "false");
            settings.SetPreset("DiscordRpcShowJoinButton", "false");
        }

        if (App.Settings.Prop.EnableActivityTracking && App.Settings.Prop.UseDisableAppPatch)
            settings.SetPreset("CloseOnLeave", "false");

        settings.Save();
    }

    private async Task WaitForReadySignalAsync(string latestLog, DateTime launchTime, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + ReadyTimeout;

        try
        {
            while (DateTime.UtcNow < deadline)
            {
                if (File.Exists(latestLog) && File.GetLastWriteTimeUtc(latestLog) >= launchTime)
                    break;

                await Task.Delay(ReadyPollIntervalMs, cancellationToken);
            }

            if (!File.Exists(latestLog))
            {
                App.Logger.Info($"{LatestLogName} not found at {latestLog}, closing dialog.");
                return;
            }

            App.Logger.Info($"Tailing {latestLog} for ready signal...");

            using var stream = new FileStream(latestLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var reader = new StreamReader(stream);

            while (DateTime.UtcNow < deadline)
            {
                string? line = await reader.ReadLineAsync(cancellationToken);

                if (line is null)
                {
                    await Task.Delay(ReadyPollIntervalMs, cancellationToken);
                    continue;
                }

                if (layout.ReadySignals.Any(signal => line.Contains(signal, StringComparison.Ordinal)))
                {
                    App.Logger.Debug("Sober window ready, closing bootstrapper dialog.");
                    return;
                }
            }

            App.Logger.Warn("Timed out waiting for Sober ready signal, closing dialog.");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            App.Logger.Error($"Log watcher error: {ex.Message} — closing dialog.");
        }
    }
}

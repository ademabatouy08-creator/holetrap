// SPDX-FileCopyrightText: 2026 Froststrap
// Copyright (C) Froststrap Team
//
// SPDX-License-Identifier: MPL-2.0

using System.Runtime.InteropServices;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace Froststrap.Utility
{
    internal static class Shortcut
    {
        private const int MaxFileNameLength = 100;

        private static GenericTriState _loadStatus = GenericTriState.Unknown;

        private static string? _froststrapIconPath;
        private static readonly Lock _iconLock = new();

        public static string GetFroststrapIconPath()
        {
            if (_froststrapIconPath != null && File.Exists(_froststrapIconPath))
                return _froststrapIconPath;

            lock (_iconLock)
            {
                if (_froststrapIconPath != null && File.Exists(_froststrapIconPath))
                    return _froststrapIconPath;

                try
                {
                    string iconPath = Path.Combine(Paths.Base, "froststrap.png");

                    if (File.Exists(iconPath))
                    {
                        _froststrapIconPath = iconPath;
                        return iconPath;
                    }

                    var uri = new Uri("avares://Froststrap/Resources/Froststrap.png");
                    using var pngStream = AssetLoader.Open(uri);
                    _ = pngStream ?? throw new FileNotFoundException("Embedded Froststrap.png not found.");

                    using var fileStream = File.Create(iconPath);
                    pngStream.CopyTo(fileStream);

                    _froststrapIconPath = iconPath;
                    return iconPath;
                }
                catch (Exception ex)
                {
                    App.Logger.Error($"Failed to extract icon: {ex.Message}");
                    return "application-x-executable";
                }
            }
        }

        public static string ResolvePath(string lnkPath)
        {
            if (OperatingSystem.IsLinux())
                return Path.ChangeExtension(lnkPath, ".desktop");
            if (OperatingSystem.IsMacOS() && !lnkPath.EndsWith(".app", StringComparison.Ordinal))
                return lnkPath + ".app";
            return lnkPath;
        }

        public static async Task<bool> Create(string exePath, string exeArgs, string lnkPath, string? iconPath = null, bool overwrite = false)
        {
            string resolvedPath = ResolvePath(lnkPath);

            try
            {
                if (File.Exists(resolvedPath))
                {
                    if (!overwrite)
                        return true;

                    File.Delete(resolvedPath);
                }

                if (OperatingSystem.IsWindows())
                    CreateWindowsShortcut(exePath, exeArgs, lnkPath, iconPath);
                else if (OperatingSystem.IsMacOS())
                    CreateMacOsShortcut(exePath, exeArgs, lnkPath);
                else if (OperatingSystem.IsLinux())
                    CreateLinuxShortcut(exePath, exeArgs, lnkPath, iconPath);

                if (!File.Exists(resolvedPath))
                    return false;

                if (_loadStatus != GenericTriState.Successful)
                    _loadStatus = GenericTriState.Successful;

                return true;
            }
            catch (Exception ex)
            {
                App.Logger.Error($"Failed to create a shortcut for {resolvedPath}! {ex}");

                if (_loadStatus != GenericTriState.Failed)
                {
                    _loadStatus = GenericTriState.Failed;
                    await Frontend.ShowMessageBox(Strings.Dialog_CannotCreateShortcuts, MessageBoxImage.Warning);
                }

                return false;
            }
        }

        public static void Delete(string lnkPath)
        {
            // Always try to clean up the raw path too in case an old .lnk was left behind.
            if (File.Exists(lnkPath))
                File.Delete(lnkPath);

            string resolvedPath = ResolvePath(lnkPath);
            if (File.Exists(resolvedPath))
                File.Delete(resolvedPath);

            if (OperatingSystem.IsLinux())
            {
                string appMenuPath = Path.Combine(
                    GetLinuxAppMenuDir(),
                    Path.GetFileName(resolvedPath)
                );
                if (File.Exists(appMenuPath))
                    File.Delete(appMenuPath);
            }
        }

        public static async Task CreateGameShortcut(
            string appPath,
            string placeId,
            string? jobId,
            string? accessCode,
            Bitmap? icon,
            Action<string>? onStatus = null)
        {
            string argData = placeId;
            if (!string.IsNullOrEmpty(jobId)) argData += $";{jobId}";
            if (!string.IsNullOrEmpty(accessCode)) argData += $";{accessCode}";

            string safeName = SanitizeFileName(placeId); // caller should pass display name; kept generic here
            string lnkPath = Path.Combine(Paths.Desktop, $"{safeName}.lnk");

            string? finalIconPath = null;

            if (icon != null)
            {
                try
                {
                    onStatus?.Invoke("Saving icon...");

                    string shortcutsIconDir = Path.Combine(Paths.Cache, "Game Shortcuts");
                    Directory.CreateDirectory(shortcutsIconDir);

                    using var ms = new MemoryStream();
                    icon.Save(ms, PngBitmapEncoderOptions.Default);
                    byte[] imageBytes = ms.ToArray();

                    string hash = ComputeHash(imageBytes);
                    string icoPath = Path.Combine(shortcutsIconDir, $"{hash}.ico");

                    if (!File.Exists(icoPath))
                    {
                        onStatus?.Invoke("Converting icon...");
                        using var icoFile = File.Create(icoPath);
                        SaveBitmapAsIcon(icon, icoFile);
                    }

                    finalIconPath = icoPath;
                }
                catch (Exception ex)
                {
                    App.Logger.Error($"Icon processing failed: {ex.Message}");
                }
            }

            onStatus?.Invoke("Creating...");
            if (!await Create(appPath, $"--game-shortcut \"{argData}\"", lnkPath, finalIconPath, overwrite: true))
                throw new IOException("The game shortcut was not created");
        }

        public static Task CreateGameShortcut(
            string appPath,
            string displayName,
            string placeId,
            string? jobId,
            string? accessCode,
            string? linkCode,
            Bitmap? icon,
            Action<string>? onStatus = null)
        {
            string safeName = SanitizeFileName(displayName);
            string lnkPath = Path.Combine(Paths.Desktop, $"{safeName}.lnk");

            // Delegate with the resolved lnk path baked in via a local wrapper.
            return CreateGameShortcutInternal(appPath, placeId, jobId, accessCode, linkCode, icon, lnkPath, onStatus);
        }

        private static async Task CreateGameShortcutInternal(
            string appPath,
            string placeId,
            string? jobId,
            string? accessCode,
            string? linkCode,
            Bitmap? icon,
            string lnkPath,
            Action<string>? onStatus)
        {
            string deeplink = $"roblox://experiences/start?placeId={placeId}";
            if (!string.IsNullOrEmpty(accessCode))
                deeplink += $"&accessCode={Uri.EscapeDataString(accessCode)}";
            else if (!string.IsNullOrEmpty(jobId))
                deeplink += $"&gameInstanceId={Uri.EscapeDataString(jobId)}";
            else if (!string.IsNullOrEmpty(linkCode))
                deeplink += $"&linkCode={Uri.EscapeDataString(linkCode)}";

            string? finalIconPath = null;

            if (icon != null)
            {
                try
                {
                    onStatus?.Invoke("Saving icon...");

                    string shortcutsIconDir = Path.Combine(Paths.Cache, "Game Shortcuts");
                    Directory.CreateDirectory(shortcutsIconDir);

                    using var ms = new MemoryStream();
                    icon.Save(ms, PngBitmapEncoderOptions.Default);
                    byte[] imageBytes = ms.ToArray();

                    string hash = ComputeHash(imageBytes);
                    string icoPath = Path.Combine(shortcutsIconDir, $"{hash}.ico");

                    if (!File.Exists(icoPath))
                    {
                        onStatus?.Invoke("Converting icon...");
                        using var icoFile = File.Create(icoPath);
                        SaveBitmapAsIcon(icon, icoFile);
                    }

                    finalIconPath = icoPath;
                }
                catch (Exception ex)
                {
                    App.Logger.Error($"Icon processing failed: {ex.Message}");
                }
            }

            onStatus?.Invoke("Creating...");

            if (!await Create(appPath, $"-p \"{deeplink}\"", lnkPath, finalIconPath, overwrite: true))
                throw new IOException("The game shortcut was not created");
        }

        private static unsafe void CreateWindowsShortcut(
            string exePath,
            string exeArgs,
            string lnkPath,
            string? iconPath
        )
        {
            Guid clsid = new("00021401-0000-0000-C000-000000000046");
            Guid iid = new("000214F9-0000-0000-C000-000000000046");
            const uint CLSCTX_INPROC_SERVER = 0x1;

            int hr = CoCreateInstance(ref clsid, IntPtr.Zero, CLSCTX_INPROC_SERVER, ref iid, out IntPtr shellLink);
            Marshal.ThrowExceptionForHR(hr);

            IntPtr persistFile = IntPtr.Zero;

            try
            {
                Guid persistFileIid = new("0000010b-0000-0000-C000-000000000046");
                hr = QueryInterface(shellLink, ref persistFileIid, out persistFile);
                Marshal.ThrowExceptionForHR(hr);

                SetShellLinkString(shellLink, 20, exePath);
                SetShellLinkString(shellLink, 11, exeArgs);
                SetShellLinkString(shellLink, 9, Path.GetDirectoryName(exePath) ?? string.Empty);

                var finalIconPath = string.IsNullOrWhiteSpace(iconPath)
                    ? exePath
                    : iconPath;

                SetShellLinkIconLocation(shellLink, finalIconPath, 0);

                hr = SavePersistFile(persistFile, lnkPath);
                Marshal.ThrowExceptionForHR(hr);
            }
            finally
            {
                if (persistFile != IntPtr.Zero)
                    ReleaseComObject(persistFile);

                ReleaseComObject(shellLink);
            }
        }

        [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
        [DllImport("ole32.dll", ExactSpelling = true, PreserveSig = true)]
        private static extern int CoCreateInstance(
            ref Guid rclsid,
            IntPtr pUnkOuter,
            uint dwClsContext,
            ref Guid riid,
            out IntPtr ppv);

        private static unsafe int QueryInterface(IntPtr obj, ref Guid riid, out IntPtr ppv)
        {
            Guid iid = riid;
            IntPtr result = IntPtr.Zero;
            int hr;

            Guid* iidPtr = &iid;
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, Guid*, IntPtr*, int>)(*(IntPtr**)obj)[0];
            hr = fn(obj, iidPtr, &result);

            ppv = result;
            return hr;
        }

        private static unsafe int SetShellLinkString(IntPtr obj, int slot, string value)
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, char*, int>)(*(IntPtr**)obj)[slot];

            fixed (char* valuePtr = value)
                return fn(obj, valuePtr);
        }

        private static unsafe int SetShellLinkIconLocation(IntPtr obj, string path, int index)
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, char*, int, int>)(*(IntPtr**)obj)[17];

            fixed (char* pathPtr = path)
                return fn(obj, pathPtr, index);
        }

        private static unsafe int SavePersistFile(IntPtr obj, string path)
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, char*, int, int>)(*(IntPtr**)obj)[6];

            fixed (char* pathPtr = path)
                return fn(obj, pathPtr, 1);
        }

        private static unsafe void ReleaseComObject(IntPtr obj)
        {
            var fn = (delegate* unmanaged[Stdcall]<IntPtr, uint>)(*(IntPtr**)obj)[2];
            fn(obj);
        }

        // idk if these will work at all
        private static void CreateMacOsShortcut(string exePath, string exeArgs, string appBundlePath)
        {
            if (!appBundlePath.EndsWith(".app", StringComparison.OrdinalIgnoreCase))
                appBundlePath += ".app";

            string contentsDir = Path.Combine(appBundlePath, "Contents");
            string macOsDir = Path.Combine(contentsDir, "MacOS");

            Directory.CreateDirectory(macOsDir);

            string scriptPath = Path.Combine(macOsDir, "launcher");
            File.WriteAllText(scriptPath,
                $"""
                #!/bin/bash
                exec "{exePath}" {exeArgs}
                """);

            Process.Start("chmod", $"+x \"{scriptPath}\"")?.WaitForExit();

            File.WriteAllText(Path.Combine(contentsDir, "Info.plist"),
                $"""
                <?xml version="1.0" encoding="UTF-8"?>
                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN"
                    "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                <plist version="1.0">
                <dict>
                    <key>CFBundleExecutable</key>  <string>launcher</string>
                    <key>CFBundleIdentifier</key>  <string>com.froststrap.shortcut</string>
                    <key>CFBundleName</key>         <string>{Path.GetFileNameWithoutExtension(appBundlePath)}</string>
                    <key>CFBundleVersion</key>      <string>1.0</string>
                </dict>
                </plist>
                """);
        }

        private static void CreateLinuxShortcut(string exePath, string exeArgs, string desktopPath, string? iconPath)
        {
            string finalDesktopPath = Path.ChangeExtension(desktopPath, ".desktop");
            string appName = Path.GetFileNameWithoutExtension(finalDesktopPath);
            string icon = string.IsNullOrEmpty(iconPath) ? GetFroststrapIconPath() : iconPath;
            string launcher = EnsureLinuxLauncher(exePath);

            string content =
                $"""
                [Desktop Entry]
                Type=Application
                Name={appName}
                Exec="{launcher}" {exeArgs}
                Icon={icon}
                Terminal=false
                
                """;

            File.WriteAllText(finalDesktopPath, content);
            Process.Start("chmod", $"+x \"{finalDesktopPath}\"")?.WaitForExit();

            // also put in a directory that app launchers index
            string appsDir = GetLinuxAppMenuDir();
            Directory.CreateDirectory(appsDir);
            string appMenuPath = Path.Combine(appsDir, Path.GetFileName(finalDesktopPath));
            File.WriteAllText(appMenuPath, content);
        }

        /// <summary>
        /// Writes a small launcher script that sets up native library paths (required on NixOS,
        /// and on systems without system-wide fontconfig) and then starts the app. The script is
        /// also used for AppImages so that no FUSE mount is needed.
        /// </summary>
        private static string EnsureLinuxLauncher(string exePath)
        {
            string launcherPath = Path.Combine(Paths.Base, "holestrap-launcher.sh");
            string quotedExe = "'" + exePath.Replace("'", "'\\''") + "'";

            string content =
                $$"""
                #!/bin/sh
                # Generated by HoleStrap for desktop shortcuts.
                EXE={{quotedExe}}
                DIR="$(dirname "$(readlink -f "$EXE")")"
                export DOTNET_ROOT="$DIR"
                LD_PATH="$DIR/libs:$DIR"
                if [ -d /nix/store ]; then
                  for d in /nix/store/*-fontconfig-*/lib /nix/store/*-libx11-*/lib /nix/store/*-libice-*/lib /nix/store/*-libsm-*/lib /nix/store/*-icu4c-*/lib; do
                    [ -d "$d" ] && LD_PATH="$LD_PATH:$d"
                  done
                fi
                export LD_LIBRARY_PATH="$LD_PATH${LD_LIBRARY_PATH:+:$LD_LIBRARY_PATH}"
                case "$EXE" in
                  *.AppImage) exec env APPIMAGE_EXTRACT_AND_RUN=1 "$EXE" "$@" ;;
                  *) exec "$EXE" "$@" ;;
                esac
                """;

            File.WriteAllText(launcherPath, content);
            Process.Start("chmod", $"+x \"{launcherPath}\"")?.WaitForExit();
            return launcherPath;
        }

        private static string GetLinuxAppMenuDir() =>
            Path.Combine(Paths.UserProfile, ".local", "share", "applications");

        /// <summary>
        /// Rewrites existing Linux shortcuts so they go through the launcher script.
        /// Older versions wrote a direct Exec line that fails without native libraries on NixOS.
        /// Safe to call on every start.
        /// </summary>
        public static void RepairLinuxShortcuts()
        {
            if (!OperatingSystem.IsLinux())
                return;

            try
            {
                RepairInstallLauncher();
                string launcher = EnsureLinuxLauncher(Paths.Process);

                foreach (string dir in new[] { Paths.Desktop, GetLinuxAppMenuDir() })
                {
                    if (!Directory.Exists(dir))
                        continue;

                    foreach (string file in Directory.EnumerateFiles(dir, "*.desktop"))
                    {
                        try
                        {
                            RepairLinuxShortcutFile(file, launcher);
                        }
                        catch (Exception ex)
                        {
                            App.Logger.Error($"Failed to repair desktop shortcut {file}: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                App.Logger.Error($"Failed to repair Linux shortcuts: {ex.Message}");
            }
        }

        /// <summary>
        /// Updates the install.sh launcher so the AppImage keeps extracting on restart (needed without FUSE).
        /// Safe to call on every start.
        /// </summary>
        private static void RepairInstallLauncher()
        {
            try
            {
                string path = Path.Combine(Paths.UserProfile, ".local", "bin", "holestrap");

                if (!File.Exists(path))
                    return;

                string text = File.ReadAllText(path);
                string updated = text.Replace(
                    "exec \"$APPIMAGE\" --appimage-extract-and-run \"$@\"",
                    "exec env APPIMAGE_EXTRACT_AND_RUN=1 \"$APPIMAGE\" \"$@\"",
                    StringComparison.Ordinal);

                if (updated == text)
                    return;

                File.WriteAllText(path, updated);
                App.Logger.Info("Updated the HoleStrap install launcher to set APPIMAGE_EXTRACT_AND_RUN.");
            }
            catch (Exception ex)
            {
                App.Logger.Error($"Failed to repair the HoleStrap install launcher: {ex.Message}");
            }
        }

        private static void RepairLinuxShortcutFile(string file, string launcher)
        {
            string[] lines = File.ReadAllLines(file);
            bool changed = false;

            for (int i = 0; i < lines.Length; i++)
            {
                if (!lines[i].StartsWith("Exec=", StringComparison.Ordinal))
                    continue;

                string value = lines[i]["Exec=".Length..].TrimStart();
                (string? command, int commandLength) = ReadExecCommand(value);

                if (string.IsNullOrEmpty(command) || commandLength <= 0)
                    continue;

                if (string.Equals(command, launcher, StringComparison.Ordinal))
                    continue;

                if (!IsOwnLinuxExecutable(command))
                    continue;

                string args = value[commandLength..].Trim();
                lines[i] = string.IsNullOrEmpty(args)
                    ? $"Exec=\"{launcher}\""
                    : $"Exec=\"{launcher}\" {args}";
                changed = true;
            }

            if (!changed)
                return;

            File.WriteAllText(file, string.Join('\n', lines) + "\n");
            App.Logger.Info($"Updated desktop shortcut {file}");
        }

        private static (string? Command, int Length) ReadExecCommand(string value)
        {
            if (value.StartsWith('"'))
            {
                int end = value.IndexOf('"', 1);
                return end > 0 ? (value[1..end], end + 1) : (null, 0);
            }

            int space = value.IndexOfAny([' ', '\t']);
            return space < 0 ? (value, value.Length) : (value[..space], space);
        }

        private static bool IsOwnLinuxExecutable(string command)
        {
            string name = Path.GetFileName(command);

            if (name.Equals("froststrap", StringComparison.OrdinalIgnoreCase))
                return true;

            return name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase)
                && name.Contains("holestrap", StringComparison.OrdinalIgnoreCase);
        }

        private static void SaveBitmapAsIcon(Bitmap bitmap, Stream output)
        {
            IcoWriter.Write(bitmap, output);
        }

        public static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');

            var sb = new System.Text.StringBuilder(name.Length);
            foreach (char c in name)
            {
                if (c >= ' ' && c <= '~')
                    sb.Append(c);
            }

            string result = sb.ToString().Trim().TrimEnd('.');

            if (result.Length > MaxFileNameLength)
                result = result[..MaxFileNameLength].Trim().TrimEnd('.');

            return string.IsNullOrWhiteSpace(result) ? "Shortcut" : result;
        }

        private static string ComputeHash(byte[] data)
        {
            return FastHash.FromBytes(data);
        }
    }
}

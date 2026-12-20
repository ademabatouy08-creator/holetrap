<h1 align="center">
    HoleStrap
</h1>

<p align="center">
    HoleStrap is a cross-platform Roblox bootstrapper, focused on Linux, performance and customization.
    It is a fork of <a href="https://github.com/Froststrap/Froststrap"><strong>Froststrap</strong></a>,
    which is derived from <a href="https://github.com/fishstrap/fishstrap"><strong>Fishstrap</strong></a>.
</p>

<p align="center">
    <img src="./.resources/holestrap.webp" height="200" alt="HoleStrap logo"/>
</p>

<p align="center">
    <a href="https://github.com/Abeg-Ashford/HoleStrap"><strong>Abeg-Ashford/HoleStrap</strong></a>
</p>

## Features

- Rebranded look with the HoleStrap logo and name.
- Built-in "HoleStrap" theme (logo browns + gold accent).
- Built-in "Dirty Roblox" theme.
- "Dirty Roblox" graphics preset (extended Potato mode).
- Sober graphics presets: Competitive FPS, Balanced, Cinematic, Potato and Dirty Roblox.
- Custom Stretch: launch Roblox through gamescope with a custom stretched resolution (for example 1280x960).
- Fleasion local asset tools, FastFlag manager and profiles.
- Bootstrapper customization: custom icons and custom themes.
- Discord Rich Presence, account manager, region selector and more.
- Built-in updater on Windows, macOS and Linux.

## Install on Linux

The fastest way is the install script. It downloads the latest AppImage release
and adds HoleStrap to your application menu.

```bash
chmod +x install.sh
./install.sh
```

You can also install a local AppImage file:

```bash
./install.sh /path/to/HoleStrap.AppImage
```

The script installs HoleStrap for the current user only:

- AppImage: `~/.local/share/holestrap/holestrap.AppImage`
- Launcher: `~/.local/bin/holestrap`
- Menu entry: `~/.local/share/applications/holestrap.desktop`
- Icon: `~/.local/share/icons/hicolor/512x512/apps/holestrap.png`

Make sure `~/.local/bin` is in your `PATH` to start HoleStrap from a terminal:

```bash
holestrap
```

### Uninstall

```bash
rm -rf ~/.local/share/holestrap
rm -f ~/.local/bin/holestrap
rm -f ~/.local/share/applications/holestrap.desktop
rm -f ~/.local/share/icons/hicolor/512x512/apps/holestrap.png
```

### Notes for NixOS

If FUSE is not available, the launcher already runs the AppImage with
`--appimage-extract-and-run`, so no FUSE mount is needed.

HoleStrap needs common graphics and desktop libraries (OpenGL, Wayland/X11,
fonts, dbus). Install them in your system or run HoleStrap inside a Nix shell.

## Manual install

1. Download the latest `froststrap-linux-x86_64.AppImage` from the
   [Releases](https://github.com/Abeg-Ashford/HoleStrap/releases) page.
2. Make it executable: `chmod +x froststrap-linux-x86_64.AppImage`
3. Run it: `./froststrap-linux-x86_64.AppImage`

## Build from source

HoleStrap uses .NET 11, Rust (nightly) and a small Rust build tool (`xtask`).

With Nix (recommended):

```bash
nix develop
cargo xtask restore
cargo xtask publish --no-installers
```

`--no-installers` produces a runnable build in `.build/publish`.
Without that flag, `xtask publish` also builds installers and the Linux AppImage
in `.build/velopack` using Velopack.

Build outputs:

- `.build/publish` - published application files
- `.build/velopack` - Velopack packages, including the Linux AppImage
- `.build/dist` - `.deb`, `.rpm` and `.tar.zst` packages

## Release a new version

1. Update `<AppVersion>` in `Froststrap/Froststrap.csproj`.
2. Commit the change on `main`.
3. Push a tag that matches the version, for example `v2.0.12`:

```bash
git tag v2.0.12
git push origin v2.0.12
```

The GitHub Actions workflow builds the Linux AppImage and creates a GitHub
Release with the AppImage and `install.sh` attached.

## Credits

HoleStrap is based on Froststrap and Fishstrap. Credits and upstream licenses
stay intact.

## License

All new code revisions are licensed under the
[Mozilla Public License 2.0 (MPL-2.0)](https://opensource.org/license/mpl-2.0).

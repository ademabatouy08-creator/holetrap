<div align="center">

<img src=".resources/holestrap.webp" height="180" alt="HoleStrap logo"/>

# HoleStrap

**A Linux-focused Roblox bootstrapper.**
Performance, customization and freedom.

[![License](https://img.shields.io/badge/license-MPL--2.0-c9a227?style=flat-square)](LICENSE)
[![Platform](https://img.shields.io/badge/platform-Linux%20x86__64-6b4423?style=flat-square)](#download)
[![.NET](https://img.shields.io/badge/.NET-11-512bd4?style=flat-square)](https://dotnet.microsoft.com/)
[![Rust](https://img.shields.io/badge/Rust-nightly-dea584?style=flat-square)](https://www.rust-lang.org/)

[**Download**](#download) · [Features](#features) · [Screenshots](#screenshots) · [Build from source](#build-from-source) · [Report a bug](https://github.com/ademabatouy08-creator/holetrap/issues)

</div>

---

## About

HoleStrap is a cross-platform Roblox bootstrapper based on [Froststrap](https://github.com/Froststrap/Froststrap) and [Fishstrap](https://github.com/fishstrap/fishstrap), with a strong focus on Linux users.

It gives you graphics presets, custom resolutions, FastFlag tools, account management and a look you can make your own.

## Features

- Rebranded look with the HoleStrap logo, name and themes
- "HoleStrap" and "Dirty Roblox" themes
- Sober graphics presets: Competitive FPS, Balanced, Cinematic, Potato and Dirty Roblox
- Custom stretched resolution through Gamescope (for example `1280x960`)
- Fleasion local asset tools, FastFlag manager and profiles
- Bootstrapper customization: custom icons and custom themes
- Discord Rich Presence, account manager and region selector
- Built-in updater

## Screenshots

<div align="center">

| Quick Play | Main settings |
|:---:|:---:|
| ![Quick Play](.resources/quick-play.webp) | ![Main settings](.resources/main-settings.webp) |

| Server selector | Discord Rich Presence |
|:---:|:---:|
| ![Server selector](.resources/server-selector.webp) | ![Discord Rich Presence](.resources/rpc.webp) |

</div>

## Download

Every file below is built from `main` and attached to the [latest release](https://github.com/ademabatouy08-creator/holetrap/releases/latest).
All packages are for **Linux x86_64**.

| Format | Best for | File |
|---|---|---|
| `.deb` | Debian, Ubuntu, Mint, Pop!_OS, Zorin | [HoleStrap-linux-x64.deb](https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64.deb) |
| `.rpm` | Fedora, RHEL, openSUSE | [HoleStrap-linux-x64.rpm](https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64.rpm) |
| `.pkg.tar.zst` | Arch, Manjaro, EndeavourOS | [HoleStrap-linux-x64-archlinux.pkg.tar.zst](https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64-archlinux.pkg.tar.zst) |
| `.AppImage` | Any distribution | [HoleStrap-linux-x64.AppImage](https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64.AppImage) |

### One-command install

No AppImage, no FUSE. Pick your distribution:

**Debian / Ubuntu / Mint**
```bash
curl -fL -o /tmp/holestrap.deb https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64.deb && sudo apt install /tmp/holestrap.deb
```

**Fedora / RHEL / openSUSE**
```bash
curl -fL -o /tmp/holestrap.rpm https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64.rpm && sudo dnf install /tmp/holestrap.rpm
```

**Arch / Manjaro / EndeavourOS**
```bash
curl -fL -o /tmp/holestrap.pkg.tar.zst https://github.com/ademabatouy08-creator/holetrap/releases/latest/download/HoleStrap-linux-x64-archlinux.pkg.tar.zst && sudo pacman -U /tmp/holestrap.pkg.tar.zst
```

The packages install `froststrap` in `/usr/bin`, with a desktop entry and icon named **HoleStrap**.

### AppImage and no-root install

```bash
curl -fsSL https://raw.githubusercontent.com/ademabatouy08-creator/holetrap/main/install.sh -o install.sh
chmod +x install.sh
./install.sh
```

The script installs HoleStrap for your user only. It needs no root access.

- AppImage: `~/.local/share/holestrap/holestrap.AppImage`
- Launcher: `~/.local/bin/holestrap`
- Menu entry: `~/.local/share/applications/holestrap.desktop`

You can also install a local AppImage: `./install.sh /path/to/HoleStrap.AppImage`.

### Start HoleStrap

Launch it from your application menu, or run:

```bash
holestrap
```

### Uninstall

```bash
# .deb
sudo apt remove froststrap
# .rpm
sudo dnf remove froststrap
# Arch
sudo pacman -Rns froststrap
# AppImage install script
rm -rf ~/.local/share/holestrap ~/.local/bin/holestrap ~/.local/share/applications/holestrap.desktop ~/.local/share/icons/hicolor/512x512/apps/holestrap.png
```

## Build from source

HoleStrap uses .NET 11, Rust nightly and a small Rust build tool (`xtask`).

With Nix (recommended):

```bash
nix develop
cargo xtask restore
cargo xtask publish --no-installers
```

Without `--no-installers`, `xtask publish` also builds the Linux AppImage in `.build/velopack` and the packages in `.build/dist`.

Build outputs:

- `.build/publish` - published application files
- `.build/velopack` - Velopack packages, including the AppImage
- `.build/dist` - `.deb`, `.rpm` and Arch `.pkg.tar.zst` packages

Each push to `main` runs the **Build & Package** workflow and uploads these files as artifacts.

## Troubleshooting

**The app does not start.** On NixOS or minimal systems, start HoleStrap inside a Nix shell or install the common graphics and desktop libraries: OpenGL, Wayland/X11, fonts and D-Bus.

**No FUSE.** Use the AppImage launcher (`install.sh`). It starts the AppImage with `--appimage-extract-and-run`, so no FUSE mount is needed.

**Roblox does not launch.** HoleStrap is a bootstrapper. It does not replace the Roblox runtime, and Linux compatibility depends on the runtime and related tools.

## Contributing

Contributions, bug reports and feature requests are welcome. [Open an issue](https://github.com/ademabatouy08-creator/holetrap/issues).

## Credits

HoleStrap is based on Froststrap and Fishstrap. Original projects, contributors and upstream licenses stay credited.

## License

New code revisions are licensed under the Mozilla Public License 2.0 (MPL-2.0). See [LICENSE](LICENSE) for details.

# HoleStrap

<p align="center">
  <strong>A Linux-focused Roblox bootstrapper.</strong>
  <br>
  Performance, customization and freedom.
</p>

<p align="center">
  <a href="https://github.com/ademabatouy08-creator/holetrap/releases/latest">Download Latest Release</a>
  ·
  <a href="https://github.com/ademabatouy08-creator/holetrap/issues">Report a Bug</a>
</p>

---

## What is HoleStrap?

HoleStrap is a cross-platform Roblox bootstrapper based on Froststrap and Fishstrap, with a strong focus on Linux users.

It provides customization, graphics presets, account management and tools to improve your Roblox experience.

## Features

- Custom HoleStrap branding and themes
- Dirty Roblox graphics theme and preset
- Sober graphics presets
- Potato, Balanced, Competitive FPS and Cinematic presets
- Custom stretched resolutions through Gamescope
- FastFlag manager and profile support
- Fleasion local asset tools
- Custom icons and themes
- Discord Rich Presence
- Account manager and region selector
- Built-in updater

## Download

**Get HoleStrap from the official GitHub Releases page:**

[Download HoleStrap for Linux](https://github.com/ademabatouy08-creator/holetrap/releases/latest)

Choose the Linux AppImage matching your system.

### Linux compatibility

| Distribution | Installation method |
|---|---|
| Ubuntu | AppImage |
| Debian | AppImage |
| Linux Mint | AppImage |
| Fedora | AppImage |
| Arch Linux | AppImage |
| Manjaro | AppImage |
| EndeavourOS | AppImage |
| openSUSE | AppImage |
| Pop!_OS | AppImage |
| Zorin OS | AppImage |
| NixOS | AppImage / Nix shell |
| Other Linux distributions | AppImage, if compatible |

**Architecture:** x86_64 / AMD64

ARM64 and other architectures are not currently guaranteed to be supported.

## Easy Installation (Recommended)

Open a terminal and run:

```bash
curl -fsSL https://raw.githubusercontent.com/ademabatouy08-creator/holetrap/main/install.sh -o install.sh
chmod +x install.sh
./install.sh
```

The installer automatically downloads the latest available AppImage release and installs HoleStrap for your current user.

No root access is required.

### Start HoleStrap

After installation, launch it from your application menu or run:

```bash
~/.local/bin/holestrap
```

If `~/.local/bin` is in your PATH, simply run:

```bash
holestrap
```

## Manual Installation

1. Open the [latest releases page](https://github.com/ademabatouy08-creator/holetrap/releases/latest).
2. Download the Linux AppImage.
3. Open a terminal in your download folder.
4. Make the file executable:

```bash
chmod +x HoleStrap*.AppImage
```

5. Launch it:

```bash
./HoleStrap*.AppImage
```

## NixOS Installation

HoleStrap can be launched through its AppImage wrapper without requiring a FUSE mount.

If you encounter missing libraries, try running it inside an appropriate Nix shell.

Typical graphical dependencies include:

- OpenGL
- GTK / desktop integration libraries
- Wayland or X11 libraries
- Font libraries
- D-Bus

Compatibility may vary depending on your system configuration.

## Uninstall

HoleStrap installs files for the current user only.

To remove it:

```bash
rm -rf ~/.local/share/holestrap
rm -f ~/.local/bin/holestrap
rm -f ~/.local/share/applications/holestrap.desktop
rm -f ~/.local/share/icons/hicolor/512x512/apps/holestrap.png
```

## Troubleshooting

### AppImage does not launch

Make sure the file is executable:

```bash
chmod +x HoleStrap*.AppImage
```

### FUSE is missing

The provided launcher uses `--appimage-extract-and-run`, which avoids requiring a FUSE mount.

### Missing graphical libraries

Some distributions may require additional graphics or desktop libraries.

### Roblox does not launch

HoleStrap is a bootstrapper and does not replace the Roblox runtime.

On Linux, Roblox compatibility depends on the supported runtime environment and related tools.

## Contributing

Contributions, bug reports and feature requests are welcome.

[Open an Issue](https://github.com/ademabatouy08-creator/holetrap/issues)

## Credits

HoleStrap is based on Froststrap and Fishstrap.

Original projects, contributors and upstream licenses remain credited.

## License

New code revisions are licensed under the Mozilla Public License 2.0 (MPL-2.0).

See [LICENSE](LICENSE) for details.

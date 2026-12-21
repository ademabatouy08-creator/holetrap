#!/usr/bin/env bash
# SPDX-FileCopyrightText: 2026 HoleStrap
#
# SPDX-License-Identifier: MPL-2.0
#
# Install HoleStrap for the current user on Linux.
# Usage: ./install.sh [path-to-AppImage]

set -euo pipefail

REPO="ademabatouy08-creator/holetrap"
APP_NAME="HoleStrap"
INSTALL_DIR="$HOME/.local/share/holestrap"
APPIMAGE="$INSTALL_DIR/holestrap.AppImage"
BIN_DIR="$HOME/.local/bin"
LAUNCHER="$BIN_DIR/holestrap"
DESKTOP_DIR="$HOME/.local/share/applications"
DESKTOP_FILE="$DESKTOP_DIR/holestrap.desktop"
ICON_DIR="$HOME/.local/share/icons/hicolor/512x512/apps"
ICON_FILE="$ICON_DIR/holestrap.png"

say() { printf '==> %s\n' "$*"; }
die() { printf 'Error: %s\n' "$*" >&2; exit 1; }

command -v curl >/dev/null 2>&1 || die "curl is required."
command -v chmod >/dev/null 2>&1 || die "chmod is required."

mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$DESKTOP_DIR" "$ICON_DIR"

if [[ $# -ge 1 ]]; then
    source_file="$1"
    [[ -f "$source_file" ]] || die "File not found: $source_file"
    say "Installing local AppImage: $source_file"
    cp -f "$source_file" "$APPIMAGE"
else
    api_url="https://api.github.com/repos/$REPO/releases/latest"
    say "Looking for the latest HoleStrap release..."
    release_json="$(curl -fsSL "$api_url")" || die "Could not reach GitHub releases for $REPO."

    download_url="$(printf '%s\n' "$release_json" \
        | grep -oE '"browser_download_url"[[:space:]]*:[[:space:]]*"[^"]+\.AppImage"' \
        | head -n 1 \
        | sed -E 's/^.*"([^"]+\.AppImage)"$/\1/')"

    [[ -n "$download_url" ]] || die "No AppImage asset found in the latest release of $REPO."

    say "Downloading: $download_url"
    tmp_file="$(mktemp "$INSTALL_DIR/.holestrap.XXXXXX.AppImage")"
    trap 'rm -f "$tmp_file"' EXIT
    curl -fL --retry 3 -o "$tmp_file" "$download_url" || die "Download failed."
    mv -f "$tmp_file" "$APPIMAGE"
    trap - EXIT
fi

chmod +x "$APPIMAGE"

# Launcher wrapper. APPIMAGE_EXTRACT_AND_RUN works without FUSE,
# and is inherited by the restarted AppImage after an update.
cat > "$LAUNCHER" <<EOF
#!/usr/bin/env bash
exec env APPIMAGE_EXTRACT_AND_RUN=1 "$APPIMAGE" "\$@"
EOF
chmod +x "$LAUNCHER"

# Try to get the icon from the repository. This is optional.
if curl -fsSL -o "$ICON_FILE" \
    "https://raw.githubusercontent.com/$REPO/main/build/icon512.png" 2>/dev/null; then
    say "Icon installed."
else
    rm -f "$ICON_FILE"
    say "Icon not available, continuing without it."
fi

cat > "$DESKTOP_FILE" <<EOF
[Desktop Entry]
Type=Application
Name=$APP_NAME
Comment=HoleStrap - a Linux-focused Roblox bootstrapper
Exec=$LAUNCHER %u
Icon=holestrap
Terminal=false
Categories=Game;Utility;
MimeType=x-scheme-handler/roblox;x-scheme-handler/roblox-player;x-scheme-handler/roblox-studio;x-scheme-handler/roblox-studio-auth;x-scheme-handler/sober;
EOF

if command -v update-desktop-database >/dev/null 2>&1; then
    update-desktop-database "$DESKTOP_DIR" >/dev/null 2>&1 || true
fi

say "HoleStrap is installed."
say "Start it from your application menu, or run: $LAUNCHER"
if [[ ":$PATH:" != *":$BIN_DIR:"* ]]; then
    say "Note: $BIN_DIR is not in your PATH. Add it to run 'holestrap' directly."
fi

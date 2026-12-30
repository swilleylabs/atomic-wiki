#!/bin/sh
# Installs the latest `atomic` release. Doesn't need .NET. Run it again to upgrade.
#
#   curl -fsSL https://atomic.wiki/install.sh | sh
#
# Installs to ~/.local/bin. Set ATOMIC_INSTALL_DIR to use another folder:
#
#   curl -fsSL https://atomic.wiki/install.sh | ATOMIC_INSTALL_DIR=/usr/local/bin sh
#
# Plain POSIX sh: `sh` is dash, not bash, on Debian and Ubuntu.
set -eu

base_url="https://github.com/swilleylabs/atomic-wiki/releases/latest/download"

fail() {
    echo "error: $*" >&2
    exit 1
}

detect_platform() {
    os="$(uname -s)"
    arch="$(uname -m)"

    case "$os" in
        Darwin)
            os=osx
            # A shell running under Rosetta reports x86_64 on Apple silicon.
            if [ "$(sysctl -n hw.optional.arm64 2>/dev/null || true)" = 1 ]; then
                arch=arm64
            fi
            ;;
        Linux)
            os=linux
            if [ -f /etc/alpine-release ]; then
                fail "the prebuilt binaries need glibc, which Alpine doesn't have. Install with .NET instead: https://github.com/swilleylabs/atomic-wiki#getting-started"
            fi
            ;;
        *) fail "no prebuilt binary for $os. On Windows, run in PowerShell: irm https://atomic.wiki/install.ps1 | iex" ;;
    esac

    case "$arch" in
        arm64 | aarch64) arch=arm64 ;;
        x86_64 | amd64) arch=x64 ;;
        *) fail "no prebuilt binary for $arch processors" ;;
    esac
}

sha256() {
    if command -v sha256sum >/dev/null 2>&1; then
        sha256sum "$1" | cut -d ' ' -f 1
    elif command -v shasum >/dev/null 2>&1; then
        shasum -a 256 "$1" | cut -d ' ' -f 1
    else
        fail "need sha256sum or shasum to verify the download"
    fi
}

download() {
    curl -fsSL "$base_url/$1" -o "$tmp/$1" || fail "couldn't download $base_url/$1"
}

main() {
    command -v curl >/dev/null 2>&1 || fail "need curl to download atomic"
    detect_platform
    archive="atomic-$os-$arch.tar.gz"
    install_dir="${ATOMIC_INSTALL_DIR:-$HOME/.local/bin}"

    tmp="$(mktemp -d)"
    staged=""
    trap 'rm -rf "$tmp"; if [ -n "$staged" ]; then rm -f "$staged"; fi' EXIT
    trap 'exit 1' HUP INT TERM

    echo "Downloading $archive..."
    download "$archive"
    download checksums.txt

    expected="$(awk -v name="$archive" '$2 == name { print $1 }' "$tmp/checksums.txt")"
    [ -n "$expected" ] || fail "checksums.txt has no entry for $archive"
    actual="$(sha256 "$tmp/$archive")"
    [ "$actual" = "$expected" ] || fail "checksum mismatch for $archive: expected $expected, got $actual"

    tar -xzf "$tmp/$archive" -C "$tmp" atomic
    chmod 755 "$tmp/atomic"
    version="$("$tmp/atomic" --version)" || fail "the downloaded binary doesn't run on this machine"

    mkdir -p "$install_dir" || fail "couldn't create $install_dir"
    # Copy next to the target, then rename, so a running atomic (such as the MCP server) isn't disturbed.
    staged="$install_dir/.atomic.$$"
    cp "$tmp/atomic" "$staged" || fail "can't write to $install_dir. Set ATOMIC_INSTALL_DIR to another folder"
    mv -f "$staged" "$install_dir/atomic"

    echo "Installed $version to $install_dir/atomic"

    case ":$PATH:" in
        *":$install_dir:"*)
            found="$(command -v atomic || true)"
            if [ "$found" != "$install_dir/atomic" ]; then
                echo
                echo "note: another atomic comes first on your PATH: $found"
            fi
            echo "Get started with: atomic help"
            ;;
        *)
            echo
            echo "note: $install_dir isn't on your PATH. Add this to your shell profile (~/.zshrc or ~/.bashrc),"
            echo "      then open a new terminal:"
            echo "        export PATH=\"$install_dir:\$PATH\""
            ;;
    esac
}

# Called last, so a download cut off partway runs nothing.
main

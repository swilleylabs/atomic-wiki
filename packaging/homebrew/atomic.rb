# Homebrew formula template for `brew install swilleylabs/tap/atomic`.
#
# The live copy is Formula/atomic.rb in swilleylabs/homebrew-tap. To fill this in for a
# release, run from the root of this repository, with TAP set to your checkout of the tap:
#
#   VERSION=1.2.0
#   sums="$(curl -fsSL "https://github.com/swilleylabs/atomic-wiki/releases/download/v$VERSION/checksums.txt")"
#   sum() { echo "$sums" | awk -v name="atomic-$1.tar.gz" '$2 == name { print $1 }'; }
#   sed -e '/^#/d' -e "s/VERSION_PLACEHOLDER/$VERSION/" \
#     -e "s/SHA256_OSX_ARM64/$(sum osx-arm64)/" -e "s/SHA256_OSX_X64/$(sum osx-x64)/" \
#     -e "s/SHA256_LINUX_ARM64/$(sum linux-arm64)/" -e "s/SHA256_LINUX_X64/$(sum linux-x64)/" \
#     packaging/homebrew/atomic.rb > "$TAP/Formula/atomic.rb"
#
# The same commands work as a release workflow step, given a token that can push to the tap.
class Atomic < Formula
  desc "Local-first search, links, and MCP server for Markdown notes"
  homepage "https://atomic.wiki"
  license "MIT"

  on_macos do
    on_arm do
      url "https://github.com/swilleylabs/atomic-wiki/releases/download/vVERSION_PLACEHOLDER/atomic-osx-arm64.tar.gz"
      sha256 "SHA256_OSX_ARM64"
    end
    on_intel do
      url "https://github.com/swilleylabs/atomic-wiki/releases/download/vVERSION_PLACEHOLDER/atomic-osx-x64.tar.gz"
      sha256 "SHA256_OSX_X64"
    end
  end

  on_linux do
    on_arm do
      url "https://github.com/swilleylabs/atomic-wiki/releases/download/vVERSION_PLACEHOLDER/atomic-linux-arm64.tar.gz"
      sha256 "SHA256_LINUX_ARM64"
    end
    on_intel do
      url "https://github.com/swilleylabs/atomic-wiki/releases/download/vVERSION_PLACEHOLDER/atomic-linux-x64.tar.gz"
      sha256 "SHA256_LINUX_X64"
    end
  end

  def install
    bin.install "atomic"
  end

  test do
    assert_match version.to_s, shell_output("#{bin}/atomic --version")
    system bin/"atomic", "init"
    assert_path_exists testpath/".atomic/config.toml"
  end
end

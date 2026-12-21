#!/usr/bin/env bash
# Downloads libwpd's regression documents (about 66 MB) into ./testset, which git ignores.
# They are not committed because their licence is unconfirmed. Tests that need them skip when absent.
# Usage: tools/fetch-testset.sh [destination]   (default: <repo>/testset)
set -euo pipefail
repo="$(cd "$(dirname "$0")/.." && pwd)"
dest="${1:-$repo/testset}"
if [ -d "$dest/.git" ]; then
  git -C "$dest" pull --ff-only
else
  git clone --depth 1 https://git.code.sf.net/p/libwpd/libwpd-regression "$dest"
fi
echo "Regression documents in $dest/testset (set WPD_TESTSET=$dest/testset to use another location)"

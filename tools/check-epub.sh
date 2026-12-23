#!/usr/bin/env bash
# Validates every .epub file in a folder with epubcheck (https://github.com/w3c/epubcheck, needs Java), several at a time.
# To make books from the regression documents first:
#   WP_EPUB_DIR=/some/folder dotnet test tests/Majorsilence.WP.Tests -c Release --filter "FullyQualifiedName~EpubTests"
# Usage: EPUBCHECK=/path/to/epubcheck tools/check-epub.sh FOLDER
set -euo pipefail
export EPUBCHECK="${EPUBCHECK:-epubcheck}"
command -v "$EPUBCHECK" > /dev/null || { echo "epubcheck not found; set EPUBCHECK" >&2; exit 2; }
check() { if ! out=$("$EPUBCHECK" --failonwarnings "$1" 2>&1); then echo "FAILED $(basename "$1")"; echo "$out" | grep -E '^(FATAL|ERROR|WARNING)' | head -5; return 1; fi; }
export -f check
count=$(find "$1" -maxdepth 1 -name '*.epub' | wc -l)
[ "$count" -gt 0 ] || { echo "no .epub files in $1" >&2; exit 2; }
find "$1" -maxdepth 1 -name '*.epub' -print0 | xargs -0 -P 8 -I{} bash -c 'check "$1"' _ {} && echo "$count books are valid"

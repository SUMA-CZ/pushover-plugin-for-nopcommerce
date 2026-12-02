#!/bin/sh
# What the GitHub workflows run: builds the plugin against a nopCommerce checkout, runs the tests and builds the zip.
#
#   build/ci.sh <nopCommerce checkout> [output folder]
#
#   <nopCommerce checkout>   a checkout of nopSolutions/nopCommerce at the tag the plugin supports (release-5.00.1).
#                            The two projects of this repository are copied into it.
#   [output folder]          where the zip is written; default: dist/ in this repository
#
# Needs: dotnet (SDK 10), zip.
set -eu

REPO="$(cd "$(dirname "$0")/.." && pwd)"
PLUGIN=Nop.Plugin.Misc.Pushover
TESTS=Nop.Plugin.Misc.Pushover.Tests

[ $# -ge 1 ] && [ -f "$1/src/NopCommerce.sln" ] || { sed -n '2,10p' "$0" | sed 's/^# \{0,1\}//' >&2; exit 2; }
SRC="$(cd "$1/src" && pwd)"
OUT="${2:-$REPO/dist}"

# The projects go where nopCommerce's own plugins and tests live.
for project in "Plugins/$PLUGIN" "Tests/$TESTS"; do
  rm -rf "${SRC:?}/$project"
  mkdir -p "$SRC/$project"
  (cd "$REPO/$(basename "$project")" && tar -cf - --exclude ./bin --exclude ./obj .) | (cd "$SRC/$project" && tar -xf -)
done
rm -rf "$SRC/Presentation/Nop.Web/Plugins/Misc.Pushover"

# builds nopCommerce, the plugin and the tests; a compiler warning in the plugin or in the tests fails the build
dotnet test "$SRC/Tests/$TESTS/$TESTS.csproj" -c Release -nologo

"$REPO/build/package.sh" --no-build "$SRC" "$OUT"

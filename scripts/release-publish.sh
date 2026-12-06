#!/bin/sh
# Publie les exécutables d'un dossier. Attend TAG, VERSION et les variables GitHub Actions.
set -eu
dist=$1
(cd "$dist" && sha256sum Heater-*.exe > SHA256SUMS.txt)
notes=$(mktemp)
sh "$(dirname "$0")/release-notes.sh" "$dist" > "$notes"

case $VERSION in
  *-*) flags="--prerelease --latest=false" ;;
  *) flags="--latest" ;;
esac

if [ "$GITHUB_REF_TYPE" = tag ]; then
  target="--verify-tag"
else
  target="--target $GITHUB_SHA"
fi

# shellcheck disable=SC2086
gh release create "$TAG" "$dist"/* $target $flags --title "Heater $TAG" --notes-file "$notes"

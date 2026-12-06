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
  # La préversion des branches est unique : la nouvelle remplace l'ancienne.
  gh release list --limit 100 --json tagName \
    --jq '.[].tagName | select(test("^v[0-9]+\\.[0-9]+\\.[0-9]+-preview$"))' |
    while read -r old; do gh release delete "$old" --yes --cleanup-tag; done
fi

# shellcheck disable=SC2086
gh release create "$TAG" "$dist"/* $target $flags --title "Heater $TAG" --notes-file "$notes"

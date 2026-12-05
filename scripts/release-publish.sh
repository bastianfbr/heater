#!/bin/sh
# Publie les zips d'un dossier. Attend TAG, VERSION et les variables GitHub Actions.
set -eu
dist=$1
(cd "$dist" && sha256sum Heater-*.zip > SHA256SUMS.txt)
notes=$(mktemp)
sh "$(dirname "$0")/release-notes.sh" "$dist" > "$notes"

if [ "$GITHUB_REF_TYPE" = tag ]; then
  case $VERSION in
    *-*) flags="--prerelease --latest=false" ;;
    *) flags="" ;;
  esac
  # shellcheck disable=SC2086
  gh release create "$TAG" "$dist"/* --verify-tag --title "Heater $VERSION" --notes-file "$notes" $flags
else
  # Préversion glissante : seule la dernière de chaque branche est conservée.
  if gh release view "$TAG" >/dev/null 2>&1; then
    gh release delete "$TAG" --yes --cleanup-tag
  fi
  gh release create "$TAG" "$dist"/* --target "$GITHUB_SHA" --prerelease --latest=false \
    --title "Préversion $GITHUB_REF_NAME ($VERSION)" --notes-file "$notes"
fi

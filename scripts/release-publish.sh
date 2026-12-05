#!/bin/sh
# Publie les zips d'un dossier. Attend TAG, VERSION et les variables GitHub Actions.
set -eu
cd "$1"
sha256sum Heater-*.zip > SHA256SUMS.txt
notes="Extraire tout le zip puis lancer Heater.App.exe (--demo pour le faux chauffage).
Exécutable non signé. Lecture seule : aucune commande n'est envoyée au chauffage.
Branche ou étiquette : $GITHUB_REF_NAME, commit $GITHUB_SHA."

if [ "$GITHUB_REF_TYPE" = tag ]; then
  case $VERSION in
    *-*) flags="--prerelease --latest=false" ;;
    *) flags="" ;;
  esac
  # shellcheck disable=SC2086
  gh release create "$TAG" ./* --verify-tag --title "Heater $VERSION" --notes "$notes" --generate-notes $flags
else
  # Préversion glissante : seule la dernière de chaque branche est conservée.
  if gh release view "$TAG" >/dev/null 2>&1; then
    gh release delete "$TAG" --yes --cleanup-tag
  fi
  gh release create "$TAG" ./* --target "$GITHUB_SHA" --prerelease --latest=false \
    --title "Préversion $GITHUB_REF_NAME ($VERSION)" --notes "$notes"
fi

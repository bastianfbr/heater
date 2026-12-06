#!/bin/sh
# Calcule l'étiquette et la version. Usage : release-meta.sh <branch|tag> <nom>
# Étiquette poussée : reprise telle quelle. Branche : vX.Y.Z-preview, puis
# vX.Y.Z-preview-2, -3, etc.,
# où X.Y.Z suit la dernière version stable (0.1.0 s'il n'y en a aucune),
# ou vaut la version du fichier version-cible quand elle est plus grande.
set -eu
type=$1 name=$2
if [ "$type" = tag ]; then
  version=${name#v}
  if ! printf '%s\n' "$version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$'; then
    echo "Étiquette refusée : $name (attendu v1.2.3 ou v1.2.3-rc.1)" >&2
    exit 1
  fi
else
  last=$(git tag --list 'v[0-9]*' | grep -E '^v[0-9]+\.[0-9]+\.[0-9]+$' | sed 's/^v//' |
    sort -t. -k1,1n -k2,2n -k3,3n | tail -n 1 || true)
  if [ -z "$last" ]; then
    next=0.1.0
  else
    next=${last%.*}.$((${last##*.} + 1))
  fi
  if [ -f version-cible ]; then
    target=$(tr -d '[:space:]' <version-cible)
    if ! printf '%s\n' "$target" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+$'; then
      echo "version-cible refusée : $target (attendu 1.2.3)" >&2
      exit 1
    fi
    next=$(printf '%s\n%s\n' "$next" "$target" | sort -t. -k1,1n -k2,2n -k3,3n | tail -n 1)
  fi
  version=$next-preview
  # Rang le plus haut déjà publié pour cette version (sans suffixe : 1).
  rank=$(git tag --list "v$version" "v$version-*" |
    sed -n "s/^v$version\$/1/p; s/^v$version-\([0-9][0-9]*\)\$/\1/p" | sort -n | tail -n 1)
  if [ -n "$rank" ]; then
    version=$version-$((rank + 1))
  fi
fi
echo "version=$version"
echo "tag=v$version"

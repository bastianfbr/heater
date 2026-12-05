#!/bin/sh
# Calcule l'étiquette et la version. Usage : release-meta.sh <branch|tag> <nom> <numéro>
set -eu
type=$1 name=$2 number=$3
if [ "$type" = tag ]; then
  version=${name#v}
  if ! printf '%s\n' "$version" | grep -Eq '^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$'; then
    echo "Étiquette refusée : $name (attendu v1.2.3 ou v1.2.3-rc.1)" >&2
    exit 1
  fi
  tag=$name
else
  slug=$(printf '%s' "$name" | tr '[:upper:]' '[:lower:]' | tr -c 'a-z0-9' '-' | cut -c1-50)
  version=0.0.0-preview.$number
  tag=preview-$slug
fi
echo "version=$version"
echo "tag=$tag"

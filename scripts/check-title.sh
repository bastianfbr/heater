#!/bin/sh
# Vérifie qu'un titre (premier argument) suit Conventional Commits.
set -eu
title=$1
pattern='^(feat|fix|docs|test|refactor|perf|build|ci|chore|revert)(\([a-z0-9-]+\))?!?: .+'
if printf '%s\n' "$title" | grep -Eq "$pattern" && [ "${#title}" -le 100 ]; then
  exit 0
fi
echo "Titre refusé : $title" >&2
echo "Attendu : type(portée): résumé (100 caractères au maximum)" >&2
exit 1

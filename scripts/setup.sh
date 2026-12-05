#!/bin/sh
# Active les hooks git du dépôt.
set -eu
cd "$(dirname "$0")/.."
git config core.hooksPath .githooks
echo "Hooks activés."

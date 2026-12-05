#!/bin/sh
# Compilation (avertissements = erreurs) puis tests.
set -eu
cd "$(dirname "$0")/.."
dotnet build Heater.slnx --nologo
dotnet run --no-build --project tests/Heater.Tests

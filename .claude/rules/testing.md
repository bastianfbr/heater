---
paths:
  - 'tests/**'
  - 'src/Heater.Simulator/**'
---

# Tests

- Programme console sans paquet externe : `dotnet run --project tests/Heater.Tests`.
- Réseau : uniquement la boucle locale, avec `FakeHeater` sur un port libre.
- Toute attente a un délai maximal ; aucun test ne peut bloquer.

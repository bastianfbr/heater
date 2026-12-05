---
paths:
  - 'src/**'
  - 'tools/**'
---

# Protocole

- `Heater.Core` reste en lecture seule tant que D-002 n'est pas levée.
- Tout datagramme reçu est non fiable : un message invalide est ignoré, il ne
  doit ni planter ni couper l'abonnement.
- Une nouvelle clé `D0xxxx` se documente dans `docs/protocol.md` avec son origine.
- Le simulateur reproduit tout comportement dont dépend le client.

---
paths:
  - 'src/**'
  - 'tools/**'
---

# Protocole

- Écriture : seulement par `HeaterCommand`, selon D-009. Aucune clé libre.
- Tout datagramme reçu est non fiable : un message invalide est ignoré, il ne
  doit ni planter ni couper l'abonnement.
- Une nouvelle clé `D0xxxx` se documente dans `docs/protocol.md` avec son origine.
- Le simulateur reproduit tout comportement dont dépend le client.

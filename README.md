# Heater : Philips CX3120/01 en local (lecture seule)

Aucune méthode de commande n'existe dans cette bibliothèque.

| Dossier | Contenu |
|---|---|
| `src/Heater.Core` | CoAP, déchiffrement, état, découverte, suivi |
| `src/Heater.Simulator` | faux chauffage |
| `tools/Heater.Cli` | outil en ligne de commande |
| `tests/Heater.Tests` | tests sans paquet externe |

```bash
dotnet run --project tests/Heater.Tests
```

```bash
dotnet run --project tools/Heater.Cli -- demo
```

```bash
dotnet run --project tools/Heater.Cli -- discover
```

```bash
dotnet run --project tools/Heater.Cli -- watch <ip-du-chauffage>
```

Le suivi envoie un `POST /sys/dev/sync` (ouverture de session), puis un `GET` avec abonnement.

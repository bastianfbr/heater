# Heater : Philips CX3120/01 en local (lecture seule)

Suivre un chauffage soufflant Philips sur le réseau local, sans cloud. Il faut le SDK .NET 11.

```bash
sh scripts/setup.sh
```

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

## Volet Windows

Sous Windows 11, avec le SDK .NET 11 (`ARM64` sur une machine ARM) :

```bash
dotnet run --project src/Heater.App -p:Platform=x64 -- --demo
```

Sans `--demo`, le volet cherche le vrai chauffage. L'icône apparaît près de
l'horloge ; clic gauche pour ouvrir, clic droit pour quitter.


### Sans installer le SDK

L'onglet **Releases** du dépôt contient les paquets `Heater-<version>-win-x64.zip`
et `-win-arm64.zip`. Extraire tout le zip, puis lancer `Heater.App.exe` (ou
`Heater.App.exe --demo`). L'exécutable n'est pas signé : Windows SmartScreen
affiche un avertissement au premier lancement.

## Publier

| Action | Résultat |
| --- | --- |
| pousser une branche (hors changements de documentation) | préversion `Heater v0.1.0-preview.N` ; les 5 dernières sont gardées |
| pousser une étiquette `v1.2.3` | release `Heater v1.2.3`, marquée « Latest » |
| pousser une étiquette `v1.2.3-rc.1` | préversion versionnée, conservée |

Les préversions visent la version suivant la dernière stable (`0.1.0` au départ,
puis `0.1.1` après `v0.1.0`). Pour passer à `0.2.0`, pousser cette étiquette.

```bash
git tag v0.1.0
```

```bash
git push origin v0.1.0
```

Documentation : [vision](docs/vision.md), [protocole](docs/protocol.md), [maquette](docs/design.md), [décisions](docs/decisions.md). Méthode de travail : [AGENTS.md](AGENTS.md).

Protocole établi à partir des travaux de [aioairctrl](https://github.com/betaboon/aioairctrl) (MIT) et des projets cités dans la documentation. Projet non affilié à Philips.

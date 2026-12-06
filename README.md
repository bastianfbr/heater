![Heater : ton chauffage Philips à un clic de l'horloge Windows](docs/visuels/banniere.png)

# Heater

**Voir et régler ton chauffage soufflant Philips CX3120 depuis Windows 11, d'un clic près de l'horloge, sans compte ni cloud.**

[![Dernière version](https://img.shields.io/github/v/release/bastianfbr/heater?label=version&color=FF8C42)](https://github.com/bastianfbr/heater/releases/latest)
[![CI](https://github.com/bastianfbr/heater/actions/workflows/ci.yml/badge.svg)](https://github.com/bastianfbr/heater/actions/workflows/ci.yml)

## Télécharger

Dans la [dernière version](https://github.com/bastianfbr/heater/releases/latest), prendre un seul fichier :

| Ton Windows 11 | Fichier |
| --- | --- |
| PC Intel ou AMD | `Heater-<version>-win-x64.exe` |
| ARM (Snapdragon, machine virtuelle sur Mac) | `Heater-<version>-win-arm64.exe` |

L'ouvrir suffit, sans installation. Il n'est pas signé : dans SmartScreen, choisir
**Informations complémentaires** puis **Exécuter quand même**.

L'icône apparaît près de l'horloge (parfois sous `^`). Clic gauche pour ouvrir le
volet, clic droit pour quitter. L'option `--demo` utilise un faux chauffage,
`--lecture-seule` retire les commandes.

## Aperçu

![Le volet en chauffe, en ventilation, en attente et éteint](docs/visuels/apercu.png)

<sub>Illustrations du volet avec des valeurs d'exemple.</sub>

## Ce que fait Heater

- **Trouve le chauffage tout seul** sur le réseau local.
- **Affiche en direct** la température de la pièce, la consigne, le mode, l'oscillation, le verrou enfant, les bips et la minuterie.
- **Dit l'état en couleur et en toutes lettres** : chauffe, ventilation, attente, éteint.
- **Se reconnecte** quand le chauffage se tait ou change d'adresse.

- **Commande le chauffage** : marche/arrêt, consigne de 15 à 30 °C, les cinq modes et l'oscillation. Une commande ne part que d'un clic dans le volet, jamais au lancement.

> [!NOTE]
> Heater ne laisse rien passer tout seul : au lancement, le chauffage garde son état.
> L'option `--lecture-seule` retire les commandes. Le verrou enfant, les bips et la
> minuterie sont affichés mais pas encore commandables.

## Compatibilité et dépannage

Essayé avec un CX3120/01, firmware 0.3.9, sous Windows 11. Les autres modèles et
firmwares n'ont pas été essayés.

Si rien n'apparaît : même réseau que le chauffage, application autorisée dans le
pare-feu sur les réseaux privés, et réseau « ponté » pour une machine virtuelle.

Le protocole local est peu protégé : ne jamais ouvrir le port UDP 5683 vers Internet.

## Développer

Il faut le SDK .NET 11. La bibliothèque et les tests marchent sous macOS, Linux
et Windows ; le volet se compile sous Windows.

```bash
sh scripts/setup.sh
```

```bash
sh scripts/check.sh
```

```bash
dotnet run --project tools/Heater.Cli -- demo
```

```bash
dotnet run --project src/Heater.App -p:Platform=x64 -- --demo
```

L'outil en ligne de commande accepte aussi `discover` et `watch <ip-du-chauffage>`.

| Dossier | Contenu |
| --- | --- |
| `src/Heater.Core` | CoAP, déchiffrement, état, découverte, suivi |
| `src/Heater.Simulator` | faux chauffage |
| `src/Heater.App` | volet WinUI 3 et icône de notification |
| `tools/Heater.Cli` | outil en ligne de commande |
| `tests/Heater.Tests` | tests sans paquet externe |
| `scripts/visuals` | génération du logo, des icônes et des images |

## Publier

| Action | Résultat |
| --- | --- |
| pousser une branche (hors documentation) | préversion `Heater vX.Y.Z-preview`, puis `-2`, `-3`… ; les 5 dernières sont gardées |
| pousser une étiquette `v1.2.3` | release `Heater v1.2.3`, marquée « Latest » |
| pousser une étiquette `v1.2.3-rc.1` | préversion versionnée, conservée |
| ajouter `[skip ci]` au dernier commit poussé | aucune exécution, donc aucune release |

## Documentation

[Vision](docs/vision.md) · [Protocole](docs/protocol.md) · [Maquette](docs/design.md) · [Décisions](docs/decisions.md) · [Méthode de travail](AGENTS.md)

## Crédits

Protocole établi à partir des travaux de [aioairctrl](https://github.com/betaboon/aioairctrl)
(MIT) et des projets cités dans la documentation. Projet personnel, non affilié à Philips.

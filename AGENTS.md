# Heater

Application de bureau pour piloter **en local** un chauffage soufflant Philips
CX3120/01, sans cloud. Projet personnel, un seul appareil. La bibliothèque est
en C# / .NET 11 ; l'interface est un volet WinUI 3 près de l'horloge Windows.

**État actuel :** le volet WinUI affiche l'état et commande marche/arrêt, consigne,
modes et oscillation ; essayé sous Windows 11 avec un chauffage réel (D-009).
L'option `--lecture-seule` retire les commandes. Un nouveau contrôle non essayé
devra rester derrière une option `--essai` (D-009).

## Où trouver quoi

| Sujet | Fichier |
| --- | --- |
| Objectif et étapes | [docs/vision.md](docs/vision.md) |
| Protocole et clés d'état | [docs/protocol.md](docs/protocol.md) |
| Maquette retenue | [docs/design.md](docs/design.md) |
| Décisions qui engagent la suite | [docs/decisions.md](docs/decisions.md) |

## Arborescence

```
src/Heater.Core/        # CoAP, déchiffrement, état, découverte. Aucune interface.
src/Heater.Simulator/   # faux chauffage
src/Heater.App/         # volet WinUI 3 (Windows seulement, hors de Heater.slnx)
tools/Heater.Cli/       # outil en ligne de commande
tests/Heater.Tests/     # tests sans paquet externe
docs/                   # vision, protocole, design, décisions
scripts/                # vérification, hooks, releases, visuels
```

**Sens des dépendances :** `Heater.Core` ne dépend d'aucun autre projet.
L'application ne parle au chauffage qu'à travers `Heater.Core`.

## Commandes

```sh
sh scripts/setup.sh                              # une fois : active les hooks git
sh scripts/check.sh                              # compilation + tests, avant chaque commit
dotnet run --project tools/Heater.Cli -- demo    # sur le simulateur
```

## Règles

- **Sécurité d'abord (D-002, D-009) :** c'est un appareil chauffant. Ne jamais envoyer
  de commande à un vrai chauffage sans l'accord explicite de la personne, pour
  cette commande, et avec quelqu'un devant l'appareil.
- Les tests n'accèdent jamais au vrai chauffage : utiliser le simulateur.
- Ne pas commiter d'adresse IP, d'adresse MAC ni d'identifiant d'appareil.
- Aucun avertissement de compilation ; fichiers de 200 lignes au maximum.
- Pas de nouveau paquet NuGet sans entrée dans `docs/decisions.md`.
- Distinguer ce qui est **observé**, tiré d'une **source** ou **supposé**.

Des règles plus précises sont dans `.claude/rules/`.

## Commits

[Conventional Commits](https://www.conventionalcommits.org/fr/) :
`type(portée): résumé`, 100 caractères au maximum.

- types : `feat`, `fix`, `docs`, `test`, `refactor`, `perf`, `build`, `ci`, `chore`, `revert`
- portées usuelles : `core`, `sim`, `cli`, `app`, `repo`

Les releases sont automatiques (D-007) : une étiquette `v*` ne se crée qu'à la
demande d'une personne.

Un commit traite un seul sujet. Le hook `commit-msg` vérifie le format.

## Travailler sur une tâche

1. Partir d'une issue, ou la créer (`## Quoi`, `## Pourquoi`, `## Terminé quand`).
2. Brancher : `type/numéro-nom-court`.
3. Vérifier avec `sh scripts/check.sh`.
4. Ouvrir une PR dont le titre suit le format des commits ; fusion en squash.

Une décision utile à la tâche suivante va dans `docs/decisions.md` ; le reste
dans la description de la PR.

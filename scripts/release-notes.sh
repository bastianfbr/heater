#!/bin/sh
# Écrit les notes de release (Markdown) sur la sortie standard.
# Usage : release-notes.sh <dossier des exécutables>
# Attend TAG, VERSION, GITHUB_REPOSITORY, GITHUB_REF_TYPE, GITHUB_REF_NAME, GITHUB_SHA.
set -eu
dist=$1
repo=https://github.com/$GITHUB_REPOSITORY
short=$(printf '%.7s' "$GITHUB_SHA")

download() { # <runtime>
  file=Heater-$VERSION-$1.exe
  size=$(($(wc -c <"$dist/$file") / 1048576))
  printf '[**%s**](%s/releases/download/%s/%s) (%s Mo)' "$file" "$repo" "$TAG" "$file" "$size"
}

# Plage des changements. Version stable : depuis la stable précédente. Préversion :
# depuis la dernière release, préversion comprise, présente dans son historique.
if [ "$GITHUB_REF_TYPE" = tag ]; then
  previous=$(git describe --tags --match 'v[0-9]*' --exclude '*-*' --abbrev=0 "$GITHUB_SHA^" 2>/dev/null || true)
else
  previous=$(git describe --tags --match 'v[0-9]*' --abbrev=0 "$GITHUB_SHA^" 2>/dev/null || true)
fi
if [ -n "$previous" ]; then
  range=$previous..$GITHUB_SHA
  since="depuis [$previous]($repo/compare/$previous...$TAG)"
else
  range="-15 $GITHUB_SHA"
  since=""
fi

section() { # <titre> <types séparés par |>
  # shellcheck disable=SC2086
  lines=$(git log --no-merges --format='%h %s' $range |
    sed 's/ *\[skip ci\]//' |
    grep -E "^[0-9a-f]+ ($2)(\([a-z0-9-]+\))?!?: " |
    sed -E "s#^([0-9a-f]+) [a-z]+(\(([a-z0-9-]+)\))?!?: (.*)#- **\3** · \4 ([\1]($repo/commit/\1))#; s/^- \*\*\*\* · /- /" || true)
  [ -z "$lines" ] || printf '\n### %s\n\n%s\n' "$1" "$lines"
}

if [ "$GITHUB_REF_TYPE" != tag ]; then
  cat <<MD
> [!WARNING]
> Préversion construite depuis la branche \`$GITHUB_REF_NAME\`. Seules les 5 dernières sont conservées.

MD
fi

cat <<MD
Voir et régler un chauffage Philips CX3120 depuis la zone de notification de Windows 11, en local et sans compte.

## Télécharger

| Ton Windows 11 | Fichier |
| --- | --- |
| PC classique (Intel, AMD) | $(download win-x64) |
| ARM (Snapdragon, machine virtuelle sur Mac) | $(download win-arm64) |

Rien d'autre à installer : ni SDK, ni runtime.

## Lancer

1. Ouvrir le fichier téléchargé, sans installation. L'application n'est pas signée : choisir **Informations complémentaires**, puis **Exécuter quand même**. Le premier démarrage est plus long.
2. Cliquer sur l'icône près de l'horloge (parfois rangée sous \`^\`). Clic droit pour quitter.

Pour essayer sans chauffage :

\`\`\`powershell
.\\Heater-$VERSION-win-x64.exe --demo
\`\`\`

> [!NOTE]
> Une commande ne part que d'un clic dans le volet : au lancement, le chauffage garde son état. L'option \`--lecture-seule\` retire les commandes. Si rien n'apparaît, vérifier que le PC est sur le même réseau et que le pare-feu autorise l'application sur les réseaux privés.

## Changements${since:+ $since}
MD

# Un texte écrit à la main (docs/notes/<X.Y.Z>.md) remplace la liste des commits ;
# sinon, seuls les changements visibles sont listés.
notes=docs/notes/${VERSION%%-*}.md
if [ -f "$notes" ]; then
  changes=$(printf '\n'; cat "$notes")
else
  changes=$(
    section "Nouveautés" "feat"
    section "Corrections" "fix"
    section "Performances" "perf"
  )
fi
if [ -n "$changes" ]; then
  printf '%s\n' "$changes" | sed '1{/^$/d;}' | { echo; cat; }
else
  printf '\nAucun changement à lister.\n'
fi

cat <<MD

<details>
<summary>Vérifier le téléchargement</summary>

Dans PowerShell, comparer le résultat de \`Get-FileHash <fichier.exe>\` avec :

\`\`\`
$(cd "$dist" && cat SHA256SUMS.txt)
\`\`\`

</details>

<sub>Version $VERSION · commit [$short]($repo/commit/$GITHUB_SHA)</sub>
MD

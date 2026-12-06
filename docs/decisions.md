# Décisions

## D-001 : .NET 11 et WinUI 3
Version la plus récente, demandée pour viser Windows 11. L'interface se compile
sous Windows ; la bibliothèque se développe aussi sous macOS et Linux.

## D-002 : lecture seule avant les commandes
La première version n'écrivait rien. Les commandes arrivent une par une (D-009),
testées avec quelqu'un devant l'appareil.

## D-003 : aucun paquet externe dans la bibliothèque
CoAP est écrit à la main (sous-ensemble utile) et le chiffrement utilise
`System.Security.Cryptography`. Les tests sont un programme console.

## D-004 : volet C2
Un clic près de l'horloge, adapté à un usage avec un seul appareil.

## D-005 : H.NotifyIcon.WinUI pour la zone de notification
WinUI 3 n'a pas de contrôle prévu pour cela. La bibliothèque reste sans paquet.

## D-006 : témoins plutôt que contrôles en lecture seule
Des contrôles grisés masqueraient l'état et ses couleurs. Ils sont remplacés par de
vrais contrôles à mesure que les commandes sont essayées (D-009). Restent des
témoins : verrou enfant, bips et minuterie.

## D-007 : releases automatiques depuis toute branche
Chaque branche poussée produit une préversion `vX.Y.Z-preview`, puis `-2`, `-3`…
(les 5 dernières sont gardées), `X.Y.Z` venant au besoin du fichier `version-cible` ; les versions stables viennent des étiquettes `vX.Y.Z`. Toutes
s'intitulent « Heater <étiquette> ». La compilation Windows vit dans `release.yml` pour ne pas la
payer deux fois.

## D-008 : un exécutable unique
Publication autonome en un fichier, compressé. Il embarque .NET et le Windows App
SDK (d'où sa taille) et s'extrait dans le dossier temporaire au premier
lancement. La CI lance la version x64 pour vérifier qu'elle démarre.

## D-009 : commandes, ouvertes une par une
Complète D-002. `Heater.Core` sait envoyer quatre commandes : marche/arrêt,
oscillation, consigne, mode. Aucune clé libre ne peut être écrite.

- Une commande part uniquement d'un geste dans l'interface : jamais au lancement,
  à la reconnexion ni sur minuterie.
- Une seule nouvelle tentative ; rien n'est mis en file ni rejoué.
- Elle n'est « confirmée » que si l'état annoncé par l'appareil la reflète.
- Tant qu'elle n'est pas essayée sur l'appareil, son contrôle n'apparaît qu'avec
  l'option `--essai`.

**Mise à jour (v0.2.0).** Les quatre commandes ont été essayées sur l'appareil
(firmware 0.3.9, voir `docs/protocol.md`) : leurs contrôles sont actifs sans
option. L'option `--lecture-seule` les retire et remet le volet en témoins. Rien ne
part au lancement ni à la reconnexion : seul un geste commande. L'option `--essai`
n'existe plus dans le code ; elle reviendra pour les contrôles à venir (minuterie,
verrou enfant, bips) tant qu'ils ne sont pas essayés.

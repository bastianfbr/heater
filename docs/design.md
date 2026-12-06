# Maquette retenue : C2, volet près de l'horloge

En lecture seule, l'interrupteur, le curseur, les modes et les tuiles sont des
témoins (D-006). Avec `--essai`, la tuile oscillation devient un bouton, actif
quand le chauffage est allumé, et le pied écrit le résultat de la commande.

Fenêtre de 360 × 420, sans barre de titre, ouverte par un clic sur l'icône de
zone de notification et fermée par un clic à l'extérieur. Thème sombre Fluent,
police Segoe UI Variable.

De haut en bas : nom et marche/arrêt, température de la pièce avec l'état écrit,
curseur de consigne (15 à 30 °C, un cran par degré ; avec `--essai`, la fenêtre fait 450 de haut), cinq modes, tuiles oscillation / verrou enfant /
bips, minuterie en pied.

| État | Couleur |
| --- | --- |
| Chauffe | `#FF8C42` |
| Ventilation | `#4CC2FF` |
| Auto+ en attente | `#C9C9C9` |
| Éteint | `#9A9A9A` |

Fonds : `#2C2C2C` (volet), `#202020` (pied). Le CX3120 ne refroidit pas : le
bleu signale une ventilation d'air non chauffé.

WinUI 3 n'a pas de contrôle d'icône de notification : prévoir une bibliothèque
(H.NotifyIcon.WinUI) ou l'API Windows.

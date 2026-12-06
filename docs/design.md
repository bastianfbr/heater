# Maquette retenue : C2, volet près de l'horloge

Le volet commande quatre réglages, chacun par un geste et jamais au lancement
(D-009) : l'interrupteur marche/arrêt, le curseur de consigne, les cinq modes et la
tuile oscillation. Le pied écrit le résultat de la commande. Verrou enfant, bips et
minuterie restent des témoins (D-006). Avec `--lecture-seule`, tout est témoin.

Fenêtre de 360 × 480 (420 en lecture seule), sans barre de titre, ouverte par un
clic sur l'icône de zone de notification et fermée par un clic à l'extérieur. Thème
sombre Fluent, police Segoe UI Variable.

De haut en bas : nom et interrupteur marche/arrêt, température de la pièce avec
l'état écrit, curseur de consigne (15 à 30 °C, un trait par degré, cliquable ; elle
n'agit qu'en Auto+), cinq modes en boutons (grisés chauffage éteint), tuiles
oscillation / verrou enfant / bips, minuterie en pied.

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

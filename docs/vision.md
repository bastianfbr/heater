# Vision

Régler le chauffage depuis un petit volet près de l'horloge Windows, en local,
sans compte ni cloud.

| Étape | Contenu | État |
| --- | --- | --- |
| 1 | Lecture seule : découverte, déchiffrement, état, simulateur | fait |
| 2 | Volet WinUI 3 affichant l'état (Windows App SDK 2.7.0) | fait, essayé sous Windows 11 |
| 3 | Icône de zone de notification, ouverture et fermeture du volet | fait, essayé sous Windows 11 |
| 4 | Commandes, validées une par une : oscillation, consigne, modes, marche/arrêt | fait, essayé sur l'appareil (v0.2.0) |
| 5 | Minuterie, verrou enfant, bips | à faire (v0.3.0) |

Hors périmètre : plusieurs appareils, accès depuis Internet, mise à jour du
firmware. Un portage multiplateforme (Uno Platform) reste possible : `Heater.Core`
ne dépend pas de Windows.

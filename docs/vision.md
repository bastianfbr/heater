# Vision

Régler le chauffage depuis un petit volet près de l'horloge Windows, en local,
sans compte ni cloud.

| Étape | Contenu | État |
| --- | --- | --- |
| 1 | Lecture seule : découverte, déchiffrement, état, simulateur | fait |
| 2 | Volet WinUI 3 affichant l'état (Windows App SDK 2.7.0) | fait, essayé sous Windows 11 |
| 3 | Icône de zone de notification, ouverture et fermeture du volet | fait, essayé sous Windows 11 |
| 4 | Commandes, validées une par une, en commençant par l'oscillation | oscillation à essayer sur l'appareil |

Hors périmètre : plusieurs appareils, accès depuis Internet, mise à jour du
firmware. Un portage multiplateforme (Uno Platform) reste possible : `Heater.Core`
ne dépend pas de Windows.

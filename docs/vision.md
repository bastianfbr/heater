# Vision

Régler le chauffage depuis un petit volet près de l'horloge Windows, en local,
sans compte ni cloud.

| Étape | Contenu | État |
| --- | --- | --- |
| 1 | Lecture seule : découverte, déchiffrement, état, simulateur | fait |
| 2 | Volet WinUI 3 affichant l'état (Windows App SDK 2.7.0) | écrit, à essayer sous Windows |
| 3 | Icône de zone de notification, ouverture et fermeture du volet | écrit, à essayer sous Windows |
| 4 | Commandes, validées une par une, en commençant par l'oscillation | à faire |

Hors périmètre : plusieurs appareils, accès depuis Internet, mise à jour du
firmware. Un portage multiplateforme (Uno Platform) reste possible : `Heater.Core`
ne dépend pas de Windows.

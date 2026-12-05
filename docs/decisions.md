# Décisions

## D-001 : .NET 11 et WinUI 3
Version la plus récente, demandée pour viser Windows 11. L'interface se compile
sous Windows ; la bibliothèque se développe aussi sous macOS et Linux.

## D-002 : lecture seule avant les commandes
`Heater.Core` n'a aucune méthode de commande. Les commandes arriveront une par
une, testées avec quelqu'un devant l'appareil.

## D-003 : aucun paquet externe dans la bibliothèque
CoAP est écrit à la main (sous-ensemble utile) et le chiffrement utilise
`System.Security.Cryptography`. Les tests sont un programme console.

## D-004 : volet C2
Un clic près de l'horloge, adapté à un usage avec un seul appareil.

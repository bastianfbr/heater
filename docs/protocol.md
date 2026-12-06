# Philips CX3120/01 : rétro-ingénierie du protocole local

Relevé du 5 décembre 2026. Le 6 décembre 2026, les quatre commandes ont été essayées sur l'appareil : l'oscillation, la consigne, les modes et la marche/arrêt (§2.2).

Légende : **[Observé]** mesuré sur ton appareil · **[Source]** code communautaire, non testé ici · **[Hypothèse]** déduction.

## 1. Appareil [Observé]

| Élément | Valeur |
|---|---|
| IP | attribuée en DHCP, à réserver sur le routeur |
| Modèle | CX3120/01 (famille « Prometheus ») |
| Firmware | 0.3.9 (`D01S12`) ; `/sys/dev/info` annonce « 0.0.0 » |
| Module Wi-Fi | `AWS_Philips_AIR_Combo@86` |

## 2. Flux

### 2.1 Local : CoAP sur UDP 5683

| Chemin | Méthode | Chiffré | Rôle | Statut |
|---|---|---|---|---|
| `/sys/dev/info` | GET | non | identité (nom, modèle, ids) | [Observé] |
| `/sys/dev/sync` | POST | non | échange d'un compteur de session | [Observé] |
| `/sys/dev/status` | GET + Observe | oui | état complet puis notifications | [Observé] |
| `/sys/dev/control` | POST | oui | commandes | [Observé] pour l'oscillation, la consigne, les cinq modes et la marche/arrêt ; [Source], non testé pour le reste (minuterie, verrou, bip) |
| `/.well-known/core` | GET | | répond 4.04 : pas de catalogue | [Observé] |

**Découverte [Observé]** : un `GET /sys/dev/info` en broadcast reçoit une réponse. Le multicast CoAP 224.0.1.187 n'en reçoit pas.

**Notifications [Observé]** : à chaque changement (température, RSSI, mémoire libre, uptime), à intervalle irrégulier d'environ 1 à 12 s. Chaque message contient l'état complet (1576 caractères), avec Max-Age 60. Sur une première capture, un message n'a pas pu être décodé (caractère non hexadécimal) ; cause inconnue, non reproduit sur la seconde capture de 60 s. L'application doit ignorer un message invalide sans couper l'abonnement.

### 2.2 Chiffrement (déchiffrement [Observé])

```
trame  = compteur (8 hex) + AES-128-CBC (hex majuscule) + SHA256(compteur + chiffré) (64 hex)
k      = MD5("JiangPan" + compteur) en hex majuscule (32 caractères)
clé    = k[0..16]  (octets ASCII)
IV     = k[16..32] (octets ASCII)
padding PKCS#7
```

Envoi [Source, aioairctrl] : incrémenter le compteur reçu au `sync` avant chaque message, puis POST sur `/sys/dev/control` :

```json
{"state":{"desired":{"CommandType":"app","DeviceId":"","EnduserId":"","D03102":1}}}
```

Réponse attendue, en clair : `{"status":"success"}`. En cas d'échec : refaire un `sync` et réessayer.
Messages `sync` et `control` envoyés en non confirmable [Source]. Heater ne
réessaie qu'une fois (D-009).

**Essai de l'oscillation, 6 décembre 2026 [Observé]** (firmware 0.3.9, volet lancé avec `--essai`) :

- Le firmware accepte la forme de commande tirée d'aioairctrl : POST non confirmable, compteur du `sync` + 1, `D0320F` à 0 ou 45.
- Un clic : la grille de l'appareil a bougé, le volet a affiché « Confirmé », c'est-à-dire que l'état notifié reflétait la commande.
- Un second clic a rétabli l'état d'origine, avec le même résultat.
- Pendant les 2 minutes suivantes, les mises à jour ont continué : le `sync` envoyé pendant l'abonnement n'a pas coupé les notifications.
- Non observé (oscillation) : si le code s'est réabonné de lui-même après un silence (rien ne l'indique, le journal n'a pas été examiné).

**Essai de la consigne, 6 décembre 2026 [Observé]** (même firmware, curseur du volet lancé avec `--essai`) :

- `D0310E` s'écrit comme `D0320F` : même forme de commande, accueillie par l'appareil.
- Aucun envoi pendant le glissement du curseur ; la commande part au relâchement.
- Le volet a confirmé l'envoi, l'appareil a pris la nouvelle consigne, et le retour à la valeur d'origine a donné le même résultat. Les mises à jour ont continué pendant les 2 minutes suivantes.
- Un clic sur une graduation du curseur (15 à 30 °C) envoie la même commande : confirmé, retour à la valeur d'origine possible.
- Non noté : le mode du chauffage pendant l'essai. La consigne n'agit qu'en Auto+ [Source].

**Essai des modes, 6 décembre 2026 [Observé]** (même firmware, boutons du volet lancé avec `--essai`) :

- Le chauffage allumé en mode Bas, un clic à la fois sur Moyen, Fort, Auto+ et Ventilation, avec un retour à Bas entre chaque : à chaque clic, le volet a affiché « Confirmé », c'est-à-dire que l'état annoncé reflétait le mode demandé. Les cinq combinaisons du tableau ci-dessous sont donc acceptées par le firmware 0.3.9.
- Non essayée : la commande de mode sur un appareil éteint (elle l'allumerait [Supposé], les boutons sont donc désactivés à l'arrêt).
- Non noté : la réaction visible de l'appareil pour chaque mode, le mode affiché par l'appareil à la fin de l'essai (retour à Bas indiqué par l'utilisateur) et la poursuite des mises à jour pendant 2 minutes.

**Essai de la marche et de l'arrêt, 6 décembre 2026 [Observé]** (même firmware, interrupteur du volet lancé avec `--essai`) :

- Arrêt (`D03102` 0) : un clic, le volet a affiché « Confirmé ».
- Marche (`D03102` 1) : essayée ensuite ; l'utilisateur a indiqué que tout était bon (« tout est bon »), sans autre détail.
- Non noté : le message exact du pied pour la marche, le mode dans lequel l'appareil est reparti (resté [Supposé] : l'appareil reprend un mode), et la poursuite des mises à jour après l'arrêt et la marche.

### 2.3 Cloud (non observé)

Le nom du module Wi-Fi et `ConnectType: "Online"` suggèrent une liaison permanente vers AWS, utilisée par l'application Philips [Hypothèse]. Ce trafic ne passe pas par le Mac. Le voir demanderait une capture sur le routeur ou de faire transiter le chauffage par un point d'accès sous contrôle. Il est probablement en TLS, donc seuls les domaines et volumes seraient lisibles. Il n'est pas nécessaire pour une application locale.

L'appairage Wi-Fi initial (probablement Bluetooth ou point d'accès temporaire, clé `blelog`) n'a pas été étudié.

### 2.4 Autres ports

**[Observé]** Aucun port TCP ouvert entre 1 et 10000 : pas d'interface web ni d'API HTTP. Les ports au-delà de 10000 et les autres ports UDP n'ont pas été scannés.

### 2.5 Sécurité

La clé repose sur une constante publique et le SHA-256 n'utilise aucun secret. Toute machine du réseau local peut lire l'état [Observé] et, selon les sources, commander le chauffage. Ne pas exposer le port 5683 sur Internet ; un réseau IoT ou invité isolé est préférable (l'application devra alors pouvoir l'atteindre).

## 3. Clés d'état

Valeurs lues : chauffage allumé, mode bas, consigne 20, oscillation active, environ 18,8 °C.

| Clé | Rôle | Valeurs | Lu | Écriture |
|---|---|---|---|---|
| `D03102` | alimentation | 0 / 1 | 1 | oui [Observé] |
| `D0310A` | famille de mode | 1 ventilation, 3 chauffe | 3 | oui |
| `D0310C` | mode | 0 Auto+, 65 fort, 67 moyen, 66 bas, -127 ventilation | 66 | oui |
| `D0310E` | consigne (°C) | 1 à 37 | 20 | oui [Observé] |
| `D0320F` | oscillation | 0 / 45 | 45 | oui [Observé] |
| `D03103` | verrou enfant | 0 / 1 | 0 | oui |
| `D03110` | minuterie (index) | 0 arrêt, 2 = 1 h … 13 = 12 h | 0 | oui |
| `D03130` | bip | 0 / 100 | 100 | à tester (non exposé par l'intégration pour ce modèle) |
| `D03180` | « Auto+ AI » | 0 / 1 | 1 | à tester |
| `D03211` | minuterie restante (min) | | 0 | lecture |
| `D03224` | température ambiante (dixièmes de °C) | | 187 à 190 | lecture |
| `D0313F` | état de chauffe | 65 fort, 67 moyen, 66 bas, -16 attente, 0 ventilation | 66 | lecture |
| `D03240` | code erreur | 0 = aucun ; autres codes non documentés | 0 | lecture |
| `D0310D` | vitesse ventilateur | sans effet connu sur la série 3000 | 1 | à éviter |

Combinaisons de mode (avec `D03102: 1`)  [Observé] :

| Mode | `D0310A` | `D0310C` |
|---|---|---|
| Auto+ | 3 | 0 |
| Fort | 3 | 65 |
| Moyen | 3 | 67 |
| Bas | 3 | 66 |
| Ventilation | 1 | -127 |

Ton relevé tranche trois contradictions des sources : bas = 66 dans `D0313F`, consigne en degrés entiers, verrou enfant sur `D03103` (`D03106` absent). `D03105` (luminosité) est absent.

Métadonnées : `D01S03` nom, `D01S04` famille, `D01S05` modèle, `D01S12` firmware, `ProductId`, `DeviceId`, `Runtime` (uptime en ms, environ 23 jours), `rssi`, `free_memory`, `WifiVersion`, `ConnectType`, `StatusType`, `otacheck`, `wifilog`, `blelog`.

Rôle inconnu : `D01102`, `D01107`, `D01108`, `D01109`, `D0110A`, `D0110B`, `D0110C`, `D01S0D`, `D0110F`, `D01213`, `D0312A` (5), `D0312B` (5), `D03450` (11), `D03451` (0), `D03182` (2), `D0313B` (20, peut-être la consigne effective).

Relevé appareil éteint [Observé] : `D03102` 0, `D0310C` -16, `D0313F` 0, `D0310D` 0.

## 4. Ce que l'application pourrait faire

| Fonction | Faisabilité |
|---|---|
| Découverte automatique, plusieurs appareils | oui |
| Tableau de bord temps réel (température, mode, état de chauffe) | oui |
| Marche/arrêt, modes, consigne, oscillation, verrou, minuterie | oui, écriture à valider |
| Bip, Auto+ AI | à tester |
| Historique et graphiques | oui, enregistrés par l'application |
| Programmation horaire, scénarios | oui, mais une machine doit rester allumée |
| Estimation de consommation | approximative (durée par niveau) ; aucune mesure exposée |
| Contrôle hors du domicile | via VPN ou un relais à la maison |
| Mise à jour firmware | à ne pas tenter |

## Sources

- [aioairctrl](https://github.com/betaboon/aioairctrl) (protocole, licence MIT)
- [philips-airpurifier-coap](https://github.com/kongo09/philips-airpurifier-coap) et sa [PR 399](https://github.com/kongo09/philips-airpurifier-coap/pull/399) (CX3120)
- [philips-heater-coap](https://github.com/mrverrall/philips-heater-coap) (table des clés)

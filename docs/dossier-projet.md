# Fluide : dossier de projet

**Une application Windows qui explique pourquoi un jeu lag, et quoi faire.**

| | |
|---|---|
| Version du dossier | 1.0, 22 décembre 2026 |
| Porteur du projet | Aymane |
| Destinataires | Agents du projet, puis développeur de l'application |
| Statut | Idéation, aucun code existant à reprendre |

> **Ce dossier décrit le produit.** Les étapes et la répartition du travail sont dans [PLAN.md](../PLAN.md). En cas de différence avec les parties 11, 12 et 15, c'est le plan qui compte.

---

## 1. En bref

Un joueur a un PC correct, de bons FPS en moyenne, et pourtant ses jeux saccadent. Il ne sait pas si ça vient de la carte graphique, du processeur, de la RAM, d'internet, d'un réglage ou du jeu. Les outils actuels lui montrent des chiffres, sans lui dire ce qu'ils veulent dire.

**Fluide mesure pendant que le joueur joue, trouve la cause la plus probable et propose les solutions dans l'ordre.**

La première version (V1) doit réussir trois choses :

1. Détecter automatiquement le jeu lancé, quel qu'il soit.
2. Enregistrer 60 secondes de jeu et donner **un verdict en une phrase**, avec les preuves.
3. Refaire le test après un réglage et montrer si c'est mieux ou non.

---

## 2. Le problème

### 2.1 Reformulation

> « Mon jeu lag, je suis sûr qu'il y a une raison, mais je ne sais pas laquelle. »

Le mot « lag » recouvre plusieurs problèmes différents, qui n'ont pas la même solution :

| Ce que le joueur ressent | Ce qui se passe | Cause possible |
|---|---|---|
| L'image se fige par à-coups | Certaines images arrivent en retard | Processeur, applis en fond, mémoire, jeu |
| Tout est lent en permanence | FPS trop bas | Carte graphique ou processeur |
| Téléportations, actions en retard | FPS bons, mais réseau instable | Wi-Fi, fournisseur internet, serveur du jeu |
| Ça répond mal à la souris | Délai entre l'action et l'écran | Génération d'images, synchro verticale |
| « L'option Radeon ne s'active pas » | Une condition n'est pas remplie | Mode d'affichage, résolution, profil du jeu |

### 2.2 Pourquoi les outils actuels ne suffisent pas

- **Ils montrent des chiffres bruts.** « GPU 62 % » n'aide pas quelqu'un qui ne sait pas l'interpréter.
- **Ils mettent en avant la moyenne.** Une moyenne de 114 FPS peut cacher une saccade par seconde.
- **Ils n'expliquent pas les échecs.** Une option peut être « activée » dans le logiciel et rester sans effet en jeu, sans aucun message.
- **L'information est éparpillée** entre le Gestionnaire des tâches, le logiciel de la carte graphique, le jeu et Windows.
- **Le joueur dépense au hasard.** Il pense à acheter de la RAM ou une carte graphique avant de connaître la cause.

---

## 3. Cas d'étude réel

Ce cas a servi à définir le produit. C'est aussi la première machine de test.

### 3.1 La machine

| Élément | Valeur |
|---|---|
| Processeur | AMD Ryzen 5 5500 (PCIe 3.0) |
| Carte graphique | AMD Radeon RX 6700, 10 Go |
| RAM | 2 × 8 Go DDR4-3200 |
| Système | Windows 11 |
| Pilote | AMD Adrenalin 26.12.1 |
| Résolution de jeu | 1920 × 1080 (relevée dans League of Legends) |

### 3.2 Ce qui a été mesuré

Temps d'affichage de chaque image, enregistrés par AMD Adrenalin :

| Jeu | Date | FPS moyens | 1 % bas | Pire blocage |
|---|---|---|---|---|
| League of Legends | 21 décembre 2026 | 114 | 41 FPS | 0,24 s |
| Valorant | août 2026 | 183 | 78 FPS | 1,48 s |
| Sea of Thieves | août 2026 | 133 | 36 FPS | 0,08 s |
| Fall Guys | août 2026 | 54 | 14 FPS | 0,26 s |

*« 1 % bas » : 99 % des images s'affichent plus vite que cette valeur.*

**À retenir :** sur League of Legends, 92 images ont dépassé 25 ms en 84 secondes, soit environ une saccade par seconde, avec une moyenne pourtant bonne. **Le 1 % bas et les saccades doivent donc passer avant la moyenne dans le produit.**

### 3.3 Ce qui a été vérifié

| Piste | Résultat |
|---|---|
| Mauvais pilote ou mauvaise carte détectée | Écarté |
| Surchauffe | Pas de signe : 73 °C max pour la carte, 87 °C pour le processeur (août) |
| Fréquence de la souris | Essai sans effet sur ROB RUN |
| RAM pleine | Écarté sur ROB RUN : 11 Go sur 16 |
| Options Radeon | Génération d'images et Super Resolution activées sur ROB RUN ; effet sur le lag non testé |
| Processeur, applis en fond, réseau, jeu | **Non tranché** |

**La cause exacte n'a pas été prouvée.** Il manquait des mesures prises au même moment : FPS, carte, processeur et ping pendant le lag. C'est précisément ce que Fluide doit apporter.

### 3.4 Pourquoi « ça ne s'active pas »

Trois cas à détecter automatiquement :

1. **AMD Fluid Motion Frames (AFMF) :** sur les RX 6000, AMD exige le plein écran exclusif et la synchro verticale désactivée. League of Legends était en « Sans bordures ».
2. **Radeon Super Resolution :** l'option n'agit que si le jeu tourne en plein écran, dans une résolution inférieure à celle de l'écran.
3. **Profil par jeu :** un réglage général peut ne pas s'appliquer à un jeu qui a son propre profil.

---

## 4. Le produit

### 4.1 Pour qui

**Cible principale :** le joueur PC qui a une machine de milieu de gamme, joue à plusieurs jeux connus et n'est pas technicien.

**Cible secondaire :** la personne qui dépanne ses amis et veut un rapport clair à partager.

### 4.2 Promesse

> **« Joue une minute. On te dit ce qui coince. »**

### 4.3 Principes

1. **Le verdict d'abord, les chiffres ensuite.**
2. **Une action à la fois**, de la plus simple à la plus coûteuse. Acheter du matériel arrive toujours en dernier.
3. **Dire quand on n'est pas sûr.** Chaque verdict a un niveau de confiance.
4. **Prouver l'amélioration** par une comparaison avant/après.
5. **Ne rien modifier sans accord.** Aucun « boost magique », aucun nettoyage de registre.

---

## 5. Fonctionnalités

### 5.1 V1, indispensable

| N° | Fonction | Critère d'acceptation |
|---|---|---|
| F1 | **Détection du jeu** | Le jeu au premier plan est reconnu en moins de 10 s. Choix manuel possible en cas d'erreur |
| F2 | **Mesures en direct** | FPS, 1 % bas, carte, mémoire vidéo, processeur (total et cœur le plus chargé), RAM, ping et pertes, au moins une fois par seconde |
| F3 | **Test de 60 secondes** | Lancé par un bouton ou un raccourci en jeu. Un son signale le début et la fin. Seules les secondes où le jeu est au premier plan comptent |
| F4 | **Verdict** | Une phrase, un niveau de confiance, 2 à 4 preuves chiffrées, 1 à 4 actions dans l'ordre |
| F5 | **Avant/après** | Deux tests du même jeu comparés côte à côte, avec une conclusion : mieux, pareil ou pire |
| F6 | **Applis en fond** | Liste triée par consommation. Fermeture une par une, avec confirmation. Jeux, anti-triche et processus système protégés |
| F7 | **Contrôle du PC** | Vitesse et nombre de barrettes de RAM, fréquence de l'écran, mode d'alimentation, version du pilote, espace disque |
| F8 | **Options Radeon** | Pour chaque jeu : option activée ou non, et condition manquante si elle ne peut pas agir |

### 5.2 V2, ensuite

- Équivalents NVIDIA (Reflex, DLSS Frame Generation) et Intel
- Rapport partageable en image ou en lien
- Fiches par jeu : bugs connus et meilleurs réglages
- Historique : « ce jeu tourne moins bien depuis la mise à jour du pilote »
- Version anglaise

### 5.3 Hors périmètre

- Overlay injecté dans le jeu (risque avec les anti-triches)
- Overclocking
- Modification des fichiers du jeu
- Installation automatique de pilotes

---

## 6. Logique de diagnostic

Ces seuils sont **des valeurs de départ à calibrer** sur de vraies parties. Ils doivent se trouver dans un fichier de configuration, pas dans le code.

| Verdict | Conditions | Première action |
|---|---|---|
| **Réseau** | Pertes ≥ 2 %, ou ping qui varie de plus de 40 ms, avec des FPS stables | Passer en câble Ethernet |
| **Mémoire vidéo pleine** | ≥ 95 % utilisée, avec saccades | Baisser les textures |
| **RAM pleine** | ≥ 90 % utilisée, avec saccades | Fermer l'appli la plus lourde |
| **Carte graphique au maximum** | Carte ≥ 95 %, FPS sous l'objectif | Baisser ombres et résolution de rendu |
| **Processeur au maximum** | Carte < 85 %, un cœur ≥ 90 % ou total ≥ 85 % | Fermer les applis en fond, baisser distance et foule |
| **FPS limités volontairement** | FPS très réguliers, proches de 30, 60 ou de la fréquence de l'écran | Vérifier limite de FPS et synchro verticale |
| **Saccades sans cause claire** | Beaucoup de saccades, rien n'est saturé | Tester sans applis ni options Radeon |
| **Tout va bien** | Objectif atteint, peu de saccades | Aucune |

**Règles importantes**

- **Saccade :** image qui prend plus de 25 ms **et** plus de 2,5 fois la durée médiane.
- **Plusieurs causes possibles :** afficher la principale en grand, les autres en dessous.
- **Réseau :** mesurer à la fois la box et internet. Si la box répond déjà mal, le problème est chez le joueur. Ce ping ne mesure pas le serveur du jeu, et l'interface doit le dire.
- **Processeur :** le total peut afficher 50 % alors qu'un seul cœur bloque le jeu. Toujours regarder le cœur le plus chargé.
- **Jeu en arrière-plan :** beaucoup de jeux baissent leurs FPS quand on change de fenêtre. Ces secondes ne doivent jamais entrer dans le calcul.
- **Objectif de FPS :** choisi par le joueur (60, 100, 144). Sans objectif, « trop lent » ne veut rien dire.

### Exemple de verdict attendu

> **Ton processeur ralentit le jeu.**
> Confiance : élevée
>
> - Ta carte graphique n'est utilisée qu'à 61 %
> - Un cœur du processeur est à 97 %
> - 38 saccades en 60 secondes
>
> **À faire :** ferme Overwolf et TikTok LIVE Studio, puis relance le test.

*(Chiffres d'illustration.)*

---

## 7. Marque

### 7.1 Nom

**Fluide**

- Il dit le résultat, pas la technique.
- Il est court, français et facile à dire.
- Il évite les termes déjà pris par les fabricants, comme « Anti-Lag » ou « Boost ».

**À vérifier avant tout dépôt ou lancement :** disponibilité auprès de l'INPI et de l'EUIPO, nom de domaine, noms proches sur le Microsoft Store. « Fluide » est un mot courant, donc difficile à protéger seul. Solutions de repli : *Sanslag*, *Zéro Accroc* (à vérifier aussi).

**Signature :** « Trouve ce qui coince. »

### 7.2 Ton

On tutoie, on fait des phrases courtes, on ne fait jamais la leçon.

| On écrit | On n'écrit pas |
|---|---|
| Ta carte graphique est à fond. | GPU-bound détecté. |
| Ferme Overwolf, puis relance le test. | Optimisez vos processus d'arrière-plan. |
| On n'est pas sûr. Essaie d'abord ça. | Erreur : analyse non concluante. |
| Pas besoin d'acheter de RAM. | Boostez votre PC maintenant ! |

### 7.3 Logo

*Mis à jour le 24/12/2026, à la demande d'Aymane (voir [decisions.md](decisions.md)).*

**Idée :** une rangée de barres penchées régulières, dont une seule dépasse. C'est le graphique des images d'un jeu : la barre qui dépasse, c'est la saccade.

- Version complète : symbole et mot « fluide » en minuscules
- Version icône : 4 barres, la troisième plus haute et ambre, sur une tuile aux coins coupés. Fichier : `app/src/Fluide.App/Assets/logo.svg`
- Doit rester lisible en 16 × 16 px dans la barre des tâches

### 7.4 Couleurs

L'ambre sert **uniquement** à montrer ce qui coince. S'il n'y a pas de problème, il n'y a pas d'ambre à l'écran.

| Rôle | Nom | Code |
|---|---|---|
| Fond | Encre | `#080B17` |
| Panneaux | Ardoise | `#111730` |
| Lignes de séparation | Brume | `#2C3866` |
| Texte principal | Craie | `#F1F4FF` |
| Texte secondaire | Galet | `#A9B4D6` |
| Fluide, tout va bien | Lagon | `#1FF0D0` |
| Élan : dégradés, onglet actif, jauges | Cobalt | `#3F5BFF` |
| Saccade, attention | Ambre | `#FFA51F` |
| Bloquant | Corail | `#FF4D5E` |

La couleur ne doit jamais être le seul signal : toujours l'accompagner d'un mot ou d'une icône.

### 7.5 Typographie

| Usage | Police |
|---|---|
| Verdict et chiffres | **Chakra Petch** (angles coupés, licence libre OFL, fournie avec l'appli) |
| Textes et boutons | **Barlow** (licence libre OFL, fournie avec l'appli) |

Les chiffres en direct doivent avoir une largeur fixe pour ne pas trembler. Texte courant : 14 px minimum.

### 7.6 Élément signature

**La bande d'images :** un graphique où chaque image du jeu est une barre fine. Les barres régulières sont en Lagon, les saccades montent en Ambre. On voit le problème avant de lire le moindre chiffre.

---

## 8. Écrans

### 8.1 Accueil, en direct

```
┌──────────────────────────────────────────────────────────┐
│ ▂▂▂▅▂ fluide        ROB RUN ▾          Objectif : 100 ▾  │
├──────────────────────────────────────────────────────────┤
│                                                          │
│  Ton processeur ralentit le jeu.                         │
│  Un cœur est à 97 %, la carte attend.                    │
│                                                          │
│  ▂▂▂▂▂▂▂▂▆▂▂▂▂▂▂▂▂▂▂▇▂▂▂▂▂▂▂▂▂▅▂▂▂▂▂▂▂▂▂▂▂▂▂▂▂▂▂▂        │
│                                                          │
│  84 FPS    31 FPS    61 %     97 %      11/16 Go  24 ms  │
│  moyenne   1 % bas   carte    cœur max  RAM       ping   │
│                                                          │
│                              [ Tester 60 secondes ]      │
├──────────────────────────────────────────────────────────┤
│  En direct     Mes tests     Applis en fond     Mon PC   │
└──────────────────────────────────────────────────────────┘
```

### 8.2 Les autres écrans

| Écran | Contenu |
|---|---|
| **Résultat du test** | Verdict, confiance, preuves, actions à cocher, bouton « Refaire le test » |
| **Mes tests** | Liste par jeu, comparaison avant/après |
| **Applis en fond** | Nom, processeur, RAM, bouton « Fermer » |
| **Mon PC** | Matériel, contrôles réussis ou à corriger, options Radeon par jeu |

### 8.3 États à prévoir

- Aucun jeu détecté : « Lance ton jeu, on s'occupe du reste. »
- FPS indisponibles : expliquer pourquoi et proposer d'activer la mesure
- Test trop court ou jeu quitté : dire qu'il manque des données, ne pas inventer de verdict
- Carte NVIDIA ou Intel : masquer la partie Radeon, garder tout le reste

---

## 9. Pistes techniques

Le développeur reste libre de ses choix. **Rien de cette partie n'a été testé dans une application**, sauf mention contraire.

### 9.1 Base recommandée

- **C# / .NET avec WPF ou WinUI 3**, bien adapté à Windows et à ses compteurs
- Windows 11 en priorité, Windows 10 si possible
- Données stockées uniquement sur le PC, sans compte et sans serveur en V1

### 9.2 Où trouver chaque mesure

| Mesure | Source |
|---|---|
| FPS et temps d'image | [PresentMon](https://github.com/GameTechDev/PresentMon), ou événements Windows (ETW) DXGI, D3D9 et DxgKrnl |
| Carte et mémoire vidéo | Compteurs `GPU Engine` et `GPU Adapter Memory` |
| Processeur | Compteurs `Processor Information`, par cœur |
| RAM | `GlobalMemoryStatusEx` |
| Vitesse des barrettes | Table SMBIOS de type 17 |
| Ping | ICMP vers la box et vers une adresse internet stable |
| Plein écran exclusif | `SHQueryUserNotificationState`, à valider avec plusieurs jeux |

### 9.3 Fichiers d'AMD Adrenalin

Dossier `%LOCALAPPDATA%\AMD\CN`, **lu avec succès sur la machine de test** :

| Fichier | Contenu |
|---|---|
| `gmdb.blb` (JSON) | Jeux et profils. `framegen_enabled` semble correspondre à AFMF, `upscaling_enabled` à Super Resolution |
| `RGStats.db` (SQLite) | Sessions de jeu : début, fin, en cours ou non |
| `GameReport\<jeu>\gpa.bin` (texte) | Temps de chaque image, en microsecondes |

Ce format n'est **pas documenté par AMD** et peut changer à chaque pilote. Il faut le lire sans jamais y écrire, et continuer à fonctionner s'il est absent ou illisible.

### 9.4 Pièges connus

1. **Windows en français :** les noms des compteurs sont traduits. Utiliser `PdhAddEnglishCounter`.
2. **Droits administrateur :** la mesure des FPS les demande en général. L'appli doit démarrer sans, puis proposer un bouton « Activer les FPS ».
3. **Images générées :** avec AFMF, préciser que les FPS affichés sont ceux du jeu, sans les images ajoutées, si la mesure le confirme.
4. **Pilotes tiers de mesure :** éviter ceux qui accèdent au noyau, souvent bloqués par Windows ou les anti-triches. Se passer des températures en V1 si nécessaire.
5. **Fermer une appli :** certaines restent près de l'horloge après fermeture. Vérifier qu'elles sont bien arrêtées.

---

## 10. Sécurité et confiance

- **Anti-triche :** aucune injection, aucune lecture de la mémoire du jeu, aucun hook. À tester avec Riot Vanguard et Easy Anti-Cheat avant toute diffusion.
- **Vie privée :** aucune donnée envoyée en V1. Un rapport partagé ne doit contenir ni nom d'utilisateur Windows, ni chemin de dossier.
- **Transparence :** chaque modification est annoncée, demandée et annulable.
- **Signature :** l'installateur doit être signé, sinon Windows SmartScreen affichera un avertissement.
- **Légèreté :** objectif de moins de 2 % du processeur et 150 Mo de RAM en jeu. Un outil contre le lag ne doit pas en créer.

---

## 11. Organisation de l'équipe

Une même personne peut tenir plusieurs rôles. Les noms sont à compléter.

| Rôle | Responsabilités | Qui |
|---|---|---|
| **Responsable produit** | Priorités, textes, validation de chaque lot | Aymane |
| **Développeur Windows** | Mesures, diagnostic, application, installateur | À compléter |
| **Designer** | Logo, écrans, composants | À compléter |
| **Testeurs** | Essais sur leurs jeux et leurs PC | À compléter (viser 5 à 10 joueurs) |

### 11.1 Qui décide

| Sujet | Décide | Consulté |
|---|---|---|
| Fonctions et priorités | Responsable produit | Développeur |
| Choix techniques | Développeur | Responsable produit |
| Interface et marque | Responsable produit | Designer |
| Seuils du diagnostic | Développeur | Testeurs |
| Sortie d'une version | Responsable produit | Toute l'équipe |

### 11.2 Fonctionnement

- **Un point par semaine :** démonstration de ce qui marche, blocages, priorités suivantes
- **Un tableau unique :** À faire, En cours, À tester, Terminé
- **Un dépôt Git :** une branche par fonction, relue avant intégration
- **Un journal des décisions :** une ligne par choix important, avec la date et la raison

### 11.3 Une tâche est terminée quand

1. Le critère d'acceptation de la partie 5 est rempli.
2. Elle a été testée sur la machine de référence **et** sur un autre PC.
3. Les cas d'erreur affichent un message clair.
4. Le responsable produit l'a validée.

---

## 12. Plan de réalisation

Les durées sont à chiffrer par le développeur.

| Lot | Contenu | Résultat attendu |
|---|---|---|
| **0. Prototype** | Mesurer FPS, carte et processeur sur 3 jeux | Preuve que les mesures sont justes, comparées à PresentMon |
| **1. Mesures** | F1, F2 | Écran en direct qui fonctionne |
| **2. Diagnostic** | F3, F4 | Premier verdict sur une vraie partie |
| **3. Preuve** | F5, F6 | Avant/après et applis en fond |
| **4. Contexte** | F7, F8 | Contrôle du PC et options Radeon |
| **5. Finition** | Marque, installateur signé, essais | Version bêta pour les testeurs |

**Commencer par le lot 0.** Si les FPS ne peuvent pas être mesurés de façon fiable avec les anti-triches, tout le projet est à revoir.

### 12.1 Jeux de test

| Jeu | Pourquoi |
|---|---|
| League of Legends | Limité par le processeur, anti-triche Vanguard |
| Valorant | FPS élevés, anti-triche Vanguard |
| ROB RUN | Moteur Unity, accès anticipé, Easy Anti-Cheat, en ligne |
| Minecraft Java | OpenGL, donc mesure des FPS différente |
| Un gros jeu solo récent | Limité par la carte graphique |

### 12.2 Réussite de la V1

- Le verdict est juste dans **au moins 8 cas sur 10** où la cause a été provoquée exprès : limite de FPS, RAM remplie, connexion dégradée, réglages au maximum.
- Un testeur comprend le verdict **sans aide**.
- Aucun blocage ni bannissement par un anti-triche.
- Les FPS mesurés s'écartent de moins de 3 % de ceux de PresentMon.

---

## 13. Risques

| Risque | Gravité | Réponse |
|---|---|---|
| Un anti-triche bloque l'appli | Élevée | Lecture seule, tests dès le lot 0, contact avec les éditeurs |
| Mauvais verdict | Élevée | Niveau de confiance, seuils calibrés, avant/après |
| AMD change ses fichiers | Moyenne | Partie Radeon isolée et facultative |
| Alerte de Windows ou de l'antivirus | Moyenne | Signature du code |
| Nom déjà utilisé | Moyenne | Vérification avant de payer un logo |

---

## 14. Questions ouvertes

1. L'appli est-elle gratuite, payante ou avec une version Pro ?
2. Est-ce un projet personnel ou un produit d'entreprise ? À qui appartient le code ?
3. Quel est le budget, et pour quelle date ?
4. La V1 vise-t-elle seulement les cartes AMD, ou toutes les cartes ?
5. Le code sera-t-il ouvert ? Cela aiderait la confiance des joueurs.

---

## 15. Première étape pour le développeur

1. Lire les parties 3, 5 et 6.
2. Signaler ce qui paraît infaisable ou mal défini.
3. Chiffrer le lot 0, puis donner une fourchette pour les lots 1 à 5.
4. Livrer le lot 0 : une fenêtre simple qui affiche FPS, 1 % bas, carte et cœur le plus chargé pendant une partie.

---

## Sources

- [AMD, conditions d'AFMF par génération de carte](https://amd.com/en/products/software/adrenalin/afmf.html)
- [AMD, notes de version Adrenalin 26.12.1](https://www.amd.com/en/resources/support-articles/release-notes/RN-RAD-WIN-26-12-1.html)
- [Steam, fiche de ROB RUN](https://store.steampowered.com/app/4262460/)
- Mesures de la partie 3 : fichiers AMD Adrenalin et League of Legends de la machine de test, relevés le 22 décembre 2026. L'utilisation de la RAM sur ROB RUN a été relevée par l'utilisateur.

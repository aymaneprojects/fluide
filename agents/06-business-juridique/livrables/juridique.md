# BIZ-3 : Règles et risques juridiques

| | |
|---|---|
| Agent | 06 Business et juridique |
| Date | 22/12/2026 |
| Confiance | Moyenne. Licence et signature vérifiées. Marques et droit français à confirmer par un professionnel. Je ne suis pas avocat |

> **Mise à jour du 22/12/2026 (orchestrateur) :** la V1 ne contient finalement pas PresentMon. Ses notices ne sont donc plus à fournir ; celles des bibliothèques utilisées sont dans `app/LICENCES-TIERCES.txt`.

## La réponse

**Une bêta gratuite et non signée est possible, avec des mentions claires.** La licence de PresentMon permet de le redistribuer. L'installateur non signé affichera une alerte SmartScreen, et Smart App Control (Windows 11) peut le bloquer. Avant de vendre, il faut un avis juridique (marques, Riot, statut).

## Les preuves

Toutes les pages ont été consultées le 22/12/2026.

| Constat | Source | Statut |
|---|---|---|
| PresentMon : licence MIT, © 2017-2024 Intel. Vente et redistribution permises si le copyright et le texte de la licence accompagnent chaque copie. Aucune garantie | [LICENSE.txt](https://github.com/GameTechDev/PresentMon/blob/main/LICENSE.txt) | Vérifié |
| Il inclut du code tiers (AMD, NVIDIA, Microsoft, Google, CEF) avec ses propres notices | [THIRD_PARTY.txt](https://github.com/GameTechDev/PresentMon/blob/main/THIRD_PARTY.txt) | Vérifié |
| `PresentMon-2.6.1-x64.exe` porte une signature au nom d'Intel (SHA-256 `809c3396…2845a`) | [Version 2.6.1](https://github.com/GameTechDev/PresentMon/releases/tag/v2.6.1) | Signature présente, validité non contrôlée |
| Sans signature : alerte « Windows a protégé votre PC », la réputation repart à zéro à chaque version. Smart App Control bloque les fichiers non signés sans réputation. Signé OV ou EV : alerte possible au début aussi | [Microsoft, SmartScreen](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/smartscreen-reputation) | Vérifié |
| Azure Artifact Signing : environ 9,99 $/mois, **particuliers aux USA et au Canada seulement**. Certificat OV : 150 à 300 $/an. EV : 400 $+/an, sans avantage SmartScreen | [Microsoft, options](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options) | Vérifié |
| Certum : « Open Source » cloud 49 € ; standard à partir de 139 € (code seul) ou 209 € (cloud). TVA à vérifier | [Boutique Certum](https://shop.certum.eu/code-signing.html) | Vérifié (prix affichés) |
| SignPath Foundation : gratuit, mais tout en open source, déjà publié, et l'éditeur affiché est la fondation | [Conditions](https://signpath.org/terms.html) | Vérifié |
| Microsoft Store : compte particulier gratuit. MSIX signé gratuitement ; un installateur EXE/MSI reste à signer soi-même | [Microsoft, options](https://learn.microsoft.com/en-us/windows/apps/package-and-deploy/code-signing-options) | Vérifié. MSIX avec PresentMon non testé |
| RGPD : une IP ou un e-mail peut être une donnée personnelle | [CNIL, art. 4](https://www.cnil.fr/fr/reglement-europeen-protection-donnees/chapitre1) | Vérifié |
| Un formulaire doit dire qui collecte, pourquoi, sur quelle base, qui reçoit, combien de temps, et les droits | [CNIL, art. 13](https://www.cnil.fr/fr/reglement-europeen-protection-donnees/chapitre3) | Vérifié |
| Riot : pas de projet commercial utilisant sa propriété (exceptions, dont clé API). Sans licence écrite : ni logos ni marques, ni noms en mots-clés | [Legal Jibber Jabber](https://www.riotgames.com/en/legal) (maj 2018) | Vérifié. Portée pour une simple mention : à juger par un pro |
| NVIDIA : usage de ses marques soumis à accord écrit | [Mentions NVIDIA](https://www.nvidia.com/en-us/about-nvidia/legal-info/) | Vérifié |
| AMD : mention de propriété des marques demandée | [AMD Trademarks](https://www.amd.com/en/legal/trademarks.html) | Page en erreur 503 ; vu en résumé de recherche seulement |
| Minecraft : mention « non officiel, non approuvé par Mojang ou Microsoft » | [Usage Guidelines](https://www.minecraft.net/en-us/usage-guidelines) | Page en erreur 503 ; résumé de recherche seulement |
| Cyber Resilience Act : les fabricants signalent les failles exploitées depuis le 11/09/2026 | [Commission européenne](https://digital-strategy.ec.europa.eu/en/policies/cra-reporting) | Vérifié. Application à Fluide : surtout si vendu (estimé) |

## Ce que ça change pour Fluide

- **Installateur :** y mettre `LICENSE.txt` et `THIRD_PARTY.txt` de PresentMon (et les montrer dans « À propos »). Ne pas modifier son `.exe`. Publier l'empreinte SHA-256 et expliquer l'alerte, sans conseiller de désactiver une protection.
- **Vie privée :** tout reste sur le PC, sans compte ni télémétrie (le RGPD pèse alors peu sur l'éditeur : estimé). Dire que le ping internet montre l'IP au serveur visé. Un rapport partagé retire nom Windows, chemins, IP et liste des applis. Bouton « Effacer mes données ».
- **AMD :** lecture seule, facultative. Sa licence logicielle n'a pas été lue.
- **Noms :** citer les jeux et cartes en texte simple, sans logo ni visuel, avec « Fluide est un projet indépendant, ni affilié ni approuvé par AMD, Intel, NVIDIA, Riot Games, Epic Games, Mojang ou Microsoft. Les marques appartiennent à leurs propriétaires. »

## Actions classées

**Avant la page d'attente**
1. Nom vérifié (BIZ-1) et responsable des données désigné (D-1).
2. Mentions RGPD, case de consentement non pré-cochée, désinscription, suppression.
3. Pas de logo, pas de nom de jeu en mot-clé, mention « indépendant ». Ne promettre aucune compatibilité anti-triche.

**Avant la bêta**
1. Notices PresentMon dans l'installateur, notice de confidentialité, conditions de bêta « sans garantie ».
2. Questions envoyées aux éditeurs (TEC-1) et tests sur comptes secondaires.
3. Choisir une licence pour le code (D-5) ; si ouvert, demander Certum ou SignPath.
4. Vérifier l'installateur avec Smart App Control actif.

**Avant la vente**
1. **Avocat :** marques, politique Riot, droit de la consommation, conditions de vente, CRA.
2. Statut juridique et fiscal (non étudié ici).
3. Signer l'appli et l'installateur, ou passer par le Store.

## Ce qu'on ne sait pas encore

- La TVA sur Certum et son délai de vérification d'identité.
- Si Riot tolère une appli payante qui cite ses jeux : à lui demander.

## Ce que j'attends d'Aymane

Choisir : bêta non signée (0 €) ou certificat dès la bêta (à partir de 49 € en open source). Trancher D-1, D-4 et D-5.

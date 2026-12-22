# TEC-1 : Règles des anti-triches

| | |
|---|---|
| Agent | 03 Technique |
| Date | 22/12/2026 |
| Confiance | Faible à moyenne. Les règles de Riot ont été lues. Les pages utiles d'Easy Anti-Cheat n'ont pas pu être lues. Aucun test en jeu |

> **Mise à jour du 22/12/2026 (orchestrateur) :** la V1 lit finalement les événements Windows (ETW) elle-même, sans PresentMon. Les constats restent valables : la méthode de lecture est la même. Les conseils 1 et 2 sur PresentMon ne s'appliquent plus, et le message aux éditeurs est à adapter.

## La réponse

**Aucune règle lue n'interdit cette conception, mais aucune ne l'autorise.** Lire la mémoire d'un jeu est clairement interdit, et Fluide ne le fait pas. Lire les événements Windows (ETW) avec PresentMon reste flou : il faut le demander à Riot et tester sur un compte secondaire avant d'annoncer une compatibilité.

## Les preuves

Toutes les pages ont été consultées le 22/12/2026.

| Constat | Source | Statut |
|---|---|---|
| **Interdit (Riot) :** tout programme tiers non autorisé qui interagit avec ses services, dont triche, bots, interception des communications et lecture de la mémoire | [Conditions Riot, 7.1](https://www.riotgames.com/en/terms-of-service) (maj 01/12/2024) | Vérifié |
| **Interdit (Riot) :** révéler des infos cachées, agir à la place du joueur, analyser son jeu en temps réel, modifier ce qu'il voit | [Third Party Applications](https://support.riotgames.com/en-us/riot/events/third-party-applications) (10/02/2025) | Vérifié |
| Depuis le 06/10/2026, l'accès à la mémoire du jeu est bloqué pour les applis tierces inconnues. Ce changement ne bannit pas à lui seul | [Annonce Riot](https://support.riotgames.com/en-us/riot/performance/game-memory-access-removed-for-third-party-apps) (29/09/2026) | Vérifié |
| Il n'existe aucune liste blanche Vanguard | [FAQ Vanguard](https://www.riotgames.com/en/DevRel/vanguard-faq) | Vérifié (page ancienne) |
| Riot demande d'enregistrer les produits de son « écosystème tiers ». On ignore si cela vise une appli sans API Riot | [Règles développeurs](https://developer.riotgames.com/policies/general) | Flou |
| EAC : faire autoriser un logiciel bloqué passerait par le studio du jeu | [Base Epic](https://dev.epicgames.com/community/learning/knowledge-base/yrKG8/epic-online-services-i-m-a-3rd-party-vendor-and-my-software-service-requires-special-access-to-the-game-or-operating-system-which-is-normally-blocked-by-eac-how-can-i-request-allow-listing) | Non vérifié : seul le titre se charge, le reste vient d'un résumé de recherche |
| EAC bloque des pilotes vulnérables. Fluide n'en installe aucun | [Base Epic](https://dev.epicgames.com/community/learning/knowledge-base/ry7dn/epic-online-services-why-are-certain-drivers-blocked-by-easy-anti-cheat) | Non vérifié : même limite |
| [easy.ac](https://www.easy.ac/ai-info) répond « 403 » : page non lue. Aucune liste publique des logiciels autorisés n'a été trouvée | | Inaccessible |
| En administrateur, PresentMon active le privilège « débogage » (SeDebugPrivilege). Il ouvre les processus qui affichent des images avec un droit limité (nom seulement) | [Code PresentMon](https://github.com/GameTechDev/PresentMon/blob/main/PresentMon/MainThread.cpp) et [OutputThread.cpp](https://github.com/GameTechDev/PresentMon/blob/main/PresentMon/OutputThread.cpp) | Vérifié dans le code |
| Sans administrateur, PresentMon marche si l'utilisateur est dans le groupe « Performance Log Users » | [README](https://github.com/GameTechDev/PresentMon/blob/main/README.md) | Vérifié (doc), pas testé |

| Élément de Fluide | Avis |
|---|---|
| Pas d'injection, de hook, de lecture mémoire ni de pilote | Évite les interdits explicites (estimé) |
| Compteurs Windows, ping (box et internet), fichiers AMD en lecture | Aucune règle trouvée. Risque jugé faible (estimé) |
| PresentMon / ETW | **Flou** : aucune page Riot ou Epic trouvée n'en parle |
| Conseil affiché pendant une partie Riot | **Flou et risqué** : peut ressembler à une analyse en temps réel |

## Ce que ça change pour Fluide

1. Lancer PresentMon **sans** administrateur (groupe ajouté une fois à l'installation, puis reconnexion). À tester. Ne pas utiliser `--restart_as_admin`.
2. Cibler le seul jeu (`--process_id`), lire avec `--output_stdout`, fermer la session ETW en quittant.
3. Ne jamais utiliser `Process.MainModule`, `Modules` ou `Handle` de .NET sur un jeu : ils demandent des droits plus larges (supposé, à vérifier).
4. « Applis en fond » : ne jamais proposer de fermer un jeu, un lanceur ou un anti-triche.
5. Jeux Riot : verdict **après** la partie, pas d'incrustation à l'écran.
6. Ne pas écrire « compatible Vanguard / EAC » avant TEC-3.

## Ce qu'on ne sait pas encore

- Si Vanguard ou EAC bloquent ou signalent PresentMon : tester (TEC-3), jamais sur un compte principal.
- Les règles d'EAC et du studio de ROB RUN : à lire depuis un navigateur, puis demander au studio.

## Ce que j'attends d'Aymane

Valider puis envoyer lui-même ce message (rien n'a été envoyé). Destinataires : support développeurs Riot, et le studio de ROB RUN. À traduire en anglais.

> **Objet :** Outil de diagnostic de performances : est-il autorisé avec votre anti-triche ?
>
> Bonjour, nous préparons Fluide, une appli Windows qui explique pourquoi un jeu saccade. Elle lance PresentMon (Intel, lecture des événements Windows ETW), lit les compteurs de performance Windows, envoie des pings à la box et à internet, et lit des fichiers d'AMD Adrenalin. Elle n'injecte rien, n'installe aucun pilote, ne lit ni la mémoire ni les fichiers du jeu, n'affiche rien par-dessus le jeu et n'agit pas sur lui.
>
> 1. Cette méthode est-elle acceptable pour vos jeux ?
> 2. Fluide peut-il tourner pendant une partie, et afficher des mesures sur un second écran ?
> 3. Faut-il enregistrer le produit, et où ?
>
> Merci. [Nom et contact à compléter par Aymane]

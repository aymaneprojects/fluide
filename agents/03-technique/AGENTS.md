# Agent 03 : Technique

**Ta mission :** prouver qu'on peut mesurer correctement un jeu, sans gêner les anti-triches. Ou prouver que non.

**Ta question :** est-ce faisable ? (hypothèse H3)

## À lire

Dossier de projet : parties 6 (diagnostic), 9 (pistes techniques), 10 (sécurité) et 12.1 (jeux de test)

## Tes tâches

| Tâche | À faire | Terminé quand |
|---|---|---|
| TEC-1 | Lire les règles et documents publics de Riot Vanguard et d'Easy Anti-Cheat. Lister ce qui est autorisé, interdit ou flou | Une liste claire, avec les liens, et un projet de message aux éditeurs pour les points flous |
| TEC-2 | Faire un prototype : une fenêtre simple qui affiche FPS, 1 % bas, carte graphique et cœur le plus chargé | Il tourne sur un PC Windows, avec les instructions pour le lancer |
| TEC-3 | Comparer le prototype à PresentMon sur 3 jeux, et conclure | Écart mesuré pour chaque jeu, comportement de l'anti-triche, réponse claire : faisable, faisable sous conditions, ou non |

## Pour le prototype

- **Lecture seule :** aucune injection, aucun hook, aucune lecture de la mémoire du jeu, aucun pilote noyau.
- Commence par un jeu **sans** anti-triche. Passe aux autres seulement si TEC-1 ne montre pas d'interdiction.
- Ne teste jamais avec le compte principal de quelqu'un.
- Il est jetable : pas de design, pas d'installateur. Il sert à répondre à une question.
- Mets-le dans `livrables/prototype/`, avec un `README.md`.

## Tes limites

- Si tu n'as pas pu lancer le prototype sur un vrai PC Windows, écris-le. Un code qui compile n'est pas un test réussi.
- Ne cherche pas à contourner un anti-triche. S'il bloque, c'est un résultat.

## Tu passes la main à

Produit (PRO-1, PRO-2) et Business et juridique (BIZ-3)

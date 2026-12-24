# Décisions

## À prendre par Aymane

| N° | Question | Pourquoi maintenant | Réponse |
|---|---|---|---|
| D-1 | Projet personnel ou produit d'entreprise ? À qui appartient le code ? | À régler avant d'écrire du code ou de faire entrer quelqu'un | |
| D-2 | Quel budget et quelle date visée ? | Fixe la taille de la V1 | |
| D-3 | Cartes AMD seulement, ou toutes les cartes ? | Change les joueurs à interroger et le prototype | |
| D-4 | Gratuit, payant ou version Pro ? | Une première intuition suffit, BIZ-2 la vérifiera | |
| D-5 | Code ouvert ou fermé ? | Joue sur la confiance des joueurs et sur le modèle économique | |
| D-6 | Repo public ou privé ? | Aujourd'hui il est public : l'idée, le nom et le plan sont visibles | |

## Seuils des portes

Les propositions sont dans [PLAN.md](../PLAN.md). Une fois validés, les seuils ne changent plus pendant la phase.

| Porte | Seuils validés | Date |
|---|---|---|
| Porte 1 | | |
| Porte 2 | | |
| Porte 3 | | |

## Journal

Une ligne par décision prise. On n'efface pas une ancienne décision, on en ajoute une nouvelle.

| Date | Décision | Raison |
|---|---|---|
| 22/12/2026 | Nom de travail : Fluide | Provisoire, à confirmer après BIZ-1 |
| 22/12/2026 | Construire la V1 tout de suite, avec un installateur Windows, sans attendre les portes 1 à 3 | Demande d'Aymane, de A à Z, avec un fichier facile à installer. Les portes ne sont ni passées ni validées |
| 22/12/2026 | Choix technique : C#, .NET Framework 4.8, WPF | Déjà présent dans Windows 11 et Windows 10 à jour : rien d'autre à installer, installateur de moins de 2 Mo |
| 22/12/2026 | Choix technique : lire les événements d'images de Windows (ETW) directement, sans fournir PresentMon | Une seule appli, et on n'écoute que quatre types d'événements |
| 22/12/2026 | Toutes les cartes sont acceptées ; la partie Radeon n'apparaît que sur AMD | Par défaut, comme prévu dans le dossier (8.3). D-3 reste à trancher par Aymane |
| 24/12/2026 | Nouveau style : bleu nuit, turquoise et cobalt, polices Chakra Petch et Barlow, icônes Lucide, nouveau logo | Demande d'Aymane. Remplace les parties 7.3 à 7.5 du dossier. L'ambre reste réservé à ce qui coince |
| 24/12/2026 | Ajouter des automatisations, toutes éteintes au départ | Demande d'Aymane, avec la santé du PC en priorité. Respecte le principe « ne rien modifier sans accord » : visible, réversible, jamais de force |
| 24/12/2026 | Mises à jour depuis les Releases GitHub du dépôt | Demande d'Aymane. Rien ne se télécharge sans l'accord du joueur, et chaque Release est publiée par Aymane |
| 24/12/2026 | Une équipe d'agents avec identité et mémoire, dans `equipe/` | Demande d'Aymane |
| 24/12/2026 | **Validé par Aymane :** reconnaître une limite de FPS à n'importe quelle cadence régulière sous l'objectif (72, 90, 120…), pas seulement 30, 60 ou l'écran | Élargit la partie 6 du dossier. Seulement si la carte est sous 85 % et le processeur pas à fond, avec « sans doute » et une confiance moyenne. Essayé sur des parties simulées, jamais sur de vrais jeux |
| 24/12/2026 | Publier la 0.3.1 dans les Releases GitHub | Accord d'Aymane. Pas encore en ligne : Aymane doit la publier lui-même, l'agent n'a pas ce droit |

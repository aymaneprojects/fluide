# Suivi des tâches

**Statuts :** À faire → En cours → À valider → Terminé

- Un agent change seulement le statut de **ses** tâches.
- Une tâche démarre quand toutes celles de la colonne « Attend » sont **Terminées**.
- Seul Aymane passe une tâche à **Terminé**.

## Phase 0 : cadrer

| Tâche | Agent | Quoi | Attend | Livrable | Statut |
|---|---|---|---|---|---|
| ORC-1 | 00 | Faire trancher les décisions D-1 à D-6 | | `docs/decisions.md` | À faire |
| ORC-2 | 00 | Faire valider les seuils de la porte 1 | | `docs/decisions.md` | À faire |

## Phase 1 : vérifier le problème

| Tâche | Agent | Quoi | Attend | Livrable | Statut |
|---|---|---|---|---|---|
| UTI-1 | 01 | Guide d'entretien et message de recrutement | | `guide-entretien.md` | À faire |
| UTI-2 | 01 | Synthèse de 10 entretiens menés par Aymane | ORC-2, UTI-1 | `synthese-entretiens.md` | À faire |
| UTI-3 | 01 | Méthode pour diagnostiquer un PC à la main | | `methode-diagnostic-manuel.md` | À faire |
| UTI-4 | 01 | Bilan de 5 PC diagnostiqués à la main | ORC-2, UTI-3 | `bilan-diagnostics.md` | À faire |
| MAR-1 | 02 | Concurrents et place de Fluide | | `concurrents.md` | À valider |
| MAR-2 | 02 | Plaintes publiques des joueurs sur le lag | | `plaintes-joueurs.md` | À faire |
| MAR-3 | 02 | Prix pratiqués | MAR-1 | `prix.md` | À valider |
| TEC-1 | 03 | Règles des anti-triches | | `anti-triche.md` | À valider |
| TEC-2 | 03 | Prototype de mesure | ORC-1, TEC-1 | `app/` (V1 complète, à la place du prototype) | À valider |
| TEC-3 | 03 | Rapport de faisabilité | TEC-2 | `faisabilite.md` | À faire |
| BIZ-1 | 06 | Disponibilité du nom | | `nom.md` | À valider |

**🚪 Porte 1 :** pas encore passée

## Phase 2 : définir la V1

| Tâche | Agent | Quoi | Attend | Livrable | Statut |
|---|---|---|---|---|---|
| PRO-1 | 04 | Contenu exact de la V1 | UTI-2, UTI-4, MAR-1, TEC-3 | `v1.md` | À faire |
| PRO-2 | 04 | Règles de diagnostic et cas de test | UTI-4, TEC-3 | `diagnostic.md` | À faire |
| DES-1 | 05 | Identité de marque | BIZ-1 | `identite.md` | À faire |
| DES-2 | 05 | Maquettes des écrans | PRO-1, PRO-2, DES-1 | `maquettes/` | À faire |
| DES-3 | 05 | Bilan du test de compréhension mené par Aymane | DES-2 | `test-maquettes.md` | À faire |
| BIZ-2 | 06 | Modèle économique | UTI-2, MAR-3 | `modele-economique.md` | À faire |
| BIZ-3 | 06 | Règles et risques juridiques | TEC-1 | `juridique.md` | À valider |

**🚪 Porte 2 :** pas encore passée

## Phase 3 : tester l'envie des joueurs

| Tâche | Agent | Quoi | Attend | Livrable | Statut |
|---|---|---|---|---|---|
| LAN-1 | 07 | Page d'attente avec inscription | PRO-1, DES-1, BIZ-3 | `page-attente/` | À faire |
| LAN-2 | 07 | Où en parler, et messages prêts à publier | MAR-2, PRO-1 | `diffusion.md` | À faire |
| LAN-3 | 07 | Bilan des inscriptions | LAN-1, LAN-2 | `bilan-demande.md` | À faire |

**🚪 Porte 3 :** pas encore passée

## Phase 4 : construire la V1

**Ouverte le 22/12/2026 à la demande d'Aymane, sans attendre les portes 1 à 3** (voir le journal de `docs/decisions.md`). La V1 est dans [`app/`](app/README.md). Les entretiens, les diagnostics à la main et les essais en jeu restent à faire : elle ne les remplace pas.

| Tâche | Agent | Quoi | Attend | Livrable | Statut |
|---|---|---|---|---|---|
| ORC-3 | 00 | Dossier de passage au développement | PRO-1, PRO-2, DES-3, TEC-3, LAN-3 | `passage-developpement.md` | À faire |

*Sauf indication contraire, chaque livrable va dans le dossier `livrables/` de son agent.*

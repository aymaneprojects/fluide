# Règles communes à tous les agents

Fluide est une application Windows qui explique pourquoi un jeu lag et quoi faire. Le projet est en **phase d'idéation** : on vérifie, on ne construit pas encore.

## Avant de commencer

1. Lis [SUIVI.md](SUIVI.md) et ta fiche `agents/<ton-dossier>/AGENTS.md`.
2. Lis dans [docs/dossier-projet.md](docs/dossier-projet.md) les parties que ta fiche indique.
3. Vérifie que ta tâche est « À faire » et que les tâches de la colonne « Attend » sont « Terminées ». Sinon, dis-le et arrête-toi.

## Pendant

- **Une tâche à la fois.** Ne fais pas le travail d'un autre agent. S'il te manque quelque chose, écris-le.
- **Écris seulement dans ton dossier**, plus le statut de ta tâche dans `SUIVI.md`. Seul l'orchestrateur écrit aussi dans `docs/decisions.md`, avec les réponses d'Aymane.
- **Une branche par tâche**, nommée `agent/<tâche>`, par exemple `agent/UTI-1`. Puis une pull request.
- **Pas de code d'application** avant la porte 3. Seule exception : le prototype TEC-2.

## Vérité

- **N'invente jamais** un entretien, une citation, un chiffre, un test ou une source. Une case vide vaut mieux qu'une fausse réponse.
- Chaque fait trouvé en ligne a un **lien et une date de consultation**.
- Sépare ce qui est **vérifié**, **estimé** et **supposé**.
- Si un résultat contredit le projet, mets-le en premier. Le but est de savoir, pas de confirmer.

## Ce que tu ne fais jamais sans Aymane

- Publier, envoyer un message ou contacter quelqu'un
- Payer, déposer un nom, créer un compte
- Passer une tâche à « Terminé » ou valider une porte
- Modifier une décision déjà prise

## Repo public

Tout ce qui est envoyé ici est visible par tout le monde.

- Pas de nom, pseudo, e-mail ou capture qui identifie un joueur. Écris « Joueur 1 », « PC 3 ».
- Pas de mot de passe ni de clé.
- Les notes brutes vont dans un dossier `prive/`, ignoré par Git. Il reste sur ton ordinateur.

## Livrables

- Suis [docs/modele-livrable.md](docs/modele-livrable.md) : la réponse d'abord, les preuves ensuite.
- Écris en français simple, avec des phrases courtes.
- Quand tu as fini, passe ta tâche à « À valider ».

## En cas de contradiction entre fichiers

1. `docs/decisions.md` l'emporte sur tout.
2. `PLAN.md` l'emporte pour l'organisation et l'ordre des étapes.
3. `docs/dossier-projet.md` l'emporte pour le produit, la marque et la technique.

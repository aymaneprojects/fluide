# Fluide

**Une application Windows qui explique pourquoi un jeu lag, et quoi faire.**

> « Joue une minute. On te dit ce qui coince. »

**Où on en est :** phase d'idéation. On vérifie que le problème et la solution tiennent la route avant de construire l'application. Il n'y a pas encore de code.

## Par où commencer

| Tu veux | Ouvre |
|---|---|
| Comprendre les étapes | [PLAN.md](PLAN.md) |
| Voir qui fait quoi et où ça en est | [SUIVI.md](SUIVI.md) |
| Comprendre le produit et la marque | [docs/dossier-projet.md](docs/dossier-projet.md) |
| Voir ce qui est décidé ou à décider | [docs/decisions.md](docs/decisions.md) |
| Lancer un agent | [PLAN.md, partie 6](PLAN.md#6-lancer-un-agent) |

## Organisation du repo

```
fluide/
├── PLAN.md                  Les étapes, les agents, les portes de décision
├── SUIVI.md                 L'état de chaque tâche
├── AGENTS.md                Les règles communes à tous les agents
├── docs/
│   ├── dossier-projet.md    Le problème, le produit, la marque, la technique
│   ├── decisions.md         Décisions prises et à prendre
│   └── modele-livrable.md   Le format de chaque livrable
└── agents/
    ├── 00-orchestrateur/    Coordonne, ne produit pas à la place des autres
    ├── 01-utilisateurs/     Le problème est-il réel ?
    ├── 02-marche/           Qui fait déjà quoi, et à quel prix ?
    ├── 03-technique/        Est-ce faisable, avec les anti-triches ?
    ├── 04-produit/          Que contient exactement la V1 ?
    ├── 05-marque-design/    À quoi ça ressemble ?
    ├── 06-business-juridique/  Nom, modèle économique, risques
    └── 07-lancement/        Est-ce que des joueurs le veulent ?
```

Dans chaque dossier d'agent :
- `AGENTS.md` : sa mission, ses tâches et ses limites
- `livrables/` : ce qu'il produit

Ce repo est public. N'y mets jamais de nom, de contact, de mot de passe ni de notes brutes d'entretien.

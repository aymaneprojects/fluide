# Plan du projet Fluide

Ce fichier dit **quoi faire, dans quel ordre, et quand s'arrêter**. L'état d'avancement est dans [SUIVI.md](SUIVI.md), le détail du produit dans [docs/dossier-projet.md](docs/dossier-projet.md).

## 1. L'idée du plan

En phase d'idéation, le but n'est pas de construire. Le but est de **vérifier le moins cher possible ce qui pourrait tuer le projet**.

Cinq hypothèses portent Fluide. Tant qu'elles ne sont pas vérifiées, coder l'application est un pari.

| N° | Hypothèse | Si elle est fausse | Vérifiée par |
|---|---|---|---|
| H1 | Des joueurs ont souvent des lags qu'ils n'arrivent pas à expliquer | Pas de problème à résoudre | UTI-2, MAR-2 |
| H2 | On peut trouver la bonne cause avec quelques mesures | Le verdict ne vaut rien | UTI-4 |
| H3 | On peut mesurer les FPS sans gêner les anti-triches | L'application est inutilisable sur les jeux les plus joués | TEC-1, TEC-3 |
| H4 | Aucun outil ne fait déjà ça simplement | Pas de raison de choisir Fluide | MAR-1 |
| H5 | Des joueurs veulent l'utiliser, au-delà de nos amis | Pas de marché | LAN-3 |

**H2 et H3 sont les plus risquées.** Elles passent en premier.

## 2. Vue d'ensemble

```
PHASE 0        PHASE 1              PHASE 2            PHASE 3             PHASE 4
Cadrer    →    Vérifier        →    Définir       →    Tester l'envie →    Construire
               le problème          la V1              des joueurs         la V1
                        │                    │                    │
                     PORTE 1              PORTE 2              PORTE 3
```

À chaque porte, Aymane choisit : **continuer, ajuster ou arrêter**. Arrêter à la porte 1 coûte peu. Arrêter après avoir tout construit coûte cher.

## 3. Les phases

### Phase 0 : cadrer

**But :** lever les questions que seul Aymane peut trancher.

| Tâche | Agent | Résultat |
|---|---|---|
| ORC-1 | 00 Orchestrateur | Les décisions D-1 à D-6 ont une réponse |
| ORC-2 | 00 Orchestrateur | Les seuils de la porte 1 sont validés **avant** de voir les résultats |

### Phase 1 : vérifier le problème

**But :** savoir si le problème est réel, si on sait le résoudre et si c'est faisable.

Quatre agents travaillent en parallèle :

| Agent | Tâches | Question |
|---|---|---|
| 01 Utilisateurs | UTI-1 à UTI-4 | Le problème est-il réel ? Notre méthode trouve-t-elle la cause ? |
| 02 Marché | MAR-1 à MAR-3 | Qui fait déjà quoi, et à quel prix ? |
| 03 Technique | TEC-1 à TEC-3 | Peut-on mesurer sans gêner les anti-triches ? |
| 06 Business et juridique | BIZ-1 | Le nom Fluide est-il libre ? |

**Le test le plus important est UTI-4 :** dépanner 5 PC à la main, avec des outils qui existent déjà et les règles du dossier. Si une personne n'y arrive pas à la main, l'application n'y arrivera pas non plus. Ça se fait sans une ligne de code.

### 🚪 Porte 1 : est-ce que ça vaut le coup ?

| Critère proposé | Preuve |
|---|---|
| 10 joueurs interrogés, dont au moins 6 ont eu un lag inexpliqué dans les 3 derniers mois **et** ont cherché une solution | UTI-2 |
| Cause trouvée et amélioration mesurée sur au moins 3 PC sur 5 | UTI-4 |
| FPS mesurés à moins de 3 % de PresentMon sur 3 jeux, sans blocage par un anti-triche | TEC-3 |
| On sait dire en une phrase ce que Fluide fait mieux que les autres | MAR-1 |

### Phase 2 : définir la V1

**But :** savoir exactement quoi construire, et à quoi ça ressemble.

| Agent | Tâches | Question |
|---|---|---|
| 04 Produit | PRO-1, PRO-2 | Que contient la V1, et que laisse-t-on de côté ? |
| 05 Marque et design | DES-1 à DES-3 | Un joueur comprend-il le verdict sans aide ? |
| 06 Business et juridique | BIZ-2, BIZ-3 | Comment ça gagne de l'argent, et quelles règles respecter ? |

### 🚪 Porte 2 : est-ce clair ?

| Critère proposé | Preuve |
|---|---|
| La V1 tient en une page, chaque fonction répond à un besoin entendu en entretien | PRO-1 |
| 4 personnes sur 5 comprennent le verdict sans aide | DES-3 |
| Le nom est choisi et vérifié | BIZ-1 |
| Le modèle économique est choisi | BIZ-2 |

### Phase 3 : tester l'envie des joueurs

**But :** mesurer si des inconnus veulent Fluide, avant de payer le développement.

| Agent | Tâches | Question |
|---|---|---|
| 07 Lancement | LAN-1 à LAN-3 | Des joueurs laissent-ils leur e-mail pour l'avoir ? |

### 🚪 Porte 3 : est-ce qu'on construit ?

| Critère proposé | Preuve |
|---|---|
| Au moins 100 inscrits, hors amis et famille | LAN-3 |
| Ils viennent d'au moins 3 endroits différents | LAN-3 |
| Au moins 10 volontaires pour la bêta | LAN-3 |
| Budget et personne pour développer identifiés | ORC-3 |

### Phase 4 : construire la V1

**On n'ouvre cette phase qu'après la porte 3.** L'orchestrateur prépare alors le passage au développement (ORC-3), puis on crée :

- `app/` pour le code de l'application
- `agents/08-developpement/` et `agents/09-tests/`

Les lots de développement sont décrits dans le [dossier de projet, partie 12](docs/dossier-projet.md#12-plan-de-réalisation). Le lot 0 est déjà fait en phase 1 : c'est TEC-2.

*Tous les chiffres des portes sont des propositions. Aymane les fixe avant chaque phase, pas après avoir vu les résultats.*

## 4. Les agents

| N° | Agent | Il répond à | Phase |
|---|---|---|---|
| 00 | [Orchestrateur](agents/00-orchestrateur/AGENTS.md) | Qu'est-ce qu'on fait ensuite ? | Toutes |
| 01 | [Utilisateurs](agents/01-utilisateurs/AGENTS.md) | Le problème est-il réel ? | 1 |
| 02 | [Marché](agents/02-marche/AGENTS.md) | Qui fait déjà quoi ? | 1 |
| 03 | [Technique](agents/03-technique/AGENTS.md) | Est-ce faisable ? | 1 |
| 04 | [Produit](agents/04-produit/AGENTS.md) | Que contient la V1 ? | 2 |
| 05 | [Marque et design](agents/05-marque-design/AGENTS.md) | À quoi ça ressemble ? | 2 |
| 06 | [Business et juridique](agents/06-business-juridique/AGENTS.md) | Est-ce viable et autorisé ? | 1 et 2 |
| 07 | [Lancement](agents/07-lancement/AGENTS.md) | Est-ce que des joueurs le veulent ? | 3 |

## 5. Ce que seul Aymane peut faire

Les agents préparent et analysent. Ces actions restent humaines :

- **Parler aux joueurs** et dépanner les 5 PC (UTI-2, UTI-4)
- **Montrer les maquettes** à 5 personnes (DES-3)
- **Publier** la page et les messages (LAN-3)
- **Contacter** les éditeurs d'anti-triche, si TEC-1 le recommande
- **Payer, déposer un nom, créer un compte**
- **Passer une tâche à « Terminé »** et décider aux portes

Un agent ne peut pas remplacer un vrai entretien. Des réponses de joueurs inventées fausseraient toutes les décisions.

## 6. Lancer un agent

Ouvre ton outil dans le repo et colle ceci, en changeant le dossier et la tâche :

```
Tu es l'agent 01-utilisateurs du projet Fluide.
Lis AGENTS.md, SUIVI.md, puis agents/01-utilisateurs/AGENTS.md.
Fais la tâche UTI-1, et seulement elle.
Mets le résultat dans le dossier livrables/ de ton agent.
Termine par ce que tu n'as pas pu vérifier et ce que tu attends de moi.
```

Un agent fait **une tâche à la fois**. Avant d'en lancer deux ensemble, vérifie dans SUIVI.md que l'une ne dépend pas de l'autre.

## 7. Par où commencer

1. **Aymane** répond aux décisions [D-1 à D-6](docs/decisions.md) et valide les seuils de la porte 1.
2. **Lancer 4 agents en parallèle**, leurs tâches ne dépendent de rien :
   - 01 Utilisateurs : UTI-1, puis UTI-3
   - 02 Marché : MAR-1
   - 03 Technique : TEC-1
   - 06 Business et juridique : BIZ-1
3. **Aymane** commence à chercher 10 joueurs à interroger. C'est souvent le plus long, donc ça démarre tout de suite.

# Aide de Fluide

Fluide te dit pourquoi ton jeu lag, et quoi essayer d'abord. Version 0.3.0 pour Windows 10 (à jour) et Windows 11, 64 bits.

## Installer

1. Télécharge le fichier `Fluide-Installation` depuis le [GitHub de Fluide](https://github.com/aymaneprojects/fluide/actions/workflows/windows.yml) (il faut un compte). Ouvre l'essai réussi le plus récent, puis télécharge « fluide » en bas de la page.
2. Double-clique dessus. Si Windows le bloque, va voir les questions fréquentes.
3. Accepte la demande de Windows, puis clique sur **Installer**.

Pour l'enlever : Paramètres > Applications > Fluide > Désinstaller. On te demande si tu veux aussi effacer tes tests.

## Ton premier test

1. Ouvre Fluide et clique sur **Activer les FPS**. Windows te demande ton accord : dis oui.
2. Lance ton jeu, puis appuie sur **Ctrl + Alt + T**.
3. Joue normalement pendant 60 secondes. Un son marque le début et la fin.
4. Reviens dans Fluide, lis le verdict et fais la première action. Refais le test pour voir si ça a marché.

Si tu sors du jeu avec Alt + Tab, le test se met en pause.

## Les automatisations

Elles sont dans l'onglet **AUTO**. **Tout est éteint au départ** : tu allumes seulement ce que tu veux. Fluide doit rester ouvert, même réduit.

| Automatisation | Ce que ça fait | Ce que ça ne fait pas | Pour annuler |
|---|---|---|---|
| **Mode performances** | Après 10 secondes de jeu, passe l'alimentation de Windows en « Performances élevées ». Remet ton mode ensuite, dès que tu passes sur batterie, ou si tu laisses le jeu de côté 5 minutes | Ne change rien sur batterie, ni si ton PC a un mode du fabricant, ni si les FPS sont activés avec le compte de quelqu'un d'autre. Ne garantit pas plus de FPS | Éteins l'option. Si Fluide ou le PC a planté, ton mode revient à la prochaine ouverture de ta session Windows, ou quand tu rouvres Fluide |
| **Fermer des applis** | Après 10 secondes de jeu, demande une fois aux applis que tu as choisies de se fermer. Coche-les dans l'onglet **Applis** | Ne force jamais. Ne ferme ni Windows, ni les jeux, ni les lanceurs et anti-triches qu'il connaît. Ne rouvre pas les applis ensuite | Retire l'appli de la liste, puis rouvre-la toi-même |
| **Test automatique** | Lance un test après 2 minutes de jeu, une fois par partie | Ne marche pas sans les FPS activés. Ne se lance pas si tu as déjà fait un test pendant la partie | Éteins l'option. Un test se supprime dans **Mes tests** |
| **Santé du PC** | Vérifie tes disques, la place libre, les arrêts brutaux et le dernier redémarrage, à l'ouverture puis toutes les 6 heures hors jeu | Ne répare rien et n'efface rien. Un triangle à côté de **Mon PC** te dit combien de points regarder | Éteins l'option |
| **Mises à jour** | Demande à GitHub s'il existe une version plus récente, une fois par jour au plus. Vérifie que le fichier téléchargé est bien celui publié | Ne télécharge rien sans ton accord | Éteins l'option |
| **Ouvrir avec Windows** | Ouvre Fluide réduit dans la barre des tâches | N'active pas les FPS : fais-le avant de jouer | Éteins l'option dans Fluide, ou dans le Gestionnaire des tâches |

Le temps compte seulement quand le jeu est devant toi à l'écran. Fluide n'agit que pour un jeu dont il est sûr. Pour les autres, choisis « … est bien un jeu » dans la liste **Jeu**.

## La santé de ton PC

Tout est dans l'onglet **Mon PC**.

- **Disque « à surveiller » ou « en mauvais état » :** copie tout de suite tes fichiers importants ailleurs. Même un disque sans problème signalé peut lâcher : garde toujours une copie.
- **Plusieurs arrêts brutaux :** si ce n'était ni toi ni une coupure de courant, fais vérifier l'alimentation et la chaleur du PC.
- **Disque presque plein :** désinstalle un jeu que tu n'utilises plus.
- **Pas redémarré depuis 7 jours :** choisis **Redémarrer** dans le menu Démarrer, pas « Arrêter ».

## Questions fréquentes

**Mon jeu n'est pas reconnu.** Laisse-le ouvert, reviens dans Fluide et choisis-le dans la liste **Jeu**. Fluide s'en souviendra.

**Je ne vois pas les FPS.** Clique sur **Activer les FPS** et accepte la demande de Windows. C'est à refaire à chaque ouverture. Retourne ensuite quelques secondes dans le jeu. Si rien ne vient, ce jeu affiche peut-être ses images d'une façon que Fluide ne sait pas mesurer.

**Windows bloque Fluide.** Fluide n'est pas signé : Windows ne peut pas vérifier qui l'a fait. Il y a deux cas.

- *« Windows a protégé votre ordinateur » :* si ton fichier vient bien du GitHub de Fluide, clique sur **Informations complémentaires**, puis **Exécuter quand même**.
- *Le Contrôle intelligent des applications de Windows 11 bloque Fluide :* on n'a pas de solution aujourd'hui. Windows ne permet pas de faire une exception pour une seule appli. Garde cette protection allumée et attends une version signée.

**Et les anti-triches ?** Fluide ne modifie pas le jeu, ne lit pas sa mémoire et n'installe pas de pilote. Mais aucun éditeur ne l'a validé, et on ne l'a pas essayé avec Vanguard ni Easy Anti-Cheat. On ne peut rien te promettre. Pour un jeu en ligne, commence avec un compte secondaire.

**Est-ce que Fluide envoie mes données ?** Non. Tes tests, tes réglages et les erreurs restent sur ton PC. Fluide utilise internet pour deux choses :

- pendant le jeu, un petit signal par seconde vers ta box et vers l'adresse 1.1.1.1, pour mesurer ta connexion ;
- les mises à jour, sur GitHub.

Comme pour tout site, ces services voient ton adresse internet. Fluide ne leur envoie ni ton nom, ni tes jeux, ni tes tests.

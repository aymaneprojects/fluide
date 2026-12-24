# L'application Fluide

Version 0.3.1, pour Windows 10 (à jour) et Windows 11, 64 bits.

## Installer

1. Télécharge `Fluide-Installation-0.3.1.exe` depuis les [Releases](https://github.com/aymaneprojects/fluide/releases). Si la page est vide, la version n'est pas encore publiée : le fichier est aussi dans les résultats de l'action [Windows](https://github.com/aymaneprojects/fluide/actions/workflows/windows.yml), dans l'archive « fluide » (il faut un compte GitHub).
2. Double-clique dessus. L'installateur n'est pas signé : Windows affiche « Windows a protégé votre ordinateur ». Clique sur **Informations complémentaires**, puis **Exécuter quand même**.
3. Accepte la demande de Windows, puis clique sur **Installer**.

Si Smart App Control est actif sur Windows 11, il peut bloquer l'installateur sans proposer de continuer. Il n'y a pas de solution propre sans signature.

Pour l'enlever : Paramètres > Applications > Fluide > Désinstaller.

## Utiliser

1. Ouvre Fluide et clique sur **Activer les FPS**. Windows demande ton accord : c'est lui qui compte les images, et il réserve cette lecture aux administrateurs.
2. Lance ton jeu. S'il n'est pas reconnu, choisis-le dans la liste « Jeu ».
3. Clique sur **Tester 60 secondes** ou appuie sur **Ctrl + Alt + T** en jeu. Un son marque le début et la fin.
4. Lis le verdict, fais la première action, puis refais le test : Fluide te dit si c'est mieux, pareil ou pire.

**Jeux avec anti-triche :** Fluide n'injecte rien, ne lit pas la mémoire du jeu et n'installe pas de pilote. Mais aucun éditeur ne l'a validé, et il n'a pas été essayé avec Vanguard ni Easy Anti-Cheat. Commence avec un compte secondaire.

Pour aller plus loin, automatisations comprises : [AIDE.md](AIDE.md). Le projet est relu par des agents IA, chacun avec un métier : [equipe/](../equipe/README.md).

## Ce qui est testé, et ce qui ne l'est pas

| Quoi | État |
|---|---|
| Règles de diagnostic, comparaison, protections | 128 tests automatiques |
| Installer, ouvrir, fermer, désinstaller | Testé à chaque changement sur Windows Server (GitHub) |
| Justesse des FPS, 1 % bas et saccades | Moins de 0,1 % d'écart de FPS avec PresentMon 2.3.1 et avec la vérité, sur **un faux jeu** Direct3D 11 |
| Coût | Moins de 1 % du processeur. 57 Mo de RAM sans la fenêtre, 86 Mo avec |
| Vrais jeux, anti-triches, Vulkan, OpenGL, Direct3D 9 | **Pas testé** |
| Vraie carte graphique, mémoire vidéo, ping, options Radeon | **Pas testé** : la machine d'essai n'en a pas |
| Mode performances, fermeture d'applis | Testé sur Windows Server avec une appli d'essai, y compris après un arrêt brutal de Fluide. **Pas testé** sur un PC de joueur ni sur portable |
| Mise à jour | Lecture de la réponse de GitHub testée. **Le téléchargement réel n'est pas testé** : aucune version n'est publiée |
| Santé des disques | **Pas testé** sur un disque en mauvais état |
| Justesse des verdicts | 34 profils simulés. **Pas testé** sur de vrais problèmes. Les seuils sont ceux du dossier, à calibrer |

## Limites connues

- Les images ajoutées par DLSS ou FSR dans le jeu sont comptées comme de vraies images.
- Le format des fichiers AMD n'est pas documenté. Fluide y cherche `framegen_enabled` et `upscaling_enabled`, sans avoir pu l'essayer sur un vrai fichier.
- Le cœur le plus chargé est une moyenne sur une seconde : un jeu qui saute d'un cœur à l'autre peut paraître moins chargé qu'il ne l'est.

## Organisation

| Dossier | Contenu |
|---|---|
| `src/Fluide.Core` | Diagnostic, statistiques, comparaison. Sans Windows, donc testable partout |
| `src/Fluide.App` | Mesures Windows (`Mesure/`) et interface (`Ui/`). Les seuils sont dans `regles.json` |
| `tests` | Tests automatiques |
| `installateur` | Script NSIS |
| `tools` | Faux jeu, comparaison avec PresentMon, icône |

## Construire

Il faut le SDK .NET 10 et NSIS, sous Linux ou Windows (Git Bash) :

```bash
app/construire.sh
```

L'installateur arrive dans `app/sortie/`. Pour les tests :

```bash
dotnet test app/tests/Fluide.Core.Tests
```

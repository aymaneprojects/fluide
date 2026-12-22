# MAR-1 : les outils concurrents

| | |
|---|---|
| Agent | 02 Marché |
| Date | 22 décembre 2026 |
| Confiance | Moyenne : aucun outil n'a été installé ni testé. Plusieurs pages officielles ont été lues par le moteur de recherche seulement |

## La réponse

**Oui, des concurrents donnent déjà un verdict comme Fluide** : NVIDIA G-Assist (gratuit), Arbiter (19,99 $ sur Steam) et Stuttometer (gratuit).
Le verdict seul ne distingue donc pas Fluide.
Ce qui peut le distinguer : le français simple, le cas AMD (option activée mais sans effet) et la preuve avant/après. Ce n'est pas encore prouvé.

## Les preuves

Tous les liens ont été consultés le 22 décembre 2026.

| Constat | Source | Statut |
|---|---|---|
| G-Assist analyse les saccades, les FPS et le délai, avec un jeu lancé. Gratuit, en anglais, cartes RTX (6 Go ou plus) seulement | [NVIDIA](https://www.nvidia.com/en-us/software/nvidia-app/g-assist/) | Vérifié (annonce éditeur) |
| Un essai de presse juge G-Assist décevant | [Windows Central](https://www.windowscentral.com/hardware/cpu-gpu-components/nvidia-project-g-assist-tested) | Vu en résumé, date inconnue |
| Arbiter cherche le goulot (processeur, carte, pilotes, chaleur, Windows), propose des corrections annulables. 19,99 $, en anglais, sorti le 6 juin 2026, aucun avis | [Steam](https://store.steampowered.com/app/4559170) | Vérifié (annonce éditeur) |
| Stuttometer classe les causes probables d'une saccade avec un score de confiance. Gratuit, code ouvert, droits administrateur. Sortie technique (fichier JSON) | [GitHub](https://github.com/xdr0p/stuttometer) | Vérifié (annonce de l'auteur) |
| stutter-test dit pourquoi un jeu saccade et compare deux enregistrements. Petit projet (10 étoiles) | [GitHub](https://github.com/jkoens3/stutter-test) | Vérifié (annonce de l'auteur) |
| AMD propose un assistant (AMD Chat), réservé surtout aux RX 9000. Rien vu qui explique un lag sur RX 6000 | [AMD](https://www.amd.com/en/products/software/adrenalin/amd-chat.html) | Vu en résumé |
| NVIDIA App affiche FPS, 1 % bas, usage carte et processeur, latence | [NVIDIA](https://www.nvidia.com/en-us/software/nvidia-app/) | Vérifié |
| PresentMon montre l'équilibre processeur/carte (« GPU Busy »). Des chiffres, pas de phrase | [Intel](https://game.intel.com/us/intel-presentmon/) | Vu en résumé |
| CapFrameX enregistre, trace et compare. Pas d'explication de cause sur sa page | [CapFrameX](https://www.capframex.com/features) | Vérifié |
| FrameView et MSI Afterburner mesurent et affichent | [FrameView](https://www.nvidia.com/en-us/geforce/technologies/frameview/), [MSI](https://us.msi.com/Landing/afterburner) | Vérifié / vu en résumé |
| La Game Bar de Windows affiche processeur, carte, RAM, FPS. Gaming Copilot (bêta) a un petit coût en performance | [Xbox](https://news.xbox.com/en-us/2020/10/29/xbox-game-bar-update-introducing-resources-widget/), [TechRadar](https://www.techradar.com/computing/windows/microsofts-gaming-copilot-ai-is-now-in-windows-11s-game-bar-and-i-cant-decide-whether-this-is-a-good-or-bad-thing) | Vu en résumé |
| Razer Cortex « booste » (ferme des processus, nettoie). Il n'annonce pas de diagnostic | [Razer](https://www.razer.com/cortex) | Vérifié |
| ExitLag, WTFast, NoPing ne traitent que le réseau (ou le vendent avec un « booster ») | voir [prix.md](prix.md) | Estimé |
| ChatGPT ou Claude peuvent conseiller, mais sans mesurer le PC par eux-mêmes | Aucune source | Supposé |

## Ce que ça change pour Fluide

- **Abandonner** l'idée « personne n'explique la cause ».
- **Garder** : verdict en français, une action à la fois, niveau de confiance, avant/après, box contre internet.
- **Mettre en avant** les conditions AMD (AFMF, Super Resolution) : G-Assist ne sert pas les cartes AMD.
- Phrase à tester : « Fluide te dit en français ce qui coince, sur ta carte AMD aussi, et te prouve que c'est réglé. »

## Ce qu'on ne sait pas encore

- Si les verdicts des concurrents sont justes : les essayer sur la machine de test avec une cause provoquée.
- Les avis des joueurs sur ces outils (voir MAR-2).
- S'il existe d'autres outils, surtout en français : la recherche n'en a pas trouvé, ce qui ne prouve rien.

## Ce que j'attends d'Aymane

Essayer Stuttometer sur son PC (attention : le programme demande les droits administrateur, et l'anti-triche peut réagir).

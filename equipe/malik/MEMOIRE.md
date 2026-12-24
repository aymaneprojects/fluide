# Mémoire de Malik

Ce qui servira la prochaine fois : faits vérifiés, pièges, points ouverts. Court, daté, sans donnée personnelle.

## 2026-12-24 : relecture des automatisations 0.3.0

Vérifié (documentation Microsoft lue ce jour, ou essai de `Automate.cs` et `Processus.cs`) :

- Les trois GUID de plans du code sont justes. « Meilleure efficacité » (`961cc777…`) aussi. [Plans](https://learn.microsoft.com/en-us/windows/win32/power/power-policy-settings), [modes](https://learn.microsoft.com/en-us/windows-hardware/customize/desktop/customize-power-slider).
- Un PC en Modern Standby n'accepte que le plan Équilibré ou un dérivé. « Pas de mode performances » y est normal.
- « Arrêter » garde le noyau en mémoire si le démarrage rapide est actif, et ferme quand même les applis. « Redémarrer » repart de zéro. [Source](https://learn.microsoft.com/en-us/windows-hardware/drivers/kernel/distinguishing-fast-startup-from-wake-from-hibernation).
- Sans FPS mesurés, toute appli inconnue en plein écran passe pour un jeu (mpv, MPC-HC, PotPlayer, Zoom).
- Un réglage changé pendant la partie peut faire oublier l'ordre « remettre le plan ».

À essayer sur un vrai Windows :

- Compte sans droits : lecture de `MSFT_PhysicalDisk.HealthStatus` et du journal « Système ». Microsoft n'écrit pas quels droits il faut.
- Fermeture de session, coupure de courant et passage sur batterie en pleine partie.
- Mise en veille quand le plan Performances élevées reste actif.

Piège : le plan est global au PC, alors que le fichier `alimentation-a-remettre.txt` est propre à un compte.

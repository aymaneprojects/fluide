# Mémoire de Sacha

Ce qui servira la prochaine fois : faits vérifiés, pièges, points ouverts. Court, daté, sans donnée personnelle.

## 24 décembre 2026 : 34 profils simulés dans le moteur

**Simulations, pas de vraies parties.** Elles montrent la logique du moteur, pas la fréquence des cas chez les joueurs.

- **Vérifié :** les cas simples sont justes (carte à fond, cœur à fond, limite à 60, alt-tab de moins de 500 ms de reprise).
- **Défaut :** 5 blocages de 0,4 à 1,5 s en 60 s donnent « Tout va bien », confiance élevée.
- **Défaut :** 12 s de menu à 600 FPS faussent la moyenne et la médiane des images. 12 s de chargement font passer une carte à fond sous 95 % de moyenne.
- **Défaut :** une limite à 72, 90 ou 120 FPS n'est pas reconnue (hors fréquence de l'écran). Un cœur à 98 % à 60 FPS réguliers passe pour une limite.
- **Défaut :** « Rien n'est saturé » s'affiche avec une carte à 94 %.
- **Défaut :** sans aucun changement, la comparaison dit « mieux » dans environ 10 à 14 % des cas entre 10 et 20 saccades par minute.
- **Piège :** au-delà de 1 % d'images en saccade, le 1 % bas saute d'un coup. Il ne compte alors pas comme une preuve séparée des saccades.
- **Ouvert, vraies parties nécessaires :** cœur le plus chargé quand Windows déplace le jeu entre les cœurs, seuils mémoire, saccades de moins de 25 ms, bruit entre deux tests identiques.

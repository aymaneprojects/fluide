# Mémoire de Lina

Ce qui servira la prochaine fois : faits vérifiés, pièges, points ouverts. Court, daté, sans donnée personnelle.

## 24/12/2026 : revue des 12 captures (0.3.0)

**Vérifié**

- Couples texte et fond de `Theme.xaml` : tous au-dessus de 4,5:1, sauf Cobalt (3,1 à 3,9). Cobalt sert aux dégradés, jamais au texte.
- Texte Galet sur l'endroit le plus clair du décor : 5,6:1. Brume au même endroit : 1,0:1, les lignes de séparation y disparaissent.
- Bouton principal éteint par l'opacité à 0,4 : 2,9:1. Préférer un fond Ardoise claire et un texte Galet : 7,5:1.
- Aucun texte sous 14 px.

**Calculé, pas encore vu à l'écran**

- À 900 px de large, une tuile laisse 85 px au texte et une carte de l'onglet AUTO 355 px pour l'icône, le titre et l'interrupteur. C'est trop peu pour « mémoire vidéo » avec le ▲ et pour « OUVRIR AVEC WINDOWS ».

**Pièges**

- Les captures font 1028 px de large (échelle 150 %), pas 900 : elles ne montrent pas les textes coupés.
- Un `StackPanel` horizontal ne fait jamais passer un titre à la ligne : il le coupe.

**Points ouverts**

- Demander des captures en 900 x 680.
- « En direct » sans jeu : grand vide au milieu. Ne pas y dessiner de fausses mesures.
- « Ctrl + Alt + T » se coupe en deux lignes dans le guide.
- Propositions de cette revue transmises, pas encore appliquées.

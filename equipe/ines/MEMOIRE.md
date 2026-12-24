# Mémoire de Inès

Ce qui servira la prochaine fois : faits vérifiés, pièges, points ouverts. Court, daté, sans donnée personnelle.

## 2026-12-24 : tests de robustesse du cœur

- `app/tests/Fluide.Core.Tests/Robustesse.cs` : 25 tests. 15 passent, 10 sont en pause (`Skip = "défaut : ..."`) car ils montrent un vrai défaut du cœur.
- Quand un défaut est corrigé : enlever le `Skip` du test, puis tout relancer.
- Ce qui tient bon : lecture des mises à jour, réglages de la 0.2.0, dates extrêmes, Windows en turc, horloge qui recule, 2000 PC au hasard.
- Points faibles trouvés : champs nuls dans les fichiers JSON, NaN et infini dans les mesures, `Automate.Reprendre`.
- Piège : Newtonsoft met `null` dans un champ déclaré non nul. Le compilateur ne prévient pas.
- Piège : compiler dans une copie de `app/`, car d'autres travaillent dans le même dossier.
- Pas testé ici : l'interface, et tout ce qui demande un vrai Windows.

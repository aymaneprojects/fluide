# Mémoire de Nora

Ce qui servira la prochaine fois : faits vérifiés, pièges, points ouverts. Court, daté, sans donnée personnelle.

## 24/12/2026 : première revue (0.3.0, code non commité)

**Vérifié dans le code**
- Les données sont dans `%LOCALAPPDATA%\Fluide`, même quand Fluide est administrateur. Aucune protection contre les jonctions : téléchargement, journal, réglages, `alimentation-a-remettre.txt`.
- Le verrou sur l'installateur protège le fichier, pas le chemin. Et si Fluide est déjà administrateur, l'installateur s'ouvre sans nouvelle question de Windows.
- L'empreinte et l'installateur viennent du même endroit (GitHub) : cela détecte un fichier abîmé, pas un compte GitHub volé.
- NSIS `RMDir /r` ne vérifie pas les jonctions (lu dans `Source/exehead/util.c`, branche master, le 24/12/2026).
- Avec l'accord d'un autre compte, `HKCU` et `$LOCALAPPDATA` sont ceux de cet autre compte.

**Contrôlé, correct :** lecture de la réponse GitHub (`MiseAJour.Lire`), suppression d'un test par Guid, événement nommé.

**À essayer sur un vrai Windows :** échange d'une jonction `maj` pendant la vérification ; fichier de plan vide après une coupure ; désinstallation depuis un compte sans droits.

**Piège :** un même compte avec UAC n'est pas une vraie frontière pour Microsoft. Le cas grave est le joueur sans droits, avec l'accord d'un autre compte.

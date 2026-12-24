# Mémoire de Yanis

Ce qui servira la prochaine fois : faits vérifiés, pièges, points ouverts. Court, daté, sans donnée personnelle.

## 24 décembre 2026

- `windows.yml` essaie aussi les automatisations et la valeur `Run\Fluide` à la désinstallation. Relu et simulé sous Linux avec de fausses commandes, **pas encore passé sur Windows**.
- `publier.yml` : à la main, depuis `main`, version à retaper. Il repasse par tous les essais, puis met l'installateur essayé dans une Release **brouillon**. Aymane clique lui-même sur « Publish release ». Le bouton n'apparaît que si le fichier est sur `main`.
- Une Release cochée « pre-release » n'est pas vue par la mise à jour de Fluide.
- Pièges PowerShell : comparer `MainWindowHandle` avec `-eq 0`, jamais avec `-not`. Une commande native qui finit en erreur en dernière ligne fait échouer l'étape.
- Vérifier sans Windows : `actionlint`, et PowerShell installé par `dotnet tool`.
- Ouvert : la machine d'essai a-t-elle les plans Économie et Performances ? L'étape affiche `powercfg /list`.

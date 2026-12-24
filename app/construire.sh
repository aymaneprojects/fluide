#!/usr/bin/env bash
# Construit l'installateur Windows, depuis Linux ou depuis Git Bash.
# Il faut le SDK .NET 10, et NSIS (makensis).
set -euo pipefail
cd "$(dirname "$0")"
version=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props)
rm -rf sortie src/Fluide.App/bin/Release
mkdir -p sortie/Fluide
dotnet build src/Fluide.App -c Release --nologo -v quiet
src=src/Fluide.App/bin/Release/net48
# Les DLL natives de TraceEvent servent à lire des fichiers de trace : Fluide n'en a pas besoin.
for f in "$src"/*.dll; do
  case "$(basename "$f")" in Dia2Lib.dll|TraceReloggerLib.dll) ;; *) cp "$f" sortie/Fluide/ ;; esac
done
cp "$src/Fluide.exe" "$src/Fluide.exe.config" "$src/regles.json" LICENCES-TIERCES.txt sortie/Fluide/
(cd sortie/Fluide && for f in *; do printf 'Delete "$INSTDIR\\%s"\n' "$f"; done) > sortie/liste.nsh
# Chemins relatifs au script NSIS : ils marchent sous Linux comme sous Windows.
(cd installateur && makensis -V2 -INPUTCHARSET UTF8 -DVERSION="$version" '-DSOURCE=..\sortie\Fluide' '-DLISTE=..\sortie\liste.nsh' "-DSORTIE=..\\sortie\\Fluide-Installation-$version.exe" fluide.nsi)
(cd sortie && sha256sum "Fluide-Installation-$version.exe" | tee "Fluide-Installation-$version.exe.sha256")

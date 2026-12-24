; Installateur de Fluide. Construit par app/construire.sh
Unicode true
SetCompressor /SOLID lzma
!include "MUI2.nsh"
!include "x64.nsh"
!include "FileFunc.nsh"

!ifndef VERSION
  !error "Passe -DVERSION=x.y.z"
!endif
!define CLE "Software\Microsoft\Windows\CurrentVersion\Uninstall\Fluide"

Name "Fluide"
OutFile "${SORTIE}"
InstallDir "$PROGRAMFILES64\Fluide"
RequestExecutionLevel admin
BrandingText "Fluide ${VERSION}"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1036 "ProductName" "Fluide"
VIAddVersionKey /LANG=1036 "FileDescription" "Installation de Fluide"
VIAddVersionKey /LANG=1036 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1036 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=1036 "LegalCopyright" "Fluide"

!define MUI_ICON "..\src\Fluide.App\Assets\fluide.ico"
!define MUI_UNICON "..\src\Fluide.App\Assets\fluide.ico"
!define MUI_WELCOMEFINISHPAGE_BITMAP "bandeau.bmp"
!define MUI_ABORTWARNING
!define MUI_WELCOMEPAGE_TITLE "Installer Fluide"
!define MUI_WELCOMEPAGE_TEXT "Joue une minute. On te dit ce qui coince.$\r$\n$\r$\nFluide ne touche pas à tes jeux, ne change rien sans ton accord, et tes tests restent sur ton PC.$\r$\n$\r$\nC'est une version d'essai : elle n'a pas encore été testée avec tous les anti-triches.$\r$\n$\r$\nClique sur Installer pour continuer."
!define MUI_FINISHPAGE_TITLE "Fluide est installé"
!define MUI_FINISHPAGE_TEXT "Ouvre Fluide, lance ton jeu, puis fais un test de 60 secondes."
!define MUI_FINISHPAGE_RUN
!define MUI_FINISHPAGE_RUN_TEXT "Ouvrir Fluide"
!define MUI_FINISHPAGE_RUN_FUNCTION Ouvrir
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "French"

; Par l'explorateur : Fluide démarre avec les droits normaux, pas ceux de l'installateur.
Function Ouvrir
  Exec '"$WINDIR\explorer.exe" "$INSTDIR\Fluide.exe"'
FunctionEnd

; Fluide.exe ne s'ouvre en écriture que s'il ne tourne pas. On laisse 5 s à une fermeture en cours.
!macro AttendreFermeture un
Function ${un}AttendreFermeture
  encore:
  StrCpy $1 0
  essai:
  IfFileExists "$INSTDIR\Fluide.exe" 0 fini
  ClearErrors
  FileOpen $0 "$INSTDIR\Fluide.exe" a
  IfErrors 0 libre
  IntOp $1 $1 + 1
  Sleep 500
  IntCmp $1 10 0 essai
  IfSilent 0 +3
    SetErrorLevel 2
    Abort
  MessageBox MB_RETRYCANCEL|MB_ICONINFORMATION "Fluide est ouvert. Ferme-le, puis clique sur Réessayer." IDRETRY encore
  Abort
  libre:
  FileClose $0
  fini:
FunctionEnd
!macroend
!insertmacro AttendreFermeture ""
!insertmacro AttendreFermeture "un."

Function .onInit
  ${IfNot} ${RunningX64}
    MessageBox MB_OK|MB_ICONSTOP "Fluide a besoin d'un Windows 64 bits." /SD IDOK
    Abort
  ${EndIf}
  SetRegView 64
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "Fluide a besoin de .NET Framework 4.8. Il est déjà présent dans Windows 11 et Windows 10 à jour : lance Windows Update, puis réessaie." /SD IDOK
    Abort
  ${EndIf}
FunctionEnd

Function un.onInit
  SetRegView 64
FunctionEnd

Section "Fluide"
  Call AttendreFermeture
  SetShellVarContext all
  SetOutPath "$INSTDIR"
  File /r "${SOURCE}\*.*"
  WriteUninstaller "$INSTDIR\Desinstaller.exe"
  CreateShortCut "$SMPROGRAMS\Fluide.lnk" "$INSTDIR\Fluide.exe"
  CreateShortCut "$DESKTOP\Fluide.lnk" "$INSTDIR\Fluide.exe"
  WriteRegStr HKLM "${CLE}" "DisplayName" "Fluide"
  WriteRegStr HKLM "${CLE}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKLM "${CLE}" "Publisher" "Fluide"
  WriteRegStr HKLM "${CLE}" "DisplayIcon" "$INSTDIR\Fluide.exe"
  WriteRegStr HKLM "${CLE}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKLM "${CLE}" "UninstallString" '"$INSTDIR\Desinstaller.exe"'
  WriteRegStr HKLM "${CLE}" "QuietUninstallString" '"$INSTDIR\Desinstaller.exe" /S'
  WriteRegDWORD HKLM "${CLE}" "NoModify" 1
  WriteRegDWORD HKLM "${CLE}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  WriteRegDWORD HKLM "${CLE}" "EstimatedSize" $0
SectionEnd

Section "Uninstall"
  Call un.AttendreFermeture
  SetShellVarContext all
  ; Après un plantage, Fluide est le seul à savoir remettre le mode d'alimentation.
  ExecWait '"$INSTDIR\Fluide.exe" --remettre'
  Delete "$SMPROGRAMS\Fluide.lnk"
  Delete "$DESKTOP\Fluide.lnk"
  ; Seulement nos fichiers, listés à la construction : jamais un effacement de dossier entier.
  !include "${LISTE}"
  Delete "$INSTDIR\maj\Fluide-Installation-*.exe"
  RMDir "$INSTDIR\maj"
  Delete "$INSTDIR\Desinstaller.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKLM "${CLE}"
  SetShellVarContext current
  DeleteRegValue HKCU "Software\Microsoft\Windows\CurrentVersion\Run" "Fluide"
  DeleteRegKey HKCU "Software\Fluide"
  MessageBox MB_YESNO|MB_ICONQUESTION|MB_DEFBUTTON2 "Supprimer aussi tes tests enregistrés ?" /SD IDNO IDNO garder
    ; Seulement nos fichiers, et jamais à travers un lien vers un autre dossier.
    StrCpy $2 "$LOCALAPPDATA\Fluide"
    ${GetFileAttributes} "$2" "REPARSE_POINT" $0
    StrCmp $0 1 garder
    ${GetFileAttributes} "$2\tests" "REPARSE_POINT" $0
    StrCmp $0 1 +4
      Delete "$2\tests\*.json"
      Delete "$2\tests\*.tmp"
      RMDir "$2\tests"
    ${GetFileAttributes} "$2\maj" "REPARSE_POINT" $0
    StrCmp $0 1 +3
      Delete "$2\maj\Fluide-Installation-*.exe"
      RMDir "$2\maj"
    Delete "$2\reglages.json"
    Delete "$2\reglages.json.tmp"
    Delete "$2\erreurs.log"
    RMDir "$2"
  garder:
SectionEnd

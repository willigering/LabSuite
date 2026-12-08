; DEV Suite – Installer (NSIS 3, Modern UI 2, Deutsch)
; Technischer Name, Ordner und Registry-Schlüssel bleiben LabSuite, damit Updates die bestehende Installation treffen.
; Bauen: makensis -DVERSION=0.2.6 -DSRC=<Ordner> -DOUT=<Ziel.exe> installer/LabSuite.nsi
; Installation pro Benutzer ohne Adminrechte nach %LOCALAPPDATA%\Programs\LabSuite.
; %AppData%\LabSuite und die Lernstände der Labs bleiben erhalten.

Unicode true
ManifestDPIAware true
SetCompressor /SOLID lzma
RequestExecutionLevel user

!ifndef VERSION
  !define VERSION "0.2.6"
!endif
!ifndef SRC
  !define SRC "..\publish"
!endif
!ifndef OUT
  !define OUT "LabSuite-Setup.exe"
!endif

!define APPNAME    "DEV Suite"
!define APPNAMEKURZ "LabSuite"
!define FIRMA      "Gering Digital"
!define AUTOR      "Willi Gering"
!define EXE        "LabSuite.exe"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\LabSuite"
!define APP_KEY    "Software\Gering Digital\LabSuite"
!define WEB        "https://geringdigital.de/labsuite/"

!include "MUI2.nsh"
!include "LogicLib.nsh"
!include "FileFunc.nsh"
!include "x64.nsh"

Name "${APPNAME} ${VERSION}"
Caption "${APPNAME} ${VERSION} – Setup"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\LabSuite"
InstallDirRegKey HKCU "${APP_KEY}" "InstallDir"
BrandingText "${APPNAME} ${VERSION} · ${FIRMA}"
ShowInstDetails nevershow
ShowUninstDetails nevershow

VIProductVersion "${VERSION}.0"
VIFileVersion "${VERSION}.0"
VIAddVersionKey /LANG=1031 "ProductName" "${APPNAME}"
VIAddVersionKey /LANG=1031 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=1031 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1031 "FileDescription" "${APPNAME} ${VERSION} Setup"
VIAddVersionKey /LANG=1031 "CompanyName" "${FIRMA}"
VIAddVersionKey /LANG=1031 "LegalCopyright" "Copyright (c) 2026 ${AUTOR}, ${FIRMA}"
VIAddVersionKey /LANG=1031 "Comments" "Installiert die DEV Suite für den aktuellen Benutzer (ohne Adminrechte)."

!define MUI_ICON   "${SRC}\app.ico"
!define MUI_UNICON "${SRC}\app.ico"
!define MUI_ABORTWARNING
!define MUI_ABORTWARNING_TEXT "Möchtest du die Installation der DEV Suite wirklich abbrechen?"

!define MUI_WELCOMEPAGE_TITLE "DEV Suite ${VERSION}"
!define MUI_WELCOMEPAGE_TEXT "Die DEV Suite installiert, öffnet und aktualisiert die IT-Lernprogramme von ${FIRMA}.$\r$\n$\r$\nDie Installation läuft nur für dein Benutzerkonto und braucht keine Administratorrechte. Eine vorhandene Installation wird aktualisiert. Lernstände bleiben erhalten.$\r$\n$\r$\nKlicke auf „Weiter“, um fortzufahren."
!insertmacro MUI_PAGE_WELCOME
!define MUI_LICENSEPAGE_TEXT_TOP "Die DEV Suite steht unter der MIT-Lizenz:"
!define MUI_LICENSEPAGE_TEXT_BOTTOM "Klicke auf „Annehmen“, um fortzufahren."
!insertmacro MUI_PAGE_LICENSE "${SRC}\LICENSE-crlf.txt"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!define MUI_FINISHPAGE_TITLE "Die DEV Suite ist bereit"
!define MUI_FINISHPAGE_TEXT "Die DEV Suite ${VERSION} wurde installiert.$\r$\n$\r$\nEinstellungen liegen unter %AppData%\LabSuite. Die Lernstände der Lernprogramme bleiben bei Updates erhalten."
!define MUI_FINISHPAGE_RUN "$INSTDIR\${EXE}"
!define MUI_FINISHPAGE_RUN_TEXT "DEV Suite starten"
!define MUI_FINISHPAGE_SHOWREADME "$INSTDIR\LIESMICH.txt"
!define MUI_FINISHPAGE_SHOWREADME_TEXT "LIESMICH anzeigen"
!define MUI_FINISHPAGE_SHOWREADME_NOTCHECKED
!insertmacro MUI_PAGE_FINISH

!define MUI_UNCONFIRMPAGE_TEXT_TOP "Die DEV Suite wird entfernt.$\r$\n$\r$\nEinstellungen (%AppData%\LabSuite) und die Lernstände der Lernprogramme bleiben erhalten."
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES

!insertmacro MUI_LANGUAGE "German"

!macro UpdateLog zeile
  ClearErrors
  FileOpen $2 "$TEMP\LabSuite-update.log" a
  ${IfNot} ${Errors}
    FileWrite $2 "${zeile}$\r$\n"
    FileClose $2
  ${EndIf}
!macroend

; RELAUNCH 1: stilles Setup öffnet die vorhandene EXE wieder, wenn sie gesperrt bleibt.
; /S würde die Meldung sonst sofort mit Abbrechen beantworten und die Suite bliebe zu.
!macro WarteBisGeschlossen UN RELAUNCH
Function ${UN}WarteBisGeschlossen
  ${IfNot} ${FileExists} "$INSTDIR\${EXE}"
    Return
  ${EndIf}
  StrCpy $1 0
  nochmal:
  ClearErrors
  FileOpen $0 "$INSTDIR\${EXE}" a
  ${IfNot} ${Errors}
    FileClose $0
    Return
  ${EndIf}
  IntOp $1 $1 + 1
  ${If} $1 <= 45
    Sleep 1000
    Goto nochmal
  ${EndIf}
  ${If} ${Silent}
    !insertmacro UpdateLog "LabSuite.exe blieb gesperrt"
    !if ${RELAUNCH} == 1
      Exec '"$INSTDIR\${EXE}"'
    !endif
    Abort
  ${EndIf}
  MessageBox MB_RETRYCANCEL|MB_ICONEXCLAMATION "Die DEV Suite läuft noch.$\r$\n$\r$\nBitte schließe sie und klicke dann auf „Wiederholen“." /SD IDCANCEL IDRETRY zurueck
  Abort
  zurueck:
  StrCpy $1 0
  Goto nochmal
FunctionEnd
!macroend
!insertmacro WarteBisGeschlossen "" 1
!insertmacro WarteBisGeschlossen "un." 0

Section "DEV Suite" SecApp
  SectionIn RO
  SetOutPath "$INSTDIR"
  Call WarteBisGeschlossen
  Delete "$INSTDIR\${EXE}.old"
  File "${SRC}\${EXE}"
  File "${SRC}\LIESMICH.txt"
  File "${SRC}\LICENSE"
  File "${SRC}\THIRD-PARTY-NOTICES.txt"
  WriteUninstaller "$INSTDIR\Uninstall.exe"

  Delete "$SMPROGRAMS\Gering Digital Lab Suite.lnk"
  Delete "$DESKTOP\Gering Digital Lab Suite.lnk"
  CreateShortcut "$SMPROGRAMS\DEV Suite.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "DEV Suite"
  CreateShortcut "$DESKTOP\DEV Suite.lnk" "$INSTDIR\${EXE}" "" "$INSTDIR\${EXE}" 0 SW_SHOWNORMAL "" "DEV Suite"

  WriteRegStr HKCU "${APP_KEY}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "${APPNAME}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "${FIRMA}"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\${EXE},0"
  WriteRegStr HKCU "${UNINST_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINST_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegStr HKCU "${UNINST_KEY}" "URLInfoAbout" "${WEB}"
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
  ${GetSize} "$INSTDIR" "/S=0K" $0 $1 $2
  IntFmt $0 "0x%08X" $0
  WriteRegDWORD HKCU "${UNINST_KEY}" "EstimatedSize" "$0"
  ; Die Abschlussseite mit „DEV Suite starten“ gibt es bei /S nicht.
  ${If} ${Silent}
    !insertmacro UpdateLog "Stille Installation beendet, starte LabSuite.exe"
    Exec '"$INSTDIR\${EXE}"'
  ${EndIf}
SectionEnd

Section "Uninstall"
  Call un.WarteBisGeschlossen
  Delete "$INSTDIR\${EXE}"
  Delete "$INSTDIR\${EXE}.old"
  Delete "$INSTDIR\LIESMICH.txt"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\THIRD-PARTY-NOTICES.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\Gering Digital Lab Suite.lnk"
  Delete "$DESKTOP\Gering Digital Lab Suite.lnk"
  Delete "$SMPROGRAMS\DEV Suite.lnk"
  Delete "$DESKTOP\DEV Suite.lnk"
  DeleteRegKey HKCU "${UNINST_KEY}"
  DeleteRegKey HKCU "${APP_KEY}"
  DeleteRegKey /ifempty HKCU "Software\Gering Digital"
  ; %AppData%\LabSuite und die Lernstände der Labs bleiben absichtlich erhalten.
SectionEnd

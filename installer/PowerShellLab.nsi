Unicode true
ManifestDPIAware true
RequestExecutionLevel user
SetCompressor zlib
!include "MUI2.nsh"
!include "LogicLib.nsh"
!ifndef VERSION
  !define VERSION "0.3.7"
!endif
!define APP_KEY "Software\Gering Digital\PowerShellLab"
!define UNINST_KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\PowerShellLab"
Name "PowerShellLab ${VERSION}"
OutFile "${OUT}"
InstallDir "$LOCALAPPDATA\Programs\PowerShellLab"
InstallDirRegKey HKCU "${APP_KEY}" "InstallDir"
BrandingText "PowerShellLab · Gering Digital"
VIProductVersion "${VERSION}.0"
VIAddVersionKey /LANG=1031 "ProductName" "PowerShellLab"
VIAddVersionKey /LANG=1031 "ProductVersion" "${VERSION}"
VIAddVersionKey /LANG=1031 "FileVersion" "${VERSION}"
VIAddVersionKey /LANG=1031 "CompanyName" "Gering Digital"
VIAddVersionKey /LANG=1031 "FileDescription" "PowerShellLab Setup"
VIAddVersionKey /LANG=1031 "LegalCopyright" "Copyright (c) 2026 Gering Digital"
!define MUI_ICON "${SRC}\powershelllab.ico"
!define MUI_UNICON "${SRC}\powershelllab.ico"
!define MUI_ABORTWARNING
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_LICENSE "${SRC}\LICENSE"
!insertmacro MUI_PAGE_DIRECTORY
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "German"

!macro WaitForClose PREFIX
Function ${PREFIX}WaitForClose
  ${If} ${FileExists} "$INSTDIR\PowerShellLab.exe"
    ClearErrors
    FileOpen $0 "$INSTDIR\PowerShellLab.exe" a
    ${If} ${Errors}
      MessageBox MB_OK|MB_ICONEXCLAMATION "Bitte schließe PowerShellLab und starte das Setup erneut." /SD IDOK
      SetErrorLevel 1
      Abort
    ${EndIf}
    FileClose $0
  ${EndIf}
FunctionEnd
!macroend
!insertmacro WaitForClose ""
!insertmacro WaitForClose "un."

Section "PowerShellLab"
  SetOutPath "$INSTDIR"
  Call WaitForClose
  ClearErrors
  File "${SRC}\PowerShellLab.exe"
  File "${SRC}\LICENSE"
  File "${SRC}\LICENSE-AvalonEdit.txt"
  File "${SRC}\PowerShellLab-LIESMICH.txt"
  ${If} ${Errors}
    SetErrorLevel 1
    Abort
  ${EndIf}
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortcut "$SMPROGRAMS\PowerShellLab.lnk" "$INSTDIR\PowerShellLab.exe"
  WriteRegStr HKCU "${APP_KEY}" "InstallDir" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayName" "PowerShellLab"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayVersion" "${VERSION}"
  WriteRegStr HKCU "${UNINST_KEY}" "Publisher" "Gering Digital"
  WriteRegStr HKCU "${UNINST_KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${UNINST_KEY}" "DisplayIcon" "$INSTDIR\PowerShellLab.exe,0"
  WriteRegStr HKCU "${UNINST_KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${UNINST_KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${UNINST_KEY}" "NoRepair" 1
SectionEnd
Section "Uninstall"
  Call un.WaitForClose
  Delete "$INSTDIR\PowerShellLab.exe"
  Delete "$INSTDIR\LICENSE"
  Delete "$INSTDIR\LICENSE-AvalonEdit.txt"
  Delete "$INSTDIR\PowerShellLab-LIESMICH.txt"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  Delete "$SMPROGRAMS\PowerShellLab.lnk"
  DeleteRegKey HKCU "${APP_KEY}"
  DeleteRegKey HKCU "${UNINST_KEY}"
SectionEnd


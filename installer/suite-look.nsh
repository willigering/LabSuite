; Suite-Look für NSIS (Modern UI 2): dunkler Grund #09090F, violetter Akzent #C084FC, Gering-Digital-Logo.
; Einbinden VOR den MUI_PAGE_*-Zeilen. Funktioniert nur mit dem Installer-Fenster selbst; /S zeigt weiterhin gar nichts.
; Seitenbilder liegen unter installer\bilder (erzeugt mit dem Skript im Arbeitsordner, siehe Versionshinweise).

!define SUITE_BG     "09090F"
!define SUITE_TEXT   "F4F4F6"
!define SUITE_LEISE  "A6A6B6"
!define SUITE_AKZENT "C084FC"

; Windows erwartet Farben als BGR. Violett #C084FC = 0x00FC84C0, Balkenschiene #24143C = 0x003C1424, Text #F4F4F6 = 0x00F6F4F4, Grund #09090F = 0x000F0909.
!define SUITE_BGR_AKZENT  0x00FC84C0
!define SUITE_BGR_SCHIENE 0x003C1424
!define SUITE_BGR_TEXT    0x00F6F4F4
!define SUITE_BGR_BG      0x000F0909

!define MUI_BGCOLOR   "${SUITE_BG}"
!define MUI_TEXTCOLOR "${SUITE_TEXT}"
!define MUI_HEADERIMAGE
!define MUI_HEADERIMAGE_RIGHT
!define MUI_HEADERIMAGE_BITMAP   "${__FILEDIR__}\bilder\suite-kopf.bmp"
!define MUI_WELCOMEFINISHPAGE_BITMAP   "${__FILEDIR__}\bilder\suite-seite.bmp"
!define MUI_UNWELCOMEFINISHPAGE_BITMAP "${__FILEDIR__}\bilder\suite-seite.bmp"
!define MUI_INSTFILESPAGE_COLORS "${SUITE_TEXT} ${SUITE_BG}"

; Dieselben Funktionen für Installer und Deinstaller (der Deinstaller braucht das Präfix "un.").
!macro SuiteLookFunktionen UN

; Äußeres Fenster (Fußleiste, Branding, Knöpfe) dunkel färben.
Function ${UN}SuiteAussen
  SetCtlColors $HWNDPARENT "" "${SUITE_BG}"
  GetDlgItem $R0 $HWNDPARENT 1028
  SetCtlColors $R0 "${SUITE_LEISE}" "${SUITE_BG}"
  GetDlgItem $R0 $HWNDPARENT 1256
  SetCtlColors $R0 "${SUITE_LEISE}" "${SUITE_BG}"
  ; die hellen Trennlinien (über den Knöpfen und über der Fußzeile) ausblenden
  GetDlgItem $R0 $HWNDPARENT 1035
  ShowWindow $R0 0
  GetDlgItem $R0 $HWNDPARENT 1036
  ShowWindow $R0 0
  GetDlgItem $R0 $HWNDPARENT 1045
  ShowWindow $R0 0
  ; Knöpfe: dunkles Windows-Design (ab Windows 10 1809; sonst bleibt das normale Aussehen, ohne Fehler)
  StrCpy $R1 1
  knoepfe:
    GetDlgItem $R2 $HWNDPARENT $R1
    ${If} $R2 <> 0
      System::Call 'uxtheme::SetWindowTheme(p $R2, w "DarkMode_Explorer", p 0)'
    ${EndIf}
    IntOp $R1 $R1 + 1
  ${If} $R1 < 4
    Goto knoepfe
  ${EndIf}
  System::Call 'user32::InvalidateRect(p $HWNDPARENT, p 0, i 1)'
FunctionEnd

; Innenseite (Lizenz, Ordnerwahl, Installation) dunkel färben: Dialog und alle Steuerelemente.
Function ${UN}SuiteDunkel
  Call ${UN}SuiteAussen
  FindWindow $R0 "#32770" "" $HWNDPARENT
  SetCtlColors $R0 "${SUITE_TEXT}" "${SUITE_BG}"
  StrCpy $R1 1000
  schleife:
    GetDlgItem $R2 $R0 $R1
    ${If} $R2 <> 0
      SetCtlColors $R2 "${SUITE_TEXT}" "${SUITE_BG}"
      ; Durchsuchen-Knopf und ähnliches ebenfalls dunkel
      System::Call 'uxtheme::SetWindowTheme(p $R2, w "DarkMode_Explorer", p 0)'
    ${EndIf}
    IntOp $R1 $R1 + 1
  ${If} $R1 < 1060
    Goto schleife
  ${EndIf}
  ; Fortschrittsbalken: violett auf dunkler Schiene, glatt, ohne Windows-Blau
  GetDlgItem $R2 $R0 1004
  ${If} $R2 <> 0
    System::Call 'uxtheme::SetWindowTheme(p $R2, w "", w "")'
    System::Call 'user32::GetWindowLong(p $R2, i -16) i .r3'
    IntOp $3 $3 | 1
    System::Call 'user32::SetWindowLong(p $R2, i -16, i r3)'
    SendMessage $R2 0x0409 0 ${SUITE_BGR_AKZENT}
    SendMessage $R2 0x2001 0 ${SUITE_BGR_SCHIENE}
  ${EndIf}
  ; Lizenztext: heller Text auf dunklem Grund
  GetDlgItem $R2 $R0 1000
  ${If} $R2 <> 0
    System::Call 'user32::GetClassName(p $R2, t .r3, i 64)'
    ${If} $3 == "RichEdit20A"
    ${OrIf} $3 == "RichEdit20W"
      SendMessage $R2 0x0443 0 ${SUITE_BGR_BG}
      System::Call '*(i 60, i 0x40000000, i 0, i 0, i 0, i ${SUITE_BGR_TEXT}, &i1 0, &i1 0, &t32 "") p .r4'
      SendMessage $R2 0x0444 4 $4
      System::Free $4
    ${EndIf}
  ${EndIf}
  System::Call 'user32::InvalidateRect(p $R0, p 0, i 1)'
FunctionEnd

!macroend
!insertmacro SuiteLookFunktionen ""
!insertmacro SuiteLookFunktionen "un."

; ---------------------------------------------------------------------------------------------
; Eigener Fortschrittsbalken nur für den Installer.
; Der eingebaute NSIS-Balken zählt Anweisungen, nicht Bytes: Er bleibt links stehen und springt erst am Ende nach rechts.
; Darum wird er ausgeblendet und durch einen eigenen Balken ersetzt (violett auf dunkler Schiene), der nur echte Schritte zeigt:
;   Schritt 1 prüfen -> 3 %, Schritt 2 kopieren -> 8 %, danach gleitet er sichtbar bis 85 %,
;   Schritt 3 Einträge anlegen -> bis 92 %, Fertig -> 100 %.
; Die Füllung läuft in kleinen Schritten (kein Sprung). Es werden keine erfundenen Prozentzahlen angezeigt.
; ---------------------------------------------------------------------------------------------
Var SuiteFuellung
Var SuiteBalkenX
Var SuiteBalkenY
Var SuiteBalkenB
Var SuiteBalkenH
Var SuiteBalkenAkt

Function SuiteBalkenAnlegen
  StrCpy $SuiteFuellung 0
  StrCpy $SuiteBalkenAkt 0
  ${If} ${Silent}
    Return
  ${EndIf}
  FindWindow $R0 "#32770" "" $HWNDPARENT
  GetDlgItem $R1 $R0 1004
  ${If} $R1 = 0
    Return
  ${EndIf}
  System::Call '*(i 0, i 0, i 0, i 0) p .r9'
  System::Call 'user32::GetWindowRect(p $R1, p r9)'
  System::Call 'user32::MapWindowPoints(p 0, p $R0, p r9, i 2)'
  System::Call '*$9(i .r2, i .r3, i .r4, i .r5)'
  System::Free $9
  StrCpy $SuiteBalkenX $2
  StrCpy $SuiteBalkenY $3
  IntOp $SuiteBalkenB $4 - $2
  IntOp $SuiteBalkenH $5 - $3
  ; Die Höhe des eingebauten Balkens (ca. 15 px) ist für die Suite zu dick: schlanker.
  IntOp $SuiteBalkenH $SuiteBalkenH / 2
  IntOp $SuiteBalkenH $SuiteBalkenH + 2
  System::Call 'user32::CreateWindowEx(i 0, t "msctls_progress32", t "", i 0x50000001, i $SuiteBalkenX, i $SuiteBalkenY, i $SuiteBalkenB, i $SuiteBalkenH, p $R0, p 28673, p 0, p 0) p .r6'
  ${If} $6 = 0
    Return
  ${EndIf}
  StrCpy $SuiteFuellung $6
  ShowWindow $R1 0
  ; Windows-Design für diesen Balken abschalten, damit die Farben gelten: violett auf dunkler Schiene.
  System::Call 'uxtheme::SetWindowTheme(p $SuiteFuellung, w "", w "")'
  SendMessage $SuiteFuellung 0x0406 0 100
  SendMessage $SuiteFuellung 0x0409 0 ${SUITE_BGR_AKZENT}
  SendMessage $SuiteFuellung 0x2001 0 ${SUITE_BGR_SCHIENE}
  SendMessage $SuiteFuellung 0x0402 0 0
FunctionEnd

; Füllung auf den Zielwert (0..100) gleiten lassen. Wert vorher mit Push auf den Stapel legen.
Function SuiteBalkenPos
  Exch $0
  Push $1
  ${If} $SuiteFuellung <> 0
    ${DoWhile} $SuiteBalkenAkt < $0
      IntOp $SuiteBalkenAkt $SuiteBalkenAkt + 1
      SendMessage $SuiteFuellung 0x0402 $SuiteBalkenAkt 0
      Sleep 6
    ${Loop}
  ${EndIf}
  Pop $1
  Pop $0
FunctionEnd

!macro SuiteBalken WERT
  Push ${WERT}
  Call SuiteBalkenPos
!macroend

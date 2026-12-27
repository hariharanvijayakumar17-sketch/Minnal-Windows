Unicode true
!include "MUI2.nsh"
!include "LogicLib.nsh"
!define PRODUCT "Minnal"
!define KEY "Software\Microsoft\Windows\CurrentVersion\Uninstall\Minnal"
!define MUI_ICON "..\assets\Minnal.ico"
!define MUI_UNICON "..\assets\Minnal.ico"
!define MUI_ABORTWARNING
!define MUI_FINISHPAGE_RUN "$INSTDIR\Minnal.exe"
!define MUI_FINISHPAGE_RUN_TEXT "Start Minnal"
Name "Minnal 0.4.0"
OutFile "..\Minnal-Setup-0.4.0.exe"
InstallDir "$LOCALAPPDATA\Programs\Minnal"
RequestExecutionLevel user
SetCompressor /SOLID lzma
VIProductVersion 0.4.0.0
VIAddVersionKey "ProductName" "Minnal"
VIAddVersionKey "FileVersion" "0.4.0.0"
VIAddVersionKey "FileDescription" "Minnal desktop assistant installer"
VIAddVersionKey "LegalCopyright" "Minnal contributors"
!insertmacro MUI_PAGE_WELCOME
!insertmacro MUI_PAGE_INSTFILES
!insertmacro MUI_PAGE_FINISH
!insertmacro MUI_UNPAGE_CONFIRM
!insertmacro MUI_UNPAGE_INSTFILES
!insertmacro MUI_LANGUAGE "English"

Function .onInit
  ReadRegDWORD $0 HKLM "SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full" "Release"
  ${If} $0 < 528040
    MessageBox MB_OK|MB_ICONSTOP "This version needs Microsoft .NET Framework 4.8. Install it from Microsoft and retry." /SD IDOK
    SetErrorLevel 2
    Abort
  ${EndIf}
FunctionEnd
Section "Install"
  SetShellVarContext current
  SetOutPath "$INSTDIR"
  SetOverwrite on
  File "..\Minnal.exe"
  File "..\README.md"
  WriteUninstaller "$INSTDIR\Uninstall.exe"
  CreateShortCut "$SMPROGRAMS\Minnal.lnk" "$INSTDIR\Minnal.exe"
  CreateShortCut "$DESKTOP\Minnal.lnk" "$INSTDIR\Minnal.exe"
  WriteRegStr HKCU "${KEY}" "DisplayName" "Minnal"
  WriteRegStr HKCU "${KEY}" "DisplayIcon" "$INSTDIR\Minnal.exe"
  WriteRegStr HKCU "${KEY}" "DisplayVersion" "0.4.0"
  WriteRegStr HKCU "${KEY}" "UninstallString" '"$INSTDIR\Uninstall.exe"'
  WriteRegStr HKCU "${KEY}" "QuietUninstallString" '"$INSTDIR\Uninstall.exe" /S'
  WriteRegStr HKCU "${KEY}" "InstallLocation" "$INSTDIR"
  WriteRegStr HKCU "${KEY}" "URLInfoAbout" "https://github.com/hariharanvijayakumar17-sketch/Minnal-Windows"
  WriteRegDWORD HKCU "${KEY}" "NoModify" 1
  WriteRegDWORD HKCU "${KEY}" "NoRepair" 1
SectionEnd
Section "Uninstall"
  SetShellVarContext current
  Delete "$INSTDIR\Minnal.exe"
  IfFileExists "$INSTDIR\Minnal.exe" 0 +3
  MessageBox MB_OK|MB_ICONSTOP "Close Minnal, then uninstall again." /SD IDOK
  Abort
  Delete "$INSTDIR\README.md"
  Delete "$SMPROGRAMS\Minnal.lnk"
  Delete "$DESKTOP\Minnal.lnk"
  Delete "$INSTDIR\Uninstall.exe"
  RMDir "$INSTDIR"
  DeleteRegKey HKCU "${KEY}"
  IfSilent keep
  IfFileExists "$LOCALAPPDATA\Minnal\preferences.dat" 0 keep
  MessageBox MB_YESNO|MB_DEFBUTTON2 "Remove saved settings and provider keys from this Windows profile?" IDNO keep
  Delete "$LOCALAPPDATA\Minnal\preferences.dat"
  RMDir "$LOCALAPPDATA\Minnal"
  keep:
SectionEnd

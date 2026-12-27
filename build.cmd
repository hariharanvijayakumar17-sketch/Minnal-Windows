@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%FX%\csc.exe" set "FX=%WINDIR%\Microsoft.NET\Framework\v4.0.30319"
if not exist "%FX%\csc.exe" (
  echo .NET Framework 4.8 with the desktop compiler is required.
  exit /b 1
)
set "FLAGS=/nologo /optimize+ /codepage:65001 /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Security.dll /r:System.Xml.dll /r:System.Net.Http.dll /r:System.Runtime.Serialization.dll"
set "REF=%FX%"
if exist "%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8\System.Speech.dll" set "REF=%ProgramFiles(x86)%\Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
set FLAGS=%FLAGS% /lib:"%REF%" /lib:"%FX%\WPF" /r:WindowsBase.dll /r:UIAutomationClient.dll /r:UIAutomationTypes.dll /r:System.Speech.dll
"%FX%\csc.exe" %FLAGS% /target:winexe /win32icon:assets\Minnal.ico /resource:assets\mark.png,mark.png /out:Minnal.exe src\*.cs || exit /b 1
"%FX%\csc.exe" %FLAGS% /main:Checks /target:exe /out:Checks.exe src\*.cs tests\Checks.cs || exit /b 1
Checks.exe || exit /b 1
if /i "%1"=="verify" (
  "%FX%\csc.exe" %FLAGS% /main:RealTasks /target:exe /out:RealTasks.exe src\*.cs tests\RealTasks.cs || exit /b 1
  "%FX%\csc.exe" %FLAGS% /main:AppChecks /target:exe /out:AppChecks.exe src\*.cs tests\AppChecks.cs || exit /b 1
  "%FX%\csc.exe" %FLAGS% /resource:assets\mark.png,mark.png /main:PanelChecks /target:exe /out:PanelChecks.exe src\*.cs tests\PanelChecks.cs || exit /b 1
  "%FX%\csc.exe" %FLAGS% /main:NativeChecks /target:exe /out:NativeChecks.exe src\*.cs tests\NativeChecks.cs || exit /b 1
)
if /i "%1"=="bench" (
  "%FX%\csc.exe" %FLAGS% /main:Bench /target:exe /out:Bench.exe src\*.cs tests\Bench.cs || exit /b 1
  Bench.exe || exit /b 1
)
exit /b 0

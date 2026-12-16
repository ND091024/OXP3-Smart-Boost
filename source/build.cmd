@echo off
setlocal
cd /d "%~dp0"
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "REFS=/r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll /r:Microsoft.CSharp.dll /r:System.IO.Compression.dll"
"%FX%\csc.exe" /nologo /target:winexe /win32manifest:..\setup\boost.manifest /win32icon:App.ico /platform:x64 /optimize+ /codepage:65001 /out:..\OXP3Boost.local.exe %REFS% *.cs
if errorlevel 1 exit /b 1
"%FX%\csc.exe" /nologo /target:exe /main:Checks /platform:x64 /optimize+ /codepage:65001 /out:..\Checks.local.exe %REFS% *.cs tests\Checks.cs
if errorlevel 1 exit /b 1
..\Checks.local.exe
if errorlevel 1 exit /b 1
"%FX%\csc.exe" /nologo /target:exe /main:BuildGate /platform:x64 /optimize+ /codepage:65001 /out:..\BuildGate.local.exe %REFS% *.cs tests\BuildGate.cs
if errorlevel 1 exit /b 1
..\BuildGate.local.exe
if errorlevel 1 exit /b 1

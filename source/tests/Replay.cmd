@echo off
setlocal
cd /d "%~dp0.."
set "FX=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%FX%\csc.exe" /nologo /target:exe /platform:x64 /optimize+ /codepage:65001 /r:System.Core.dll /out:tests\CpuReplay.exe CpuOnly.cs Thermal.cs tests\CpuReplay.cs
if errorlevel 1 exit /b 1
tests\CpuReplay.exe

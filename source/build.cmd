@echo off
setlocal
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:OXP3Boost.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll /r:Microsoft.CSharp.dll OXP3Boost.cs ConsoleBoostStore.cs LoginTask.cs Session.cs Smart.cs Telemetry.cs Diagnostics.cs Thermal.cs ThermalView.cs Load.cs Language.cs
exit /b %errorlevel%

@echo off
setlocal
cd /d "%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (echo .NET Framework 4.x compiler not found. & exit /b 1)
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /out:dist\KeepTeamsActive.exe /win32icon:src\app.ico /resource:src\app.ico,app.ico /win32manifest:src\app.manifest /reference:System.Windows.Forms.dll /reference:System.Drawing.dll src\KeepTeamsActive.cs src\Tests.cs

@echo off
setlocal
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /out:DuoCasques.exe DuoCasques.cs
if errorlevel 1 (
  echo Build failed. Check that the .NET Framework 4.x compiler is installed.
  exit /b 1
)
echo Built DuoCasques.exe

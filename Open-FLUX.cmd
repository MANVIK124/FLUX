@echo off
setlocal
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\MSBuild.exe" FLUX.csproj /nologo /v:q
if errorlevel 1 (
  echo Install the .NET Framework 4.8 Developer Pack. See README.md for details.
  pause
  exit /b 1
)
start "" "%~dp0bin\FLUX.exe"

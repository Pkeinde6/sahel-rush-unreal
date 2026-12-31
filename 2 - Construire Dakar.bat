@echo off
cd /d "%~dp0"
set "UE="
for /d %%d in ("C:\Program Files\Epic Games\UE_5.*" "D:\Epic Games\UE_5.*") do if exist "%%~d\Engine\Binaries\Win64\UnrealEditor.exe" set "UE=%%~d"
if not defined UE (
  echo Unreal n est pas installe. Fais d abord l etape 1 du GUIDE.
  pause
  exit /b 1
)
echo Unreal trouve : %UE%
start "" "%UE%\Engine\Binaries\Win64\UnrealEditor.exe" "%~dp0projet\SahelRush.uproject" -ExecutePythonScript="%~dp0projet\Content\Python\importer.py"

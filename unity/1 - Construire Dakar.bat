@echo off
rem Construit le quartier et le jeu sans ouvrir Unity, puis prend les photos.
cd /d "%~dp0"
set U=
for /f "delims=" %%i in ('dir /b /ad /o-n "%ProgramFiles%\Unity\Hub\Editor\6000*" 2^>nul') do if not defined U set "U=%ProgramFiles%\Unity\Hub\Editor\%%i\Editor\Unity.exe"
if not defined U echo Unity 6 est introuvable : l installer avec Unity Hub. & pause & exit /b 1
echo Construction avec %U%
"%U%" -batchmode -quit -projectPath "%CD%" -executeMethod SahelRush.Construire.Tout -logFile "%CD%\journal.txt"
if not exist resultat-unity.txt echo Unity n a pas demarre la construction : voir journal.txt & pause & exit /b 1
type resultat-unity.txt
findstr /c:"TERMINE" resultat-unity.txt >nul || (echo La construction s est arretee : envoyer resultat-unity.txt et journal.txt & pause & exit /b 1)
call "2 - Prendre les photos.bat"

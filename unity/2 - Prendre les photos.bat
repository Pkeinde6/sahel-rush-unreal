@echo off
cd /d "%~dp0"
if not exist jeu\SahelRush.exe echo Lancer d abord "1 - Construire Dakar.bat" & pause & exit /b 1
start "" /wait jeu\SahelRush.exe -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -photos "%CD%\photos"
type photos\resultat-photos.txt
explorer photos

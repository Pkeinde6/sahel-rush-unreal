@echo off
for /f "delims=" %%i in ('"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -latest -property installationPath') do call "%%i\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d "%~dp0"
cl /nologo /std:c++20 /EHsc /W4 /O2 /utf-8 essai_rue.cpp /Fe:%TEMP%\essai_rue.exe /Fo:%TEMP%\essai_rue.obj && %TEMP%\essai_rue.exe

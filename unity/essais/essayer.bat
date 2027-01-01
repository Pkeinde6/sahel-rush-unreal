@echo off
rem Compile puis lance les quatre parties des essais en meme temps, sans Unity (Visual Studio Build Tools suffit)
set CSC="%ProgramFiles(x86)%\Microsoft Visual Studio\2022\BuildTools\MSBuild\Current\Bin\Roslyn\csc.exe"
cd /d "%~dp0"
%CSC% /nologo /langversion:9 /optimize /warn:4 /out:%TEMP%\essai_unity.exe Essai.cs ..\Assets\SahelRush\Code\Conduite.cs ..\Assets\SahelRush\Code\Circulation.cs ..\Assets\SahelRush\Code\Lecture.cs || exit /b 1
powershell -NoProfile -Command "$p = foreach ($q in 'conduite','arrete','fonce','modeles') { Start-Process $env:TEMP\essai_unity.exe -ArgumentList '..\..\export',$q -NoNewWindow -PassThru -RedirectStandardOutput \"$env:TEMP\essai_$q.txt\" }; foreach ($q in $p) { $null = $q.Handle }; $p | Wait-Process; foreach ($q in 'conduite','arrete','fonce','modeles') { Get-Content \"$env:TEMP\essai_$q.txt\" }; exit ($p | Measure-Object ExitCode -Sum).Sum"

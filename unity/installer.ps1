# Telecharge le jeu et installe Unity 6 (site officiel d Unity). A lancer dans PowerShell administrateur.
$ErrorActionPreference = 'Stop'; $ProgressPreference = 'SilentlyContinue'
$v = '6000.0.85f2'; $d = 'C:\sahel'; $t0 = Get-Date
function Dire($m) { "[{0:n0} s] {1}" -f ((Get-Date) - $t0).TotalSeconds, $m }
New-Item -ItemType Directory -Force $d | Out-Null
if ((Get-PSDrive C).Free -lt 20GB) { throw 'moins de 20 Go libres' }
$L = @(
  @("https://download.unity3d.com/download_unity/b028303d8e7d/Windows64EditorInstaller/UnitySetup64-$v.exe", "$d\unity.exe"),
  @('https://public-cdn.cloud.unity3d.com/hub/prod/UnityHubSetup-x64.exe', "$d\hub.exe"),
  @('https://github.com/Pkeinde6/sahel-rush-unreal/archive/refs/heads/main.zip', "$d\jeu.zip"))
Dire 'telechargement de Unity (4 Go), Unity Hub et du jeu'
Get-Process curl -ErrorAction SilentlyContinue | Wait-Process  # un telechargement deja commence
$tous = foreach ($q in $L) {
  if ((Test-Path $q[1]) -and ($q[1] -like '*.exe') -and (Get-AuthenticodeSignature $q[1]).Status -eq 'Valid') { continue }
  $un = Start-Process curl.exe -ArgumentList '-fsSL', '--retry', '3', '-o', $q[1], $q[0] -PassThru -NoNewWindow
  $null = $un.Handle; $un
}
foreach ($un in $tous) { $un.WaitForExit(); if ($un.ExitCode -ne 0) { throw 'un telechargement a echoue' } }
foreach ($f in 'unity.exe', 'hub.exe') { $s = Get-AuthenticodeSignature "$d\$f"; if ($s.Status -ne 'Valid' -or $s.SignerCertificate.Subject -notmatch 'Unity Technologies') { throw "signature refusee : $f" } }
Dire 'installation'
tar.exe -xf "$d\jeu.zip" -C $d
Start-Process "$d\hub.exe" -ArgumentList '/S'
Start-Process "$d\unity.exe" -ArgumentList '/S', "/D=C:\Program Files\Unity\Hub\Editor\$v" -Wait
if (-not (Test-Path "C:\Program Files\Unity\Hub\Editor\$v\Editor\Unity.exe")) { throw 'Unity ne s est pas installe' }
Remove-Item "$d\unity.exe", "$d\jeu.zip"
Copy-Item "$d\sahel-rush-unreal-main\unity\go.bat" "$d\go.bat"
Dire 'PRET : ouvrir Unity Hub, se connecter, puis lancer C:\sahel\sahel-rush-unreal-main\unity\1 - Construire Dakar.bat'

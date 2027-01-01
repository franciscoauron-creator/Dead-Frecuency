# compilar_publica.ps1 (31-12-2026) - compila la version para descargar, SIN los archivos de NVIDIA (DLSS): su licencia obliga
# a poner su marca en el juego. Quita el modulo solo mientras compila y luego deja manifest.json y packages-lock.json como estaban.
# Sin DLSS, el propio HDRP pasa a STP (el camino que ya usaban las tarjetas que no son RTX).
#   compilar_publica.ps1 -Proyecto "D:\...\dead-frequency-unity" [-Salida Build/WindowsPublica]
param([Parameter(Mandatory=$true)][string]$Proyecto, [string]$Salida = 'Build/WindowsPublica')
$ErrorActionPreference = 'Stop'
if (Get-Process Unity -ErrorAction SilentlyContinue) { Write-Host 'Hay un Unity abierto: no compilo.'; exit 1 }
$log = "$Proyecto\Logs\publica.log"; New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
$man = "$Proyecto\Packages\manifest.json"; $lock = "$Proyecto\Packages\packages-lock.json"
$m0 = [IO.File]::ReadAllBytes($man); $l0 = [IO.File]::ReadAllBytes($lock)
$utf = New-Object Text.UTF8Encoding $false
try {
  $m = [IO.File]::ReadAllText($man); $m2 = [regex]::Replace($m, '(?m)^\s*"com\.unity\.modules\.nvidia":[^\n]*\n', '')
  if ($m2 -eq $m) { throw 'No encuentro el modulo de NVIDIA en manifest.json' }
  [IO.File]::WriteAllText($man, $m2, $utf)
  [IO.File]::WriteAllText($lock, [regex]::Replace([IO.File]::ReadAllText($lock), '(?s)\s*"com\.unity\.modules\.nvidia": \{.*?\n    \},?', ''), $utf)
  $null = Get-Content $man -Raw | ConvertFrom-Json; $null = Get-Content $lock -Raw | ConvertFrom-Json   # siguen siendo JSON validos
  $t = Get-Date
  Start-Process -Wait 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe' -ArgumentList '-batchmode','-quit','-projectPath',"`"$Proyecto`"",'-executeMethod','DeadFrequencyBuild.BuildWindows','-dfbuildout',$Salida,'-logFile',"`"$log`""
  Write-Host "Unity: $([int]((Get-Date)-$t).TotalSeconds) s"
} finally { [IO.File]::WriteAllBytes($man, $m0); [IO.File]::WriteAllBytes($lock, $l0) }
Select-String -Path $log -Pattern 'error CS|\[DF\] Build:|Scripts have compiler|Aborting|Exiting batchmode' | Select-Object -First 10 | ForEach-Object { Write-Host $_.Line }
$d = Join-Path $Proyecto $Salida
$nv = @(Get-ChildItem $d -Recurse -File | Where-Object { $_.Name -match 'nvngx|NVUnity|nvidia|dlss|sl\.' -and $_.Name -ne 'UnityEngine.NVIDIAModule.dll' })   # esa es de Unity (C#, va en todas las compilaciones, sin codigo de NVIDIA)
if ($nv.Count) { Write-Host 'FAIL  quedan archivos de NVIDIA:'; $nv | ForEach-Object { Write-Host "   $($_.FullName)" }; exit 1 }
if (-not (Select-String -Path $log -Pattern '\[DF\] Build: Succeeded' -Quiet)) { Write-Host 'FAIL  no ha compilado'; exit 1 }
Write-Host "PASS  compilado sin archivos de NVIDIA: $d"

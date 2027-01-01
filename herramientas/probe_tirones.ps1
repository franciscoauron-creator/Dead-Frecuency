# Busca tirones con la versión de desarrollo (Build\WindowsDev) y la sonda DFGpuProbe (-dfgpuprobe). 05-12-2026.
# Uso: probe_tirones.ps1 [-Solo mandos,n1_controles,intro]   Resultados en Pruebas_dev\<prueba>\player.log ([GPUPROBE])
param([string[]]$Solo = @('mandos','n1_controles','n5_onair','intro'))
$exe = 'D:\Juego de cloud\dead-frequency-unity\Build\WindowsDev\DeadFrequencyUnity.exe'
$root = 'D:\Juego de cloud\dead-frequency-unity\Pruebas_dev'
$runs = @{
  'mandos' = @('-dfmode','mandos'); 'n1_controles' = @('-dfmode','controles'); 'n2_noche' = @('-dfnight','2','-dfmode','noche')
  'n5_onair' = @('-dfmode','onair'); 'intro' = @('-dfintro','{d}'); 'n4_noche' = @('-dfnight','4','-dfmode','noche')
}
foreach ($n in $Solo) {
  $d = Join-Path $root $n
  New-Item -ItemType Directory -Force $d | Out-Null
  $a = $runs[$n]
  $shot = if ($a -contains '{d}') { @() } else { @('-dfshot',"`"$d`"") }
  $args = @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-dfmute','-dfgpuprobe') + $shot + @('-logFile',"`"$d\player.log`"") + ($a | ForEach-Object { if ($_ -eq '{d}') { "`"$d`"" } else { $_ } })
  $p = Start-Process -FilePath $exe -ArgumentList $args -PassThru
  if (-not $p.WaitForExit(420000)) { $p.Kill(); "${n}: TIMEOUT" }
  "== $n"
  Select-String -Path "$d\player.log" -Pattern '^\[GPUPROBE\]|^\[FPS\]' -ErrorAction SilentlyContinue | ForEach-Object { "   $($_.Line)" }
}

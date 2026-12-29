# Graba los estados gráficos (PSO) que usa el juego en cada prueba automática (05-12-2026, ver DFPsoWarm.cs).
# Uso: grabar_pso.ps1 [-Exe <exe>] [-Solo ...]   Deja los archivos en Assets\StreamingAssets\PSO\<prueba>.graphicsstate
param([string]$Exe = 'D:\Juego de cloud\dead-frequency-unity\Build\WindowsProbe\DeadFrequencyUnity.exe', [string[]]$Solo)
$proj = 'D:\Juego de cloud\dead-frequency-unity'
$out = "$proj\Assets\StreamingAssets\PSO"
New-Item -ItemType Directory -Force $out | Out-Null
$runs = [ordered]@{
  'mandos' = @('-dfmode','mandos'); 'n1_controles' = @('-dfmode','controles'); 'n1_ataque' = @('-dfmode','ataque')
  'n2_noche' = @('-dfnight','2','-dfmode','noche'); 'n3_archivo' = @('-dfarchivo'); 'n4_noche' = @('-dfnight','4','-dfmode','noche')
  'n5_onair' = @('-dfmode','onair'); 'n6_control' = @('-dfcontrol'); 'n7_transmisor' = @('-dfn7'); 'n8_cabina' = @('-dfcabina')
  'n9_antena' = @('-dfantena'); 'n10_jefe' = @('-dfnight','10','-dfmode','jefe10','-dfsincalibrar')
  'intro' = @('-dfintro','{d}'); 'historieta' = @('-dfhistorieta','{d}'); 'creditos' = @('-dfcreditos','{d}')
  'sotano' = @('-dfsotano','{d}'); 'oyente' = @('-dfoyente','{d}'); 'carga' = @('-dfcarga','{d}'); 'menu' = @('-dfmenu','{d}')
}
foreach ($n in $runs.Keys) {
  if ($Solo -and -not ($Solo -contains $n)) { continue }
  $d = "$proj\Pruebas_dev\pso_$n"
  New-Item -ItemType Directory -Force $d | Out-Null
  $a = $runs[$n]
  $shot = if ($a -contains '{d}') { @() } else { @('-dfshot',"`"$d`"") }
  $args = @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-dfmute','-dfpsotrace',"`"$out\$n.graphicsstate`"") + $shot + @('-logFile',"`"$d\player.log`"") + ($a | ForEach-Object { if ($_ -eq '{d}') { "`"$d`"" } else { $_ } })
  $p = Start-Process -FilePath $Exe -ArgumentList $args -PassThru
  if (-not $p.WaitForExit(420000)) { $p.Kill(); "${n}: TIMEOUT" }
  "== $n"; Select-String -Path "$d\player.log" -Pattern '^\[PSO\]' | % { "   $($_.Line)" }
}

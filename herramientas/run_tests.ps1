# Uso: run_tests.ps1                 -> batería completa (solo si fran la pide o el cambio es grande)
#      run_tests.ps1 -Solo mandos,n8_cabina   -> solo las pruebas afectadas (norma del 03-12-2026). Siempre en silencio (-dfmute).
param([string[]]$Solo, [string[]]$Extra, [string]$Exe, [string]$Root)   # -Extra: argumentos más para el juego (p. ej. -force-d3d11)
# -Exe / -Root: otro build y otra carpeta de resultados (para probar sin pisar el exe con el que se está jugando)
$exe = if ($Exe) { $Exe } else { 'D:\Juego de cloud\dead-frequency-unity\Build\Windows\DeadFrequencyUnity.exe' }
$root = if ($Root) { $Root } else { 'D:\Juego de cloud\dead-frequency-unity\Pruebas_integracion' }
New-Item -ItemType Directory -Force $root | Out-Null
# Tras cada cambio: mandos, noche 1, noche 2 con el bot, noche 3 (archivo, mandos con ratón) y noche 5.
$runs = @(
  @{n='mandos'; a=@('-dfmode','mandos')},
  @{n='n1_reposo'; a=@('-dfmode','reposo')},
  @{n='n1_controles'; a=@('-dfmode','controles')},
  @{n='n1_ataque'; a=@('-dfmode','ataque')},
  @{n='n1_victoria'; a=@('-dfmode','victoria')},
  @{n='n2_noche'; a=@('-dfnight','2','-dfmode','noche')},
  @{n='n3_archivo'; a=@('-dfarchivo')},   # la noche 3 es el minijuego del archivo (no hay noche 3 de oficina)
  @{n='n4_noche'; a=@('-dfnight','4','-dfmode','noche')},
  @{n='n5_onair'; a=@('-dfmode','onair')},
  @{n='n6_control'; a=@('-dfcontrol')},   # noche 6 en 3D: sala de control (02-12-2026)
  @{n='n8_cabina'; a=@('-dfcabina')},   # noche 8 en 3D: cabina del Estudio A (02-12-2026)
  @{n='n9_antena'; a=@('-dfantena')},   # noche 9 en 3D: transmisor y calibración de fases (02-12-2026)
  @{n='n7_transmisor'; a=@('-dfn7')},   # noche 7 nueva (04-12-2026): transmisor + ordenador + llamadas de R.
  @{n='n7_instrucciones'; a=@('-dfmode','r7')},   # (noche 7 antigua de oficina, ya fuera de la historia) instrucciones de R. o del imitador
  @{n='n7_impostor'; a=@('-dfmode','impostor')},   # (noche 7 antigua de oficina, ya fuera de la historia) osciloscopio R./impostor
  @{n='n10_jefe'; a=@('-dfnight','10','-dfmode','jefe10','-dfsincalibrar')},   # DEAD FREQUENCY: purgas, tramos, finales (02-12-2026)
  @{n='n10_noche'; a=@('-dfnight','10','-dfmode','noche')},
  @{n='creditos'; a=@('-dfcreditos','{d}')},
  @{n='historieta'; a=@('-dfhistorieta','{d}')},
  @{n='intro'; a=@('-dfintro','{d}')},
  @{n='sotano'; a=@('-dfsotano','{d}')},
  @{n='oyente'; a=@('-dfoyente','{d}')},
  @{n='carga'; a=@('-dfcarga','{d}')},
  @{n='menu'; a=@('-dfmenu','{d}')},
  @{n='muerte'; a=@('-dfmuerte','{d}')}   # pantalla de muerte de cada personaje: capturas y que nada se pise (05-12-2026)
)
if ($Solo) { $runs = $runs | Where-Object { $Solo -contains $_.n } }
foreach ($r in $runs) {
  $d = Join-Path $root $r.n
  New-Item -ItemType Directory -Force $d | Out-Null
  Remove-Item "$d\estado.txt" -ErrorAction SilentlyContinue
  $shot = if ($r.a -contains '{d}') { @() } else { @('-dfshot',"`"$d`"") }   # las pruebas con carpeta propia no usan -dfshot (arrancaría la noche)
  $args = @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-dfmute') + $shot + @('-logFile',"`"$d\player.log`"") + @($Extra | Where-Object { $_ }) + ($r.a | ForEach-Object { if ($_ -eq '{d}') { "`"$d`"" } else { $_ } })
  $p = Start-Process -FilePath $exe -ArgumentList $args -PassThru
  if (-not $p.WaitForExit(420000)) { $p.Kill(); "$($r.n): TIMEOUT" }
  $res = Get-Content "$d\estado.txt" -ErrorAction SilentlyContinue
  $pass = ($res | Select-String '^PASS  ').Count; $fail = ($res | Select-String '^FAIL  ').Count
  $exc = ($res | Select-String 'errores/excepciones')
  "$($r.n): PASS=$pass FAIL=$fail excepciones=$exc"
  $res | Select-String '^FAIL  ' | ForEach-Object { "   $_" }
  Select-String -Path "$d\player.log" -Pattern '^\[FPS\]' -ErrorAction SilentlyContinue | ForEach-Object { "   $($_.Line)" }
}







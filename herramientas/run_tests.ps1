# Uso: run_tests.ps1                 -> batería completa (solo si fran la pide o el cambio es grande)
#      run_tests.ps1 -Solo mandos,n8_cabina   -> solo las pruebas afectadas (norma del 03-12-2026). Si es la única ventana del juego va con sonido; si hay varias, en silencio (fran, 31-12-2026).
param([string[]]$Solo, [string[]]$Extra, [string]$Exe, [string]$Root, [int]$Paralelo = 3, [int]$Veces = 1)   # -Extra: argumentos más para el juego (p. ej. -force-d3d11)
# -Paralelo: cuántas pruebas a la vez (29-12-2026). Lo que falle se repite a solas y se dan los dos resultados.
# Los fps medidos con varias a la vez no valen: para medir tirones, -Paralelo 1.
# La partida, la libreta y los ajustes de fran se copian antes y se restauran al acabar.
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
  @{n='puertas'; a=@('-dfnight','4','-dfmode','puertas')},   # llegada y salida andando, hueco negro sin luz, notas del corcho (29-12-2026)
  @{n='panel'; a=@('-dfnight','4','-dfmode','panel')},   # cuadro de detrás: darse la vuelta con el ratón, reiniciar cámaras y sobretensión (29-12-2026)
  @{n='coroentra'; a=@('-dfnight','4','-dfmode','coroentra')},   # el Coro entra y sale andando en cada cámara, menos en la 3B y la 4B (31-12-2026)
  @{n='sombra_2'; a=@('-dfnight','2','-dfmode','sombra')},   # la sombra del Coro: solo con el fusible de la luz fundido, y se deshace al sobrecargar su sala (31-12-2026)
  @{n='sombra_4'; a=@('-dfnight','4','-dfmode','sombra')},
  @{n='sombra_5'; a=@('-dfnight','5','-dfmode','sombra')},
  @{n='coro_salas'; a=@('-dfnight','4','-dfmode','corosalas')},   # el Coro se ve en las diez salas (29-12-2026)
  @{n='oscuras'; a=@('-dfnight','4','-dfmode','oscuras')},   # a oscuras: el Locutor y Kila por las cámaras, y el susto de muerte (30-12-2026)
  @{n='operador_mapa'; a=@('-dfnight','4','-dfmitad','4','-dfoperador','{d}')},   # por dónde puede andar: sitios, caminos y plano; vale con -Extra -batchmode,-nographics (sin tarjeta gráfica)
  @{n='operador_n5'; a=@('-dfnight','5','-dfmitad','3','-dfoperador','{d}')},   # suelto en la noche 5: pasa por el Estudio A sin tirar la CAM 1A
  @{n='operador_huesos'; a=@('-dfnight','4','-dfmitad','5','-dfoperador','{d}')},   # graba su animación para verla en Blender (herramientas\operador_anim.py)
  @{n='operador_1'; a=@('-dfnight','4','-dfmitad','1','-dfoperador','{d}')},   # el Operador en CAM 1A, 1B, 1C y 2, y sus reglas (29-12-2026)
  @{n='operador_2'; a=@('-dfnight','4','-dfmitad','2','-dfoperador','{d}')},   # CAM 3A, 4A y 5
  @{n='operador_suelto'; a=@('-dfnight','10','-dfmitad','3','-dfoperador','{d}')},   # suelto en la noche 10: recorrido, tope de cámaras caídas, no mata
  @{n='n2_noche'; a=@('-dfnight','2','-dfmode','noche')},
  @{n='n3_archivo'; a=@('-dfarchivo')},   # la noche 3 es el minijuego del archivo (no hay noche 3 de oficina)
  @{n='n4_noche'; a=@('-dfnight','4','-dfmode','noche')},
  @{n='n5_noche'; a=@('-dfnight','5','-dfmode','noche')},
  @{n='n5_onair'; a=@('-dfmode','onair')},
  @{n='n5_directo'; a=@('-dfdirecto')},   # noche 5 en 3D: Kila por las butacas y el Coro en sus puertas (29-12-2026)
  @{n='n6_control'; a=@('-dfcontrol')},   # noche 6 en 3D: sala de control (02-12-2026)
  @{n='n8_sala'; a=@('-dfsala'); max=1500},   # noche 8: la sala de control, el ordenador, el Locutor, Kila y el Coro; una noche entera (31-12-2026)
  @{n='n8_sala_muere'; a=@('-dfsala','-dfmuere'); max=2000},   # lo mismo y además las muertes por el Locutor y por el Coro
  @{n='n8_puestos'; a=@('-dfsala','-dfparte','puestos'); max=900},   # la 8 por partes, para pasarlas a la vez (1-1-2027)
  @{n='n8_kila'; a=@('-dfsala','-dfparte','kila'); max=900},
  @{n='n8_oscuras'; a=@('-dfsala','-dfparte','oscuras'); max=900},
  @{n='n8_anim'; a=@('-dfsala','-dfparte','anim'); max=900},
  @{n='n8_puerta'; a=@('-dfsala','-dfparte','puerta'); max=600},
  @{n='n8_lejos'; a=@('-dfsala','-dfparte','lejos'); max=300},
  @{n='n8_letrero'; a=@('-dfsala','-dfparte','letrero'); max=300},
  @{n='n8_techo'; a=@('-dfsala','-dfparte','techo'); max=900},
  @{n='n8_kilos'; a=@('-dfsala','-dfparte','kilos'); max=900},
  @{n='n8_bosque'; a=@('-dfsala','-dfparte','bosque'); max=900},   # «Kila y la miel» en el ordenador (1-1-2027)
  @{n='n8_locutor'; a=@('-dfsala','-dfparte','locutor'); max=900},
  @{n='n8_coro'; a=@('-dfsala','-dfparte','coro'); max=900},
  @{n='n8_noche'; a=@('-dfsala','-dfparte','noche'); max=900},
  @{n='n9_antena'; a=@('-dfantena')},   # noche 9 en 3D: transmisor y calibración de fases (02-12-2026)
  @{n='n7_transmisor'; a=@('-dfn7')},   # noche 7 nueva (04-12-2026): transmisor + ordenador + llamadas de R.
  @{n='n7_instrucciones'; a=@('-dfmode','r7')},   # (noche 7 antigua de oficina, ya fuera de la historia) instrucciones de R. o del imitador
  @{n='n7_impostor'; a=@('-dfmode','impostor')},   # (noche 7 antigua de oficina, ya fuera de la historia) osciloscopio R./impostor
  @{n='n10_jefe'; a=@('-dfnight','10','-dfmode','jefe10','-dfsincalibrar')},   # DEAD FREQUENCY: purgas, tramos, finales (02-12-2026)
  @{n='n10_noche'; a=@('-dfnight','10','-dfmode','noche')},
  @{n='creditos'; a=@('-dfcreditos','{d}')},
  @{n='interludios'; a=@('-dfinterludios','{d}')},   # escenas entre noches de la historia nueva (29-12-2026)
  @{n='peliculas'; a=@('-dfconcarga','-dfpelis','{d}')},   # paseo sin linterna antes de la noche 1, diálogos de las películas y carga de fondo (30-12-2026)
  @{n='panel_paseo'; a=@('-dfpanelpaseo','{d}')},   # el cuadro de cámaras de la oficina se ve también en el paseo, en su sitio (30-12-2026)
  @{n='pausa'; a=@('-dfpausa','{d}')},   # noche 3: pausar y volver, y el juego a tirones sin pantalla en negro (29-12-2026)
  @{n='deforma'; a=@('-dfdeforma','{d}')},   # Locutor, Kila y el Coro andando, ladeados y corriendo: mide la malla en cada fotograma (30-12-2026); necesita tarjeta gráfica
  @{n='acecho_1'; a=@('-dfmitad','1','-dfacecho','{d}')},   # paseo desde la noche 3: se asoman por las esquinas, te miran y huyen corriendo (30-12-2026); valen con -Extra -batchmode,-nographics
  @{n='acecho_2'; a=@('-dfmitad','2','-dfacecho','{d}')},   # la otra mitad del mapa
  @{n='acecho_3'; a=@('-dfmitad','3','-dfacecho','{d}')},   # la noche 3 de verdad: sale uno solo camino del archivo
  @{n='intro'; a=@('-dfintro','{d}')},
  @{n='sotano'; a=@('-dfsotano','{d}')},
  @{n='oyente'; a=@('-dfoyente','{d}')},
  @{n='carga'; a=@('-dfcarga','{d}')},
  @{n='butacas'; a=@('-dfnight','4','-dfmode','butacas')},   # el Estudio A por su cámara, con las butacas de antes y las nuevas: luz y fps; solo vale con -Paralelo 1 (1-1-2027)
  @{n='retoques'; a=@('-dfretoques','{d}')},   # butacas, pasillo de azulejos y mano, en el paseo; solo vale con -Paralelo 1 (1-1-2027)
  @{n='fps'; a=@('-dfnight','4','-dfmode','perf')},   # fps sin limite en la oficina y las camaras; solo vale con -Paralelo 1 (31-12-2026)
  @{n='cadena'; a=@('-dfcadena','{d}')},   # de punta a punta: la 8 con el minijuego de Kila y los finales (1-1-2027)
  @{n='menu'; a=@('-dfmenu','{d}')},
  @{n='muerte'; a=@('-dfmuerte','{d}')}   # pantalla de muerte de cada personaje: capturas y que nada se pise (05-12-2026)
)
if ($Solo) { $runs = $runs | Where-Object { $Solo -contains $_.n } }
if ($Veces -gt 1) { $runs = @(foreach ($r in $runs) { foreach ($v in 1..$Veces) { @{n="$($r.n)_$v"; a=$r.a} } }) }   # para medir dificultad: la misma noche varias veces

$prefsKey = 'Software\DefaultCompany\dead-frequency-unity'
# Desde el 01-01-2027 las pruebas guardan en claves «.prueba» (PartidaAparte.cs) y fran puede jugar mientras corren: su partida ni se copia ni se restaura.
# Un juego anterior no lleva partida_aparte.txt: con ese se sigue copiando y restaurando, y fran no debe jugar a la vez.
$aparte = Test-Path (Join-Path (Split-Path $exe) 'DeadFrequencyUnity_Data\StreamingAssets\partida_aparte.txt')
$protect = if ($aparte) { '^(Screenmanager .*|UnitySelectMonitor)_h' } else { '^(deadfrequency\.(save|libreta|settings)\.v1|Screenmanager .*|UnitySelectMonitor)_h' }   # y el tamaño de ventana de fran
function Clear-PartidaPrueba {
  $k = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($prefsKey, $true)
  if ($k) { foreach ($n in $k.GetValueNames()) { if ($n -match '^deadfrequency\..*\.prueba_h') { $k.DeleteValue($n) } }; $k.Close() }
}
Write-Host $(if ($aparte) { 'Partida de prueba aparte: fran puede jugar mientras tanto.' } else { 'AVISO: este juego usa la partida de fran; que no juegue hasta que acabe.' })
. (Join-Path $PSScriptRoot 'ventanas.ps1'); $rep = Get-Reparto $Paralelo
function Save-Partida {
  $copia = @{}
  $k = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($prefsKey)
  if ($k) { foreach ($n in $k.GetValueNames()) { if ($n -match $protect) { $copia[$n] = @($k.GetValue($n), $k.GetValueKind($n)) } }; $k.Close() }
  return $copia
}
function Restore-Partida($copia) {
  $k = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($prefsKey)
  foreach ($n in $k.GetValueNames()) { if ($n -match $protect -and -not $copia.ContainsKey($n)) { $k.DeleteValue($n) } }
  foreach ($n in $copia.Keys) { $k.SetValue($n, $copia[$n][0], $copia[$n][1]) }
  $k.Close()
}
function Start-Prueba($r) {
  $d = Join-Path $root $r.n
  New-Item -ItemType Directory -Force $d | Out-Null
  Remove-Item "$d\estado.txt" -ErrorAction SilentlyContinue
  $shot = if ($r.a -contains '{d}') { @() } else { @('-dfshot',"`"$d`"") }   # las pruebas con carpeta propia no usan -dfshot (arrancaría la noche)
  $sola = ($Paralelo -le 1 -or $runs.Count -le 1) -and -not (Get-Process DeadFrequencyUnity -ErrorAction SilentlyContinue | Where-Object { -not $_.HasExited })
  $voz = if ($sola) { @('-dfsonido','-dfmute') } else { @('-dfmute') }   # -dfsonido va primero: manda sobre -dfmute
  $argv = @('-screen-fullscreen','0','-screen-width',"$($rep.ancho)",'-screen-height',"$($rep.alto)") + $voz + $shot + @('-logFile',"`"$d\player.log`"") + @($Extra | Where-Object { $_ } | ForEach-Object { if ($_ -like "*{d}*") { "`"" + $_.Replace("{d}", $d) + "`"" } else { $_ } }) + ($r.a | ForEach-Object { if ($_ -eq '{d}') { "`"$d`"" } else { $_ } })
  $p = Start-Process -FilePath $exe -ArgumentList $argv -PassThru
  $null = $p.Handle
  return @{ r = $r; d = $d; p = $p; t = Get-Date; h = (Get-HuecoLibre $vivas) }
}
function Read-Prueba($e, [string]$nota) {   # escribe el resultado y devuelve si fue bien
  $res = @(Get-Content "$($e.d)\estado.txt" -Encoding UTF8 -ErrorAction SilentlyContinue)
  $pass = @($res | Select-String '^PASS  ').Count; $fail = @($res | Select-String '^FAIL  ').Count
  $exc = ($res | Select-String 'errores/excepciones' | Select-Object -First 1)
  Write-Host "$($e.r.n)${nota}: PASS=$pass FAIL=$fail excepciones=$exc ($([int]((Get-Date)-$e.t).TotalSeconds) s)"
  $res | Select-String '^FAIL  ' | ForEach-Object { Write-Host "   $_" }
  if ($Paralelo -le 1) { Select-String -Path "$($e.d)\player.log" -Pattern '^\[FPS\]' -ErrorAction SilentlyContinue | ForEach-Object { Write-Host "   $($_.Line)" } }
  return ($pass -gt 0 -and $fail -eq 0)
}
function Wait-Prueba($e) {   # $true si acabó; pasados 7 minutos cierra solo ese proceso (lo abrió este script)
  if ($e.p.HasExited) { return $true }
  Set-Hueco $rep $e
  if (((Get-Date) - $e.t).TotalSeconds -gt $(if ($e.r.max) { $e.r.max } else { 420 })) { $e.p.Kill(); Write-Host "$($e.r.n): TIMEOUT"; return $true }
  return $false
}

$copia = Save-Partida; Clear-PartidaPrueba
$vivas = @(); $repetir = @()
try {
  $cola = New-Object System.Collections.Queue
  foreach ($r in $runs) { $cola.Enqueue($r) }
  while ($cola.Count -gt 0 -or $vivas.Count -gt 0) {
    while ($cola.Count -gt 0 -and $vivas.Count -lt [Math]::Max(1, $Paralelo)) { $vivas += Start-Prueba $cola.Dequeue(); Start-Sleep -Milliseconds 1500 }
    $siguen = @()
    foreach ($e in $vivas) { if (Wait-Prueba $e) { if (-not (Read-Prueba $e '')) { $repetir += $e.r } } else { $siguen += $e } }
    $vivas = $siguen
    if ($vivas.Count -gt 0) { Start-Sleep -Milliseconds 500 }
  }
  if ($Paralelo -gt 1) {
    foreach ($r in $repetir) {
      $e = Start-Prueba $r; $vivas = @($e)
      while (-not (Wait-Prueba $e)) { Start-Sleep -Milliseconds 500 }
      $null = Read-Prueba $e ' (repetida a solas)'; $vivas = @()
    }
  }
} finally {
  foreach ($e in $vivas) { if (-not $e.p.HasExited) { $e.p.Kill() } }
  Restore-Partida $copia; Clear-PartidaPrueba
  Write-Host $(if ($aparte) { 'Partida de fran sin tocar.' } else { 'Partida guardada restaurada.' })
}

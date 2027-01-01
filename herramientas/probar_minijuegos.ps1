# Probar minijuegos · Dead Frequency (03-12-2026)
# Ventana con un botón por minijuego: abre el juego (Build\Windows) directamente en él, con sonido y para jugarlo a mano.
# No necesita Unity ni recompilar: usa los argumentos de arranque que ya tiene el juego (-dfnight, -dfarchivo, ...).
# Protege la partida guardada: antes de abrir el juego copia la partida y la libreta del Coro, y al cerrarlo las deja
# como estaban (probar no te sube de noche ni te apunta códigos). Guía: Obsidian\Probar minijuegos.md
# Uso: doble clic en «D:\Juego de cloud\Probar minijuegos.lnk», o
#      powershell -ExecutionPolicy Bypass -File "D:\Juego de cloud\herramientas\probar_minijuegos.ps1"
#      ... -Lista        -> escribe la lista de minijuegos y sus argumentos, sin abrir nada
#      ... -Abrir n9     -> abre ese minijuego sin ventana (espera a que cierres el juego y restaura la partida)
param([switch]$Lista, [string]$Abrir, [string[]]$Extra, [string]$Captura)   # -Captura <png>: solo para comprobar la ventana

$exe = 'D:\Juego de cloud\dead-frequency-unity\Build\Windows\DeadFrequencyUnity.exe'
$exeN8 = "D:\Juego de cloud\dead-frequency-unity\Build\Noche8Butacas\DeadFrequencyUnity.exe"   # noche 8 con las butacas, el brazo y el minijuego de Kila (1-1-2027, tarde), hasta que se instale en Build\Windows
$exeN8a = "D:\Juego de cloud\dead-frequency-unity\Build\WindowsN8\DeadFrequencyUnity.exe"   # la de esa mañana, sin nada de eso
$prefsKey = 'Software\DefaultCompany\dead-frequency-unity'
$protect = '^deadfrequency\.(save|libreta)\.v1_h'

$juegos = @(
  @{id='n1';  t='Noche 1 · Oficina básica';            a=@('-dfnight','1');  d='Puertas, luces, cámaras, fusibles en CAM 6 y REPELER al Locutor por radio.'},
  @{id='n2';  t='Noche 2 · Kila y la caja de música';  a=@('-dfnight','2');  d='Kila por cualquier puerta, REPELER al Locutor, llamada en 1030.'},
  @{id='n3';  t='Noche 3 · El archivo (3D)';           a=@('-dfarchivo');    d='Cuatro vistas, linterna, walkie con el Locutor en la puerta, cintas y portafolios.'},
  @{id='n4';  t='Noche 4 · Llega el Coro';             a=@('-dfnight','4');  d='El Coro: frenarlo con luz, buscarlo por las cámaras y darle una sobretensión desde el cuadro de detrás (salta la luz: se reinicia en la CAM 6). Cámaras que se caen. Llamada en 610 y trampa en 1570.'},
  @{id='n5';  t='Noche 5 · ON AIR (códigos de 4 cifras)'; a=@('-dfnight','5'); d='El primer directo empieza a los ~24 s: sintoniza, CAM 1A y teclea el código.'},
  @{id='n6';  t='Noche 6 · Terminal y tracking (3D)';  a=@('-dfcontrol');    d='Sala de control: descifrar los 4 bloques con el TRACKING y la linterna sobre el Coro en la puerta.'},
  @{id='n7';  t='Noche 7 · Osciloscopio e instrucciones de R.'; a=@('-dfnight','7'); d='Primera llamada de «¿R.?» a los ~40 s: mirar la onda, seguir o no la instrucción. El Coro canta BAJA 612.'},
  @{id='n8';  t="Noche 8 · La sala de control (3D, versión nueva)"; a=@("-dfsala"); exe=$exeN8; d="WASD y ratón para moverte, clic para todo lo demás y T para la libreta. Busca en el ordenador viejo; el minijuego de Kila está en su escritorio."},
  @{id='n8a';  t="Noche 8 · La sala de control (3D, la de esta mañana, para comparar)"; a=@("-dfsala","-dfsombramedia"); exe=$exeN8a; d="WASD y ratón para moverte, clic para todo lo demás y T para la libreta. Busca en el ordenador viejo."},
  @{id='n9';  t='Noche 9 · Transmisor de 3 fases (3D)'; a=@('-dfantena');    d='Calibrar BAJA/MEDIA/ALTA, walkie contra el Locutor, Kila en las válvulas, el Coro (ALTA 1404).'},
  @{id='n10'; t='Noche 10 · DEAD FREQUENCY';           a=@('-dfnight','10'); d='Corrupción, frecuencia muerta que se mueve y PURGAR.'},
  @{id='n10s'; t='Noche 10 · empezando en el 25 %';    a=@('-dfnight','10','-dfsincalibrar'); d='Igual, como si la noche 9 hubiera quedado sin calibrar.'},
  @{id='sotano'; t='Prueba · El sótano con El Oyente'; a=@('-dfpruebas','sotano'); d='Antes era «PRUEBA: SÓTANO» en el menú; desde la 1.3 solo se abre desde aquí.'},
  @{id='oyente'; t='Prueba · Entorno de El Oyente';    a=@('-dfpruebas','oyente'); d='Antes era «PRUEBA: OYENTE» en el menú.'}
)

if ($Lista) { $juegos | % { '{0,-6} {1,-46} {2}' -f $_.id, $_.t, ($_.a -join ' ') }; return }

# ------------------------------------------------------------------ Partida guardada
function Save-Partida {
  $k = [Microsoft.Win32.Registry]::CurrentUser.OpenSubKey($prefsKey)
  $copia = @{}
  if ($k) { foreach ($n in $k.GetValueNames()) { if ($n -match $protect) { $copia[$n] = @($k.GetValue($n), $k.GetValueKind($n)) } }; $k.Close() }
  return $copia
}
function Restore-Partida($copia) {
  $k = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey($prefsKey)
  foreach ($n in $k.GetValueNames()) { if ($n -match $protect -and -not $copia.ContainsKey($n)) { $k.DeleteValue($n) } }
  foreach ($n in $copia.Keys) { $k.SetValue($n, $copia[$n][0], $copia[$n][1]) }
  $k.Close()
}
function Get-Exe($j) { if ($j.exe -and (Test-Path $j.exe)) { $j.exe } else { $exe } }
function Start-Juego($j, [bool]$ventana) {
  $argv = @()
  if ($ventana) { $argv += @('-screen-fullscreen','0','-screen-width','1600','-screen-height','900') }
  $argv += $j.a
  if ($Extra) { $argv += $Extra }
  return Start-Process -FilePath (Get-Exe $j) -ArgumentList $argv -PassThru
}

if (-not (Test-Path $exe)) { Write-Host "No encuentro el juego compilado: $exe"; return }

if ($Abrir) {
  $j = $juegos | ? { $_.id -eq $Abrir } | select -First 1
  if (-not $j) { Write-Host "No hay ningún minijuego '$Abrir'. Usa -Lista."; return }
  $copia = Save-Partida
  $p = Start-Juego $j $false
  $p.WaitForExit()
  Restore-Partida $copia
  Write-Host "Partida guardada restaurada."
  return
}

# ------------------------------------------------------------------ Ventana
Add-Type -AssemblyName System.Windows.Forms, System.Drawing
[System.Windows.Forms.Application]::EnableVisualStyles()
$f = New-Object System.Windows.Forms.Form
$f.Text = 'Dead Frequency · Probar minijuegos'
$f.BackColor = [System.Drawing.Color]::FromArgb(18,18,18)
$f.ForeColor = [System.Drawing.Color]::Gainsboro
$f.Font = New-Object System.Drawing.Font('Segoe UI', 10)
$f.FormBorderStyle = 'FixedSingle'; $f.MaximizeBox = $false; $f.StartPosition = 'CenterScreen'
$f.ClientSize = New-Object System.Drawing.Size(660, (150 + 56 * $juegos.Count))
$tip = New-Object System.Windows.Forms.ToolTip

$y = 12
$cab = New-Object System.Windows.Forms.Label
$cab.Text = 'Abre el juego directamente en un minijuego, con sonido. Para probar otro, ciérralo con Alt+F4 (no sigas la campaña desde su menú).'
$cab.SetBounds(14, $y, 632, 40); $f.Controls.Add($cab); $y += 44

$chkPartida = New-Object System.Windows.Forms.CheckBox
$chkPartida.Text = 'Proteger mi partida guardada (al cerrar el juego, vuelve a como estaba)'
$chkPartida.Checked = $true; $chkPartida.SetBounds(14, $y, 632, 24); $f.Controls.Add($chkPartida); $y += 26
$chkVentana = New-Object System.Windows.Forms.CheckBox
$chkVentana.Text = 'En ventana (1600 × 900) en vez de pantalla completa'
$chkVentana.SetBounds(14, $y, 632, 24); $f.Controls.Add($chkVentana); $y += 34

$estado = New-Object System.Windows.Forms.Label
$estado.ForeColor = [System.Drawing.Color]::DarkGray
$botones = @()
foreach ($j in $juegos) {
  $b = New-Object System.Windows.Forms.Button
  $b.Text = $j.t + "`n" + $j.d
  $b.TextAlign = 'MiddleLeft'
  $b.FlatStyle = 'Flat'; $b.FlatAppearance.BorderColor = [System.Drawing.Color]::FromArgb(70,70,70)
  $b.BackColor = [System.Drawing.Color]::FromArgb(32,32,32)
  $b.Font = New-Object System.Drawing.Font('Segoe UI', 9)
  $b.SetBounds(14, $y, 632, 50)
  $b.Tag = $j
  $tip.SetToolTip($b, 'Argumentos: ' + ($j.a -join ' '))
  $b.Add_Click({
    param($s, $e)
    $jj = $s.Tag
    $script:copia = if ($chkPartida.Checked) { Save-Partida } else { $null }
    $script:proc = Start-Juego $jj $chkVentana.Checked
    foreach ($x in $botones) { $x.Enabled = $false }
    $estado.Text = 'Jugando: ' + $jj.t + '. Cierra el juego para volver aquí.'
    $timer.Start()
  })
  $f.Controls.Add($b); $botones += $b; $y += 56
}
$estado.SetBounds(14, $y + 4, 632, 40); $f.Controls.Add($estado)
$estado.Text = 'Partida guardada: se protege mientras la casilla esté marcada.'

$timer = New-Object System.Windows.Forms.Timer
$timer.Interval = 1000
$timer.Add_Tick({
  if ($script:proc -and $script:proc.HasExited) {
    $timer.Stop()
    if ($script:copia -ne $null) { Restore-Partida $script:copia; $estado.Text = 'Juego cerrado. Partida guardada restaurada.' }
    else { $estado.Text = 'Juego cerrado. (La partida no estaba protegida.)' }
    $script:proc = $null
    foreach ($x in $botones) { $x.Enabled = $true }
  }
})
$f.Add_FormClosing({
  if ($script:proc -and -not $script:proc.HasExited) {
    [System.Windows.Forms.MessageBox]::Show('Cierra antes el juego, para que pueda dejar la partida como estaba.', 'Probar minijuegos') | Out-Null
    $_.Cancel = $true
  }
})
if ($Captura) { $f.Add_Shown({ $bm = New-Object System.Drawing.Bitmap $f.Width, $f.Height; $f.DrawToBitmap($bm, (New-Object System.Drawing.Rectangle 0,0,$f.Width,$f.Height)); $bm.Save($Captura); $f.Close() }) }
[void]$f.ShowDialog()

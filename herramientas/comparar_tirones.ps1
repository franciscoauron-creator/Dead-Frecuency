# Compara tirones entre variantes (05-12-2026). Compila (si -Build) en Build\WindowsProbe para no pisar Build\Windows,
# y pasa cada prueba con cada variante de argumentos. Resultados en Pruebas_dev\<variante>_<prueba>\player.log ([FPS]).
param([string[]]$Solo = @('mandos','n1_controles','n5_onair','intro'), [string[]]$Variantes = @('base'), [switch]$Build)
$proj = 'D:\Juego de cloud\dead-frequency-unity'
$exe = "$proj\Build\WindowsProbe\DeadFrequencyUnity.exe"
if ($Build) {
  $u = 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe'
  $log = "$proj\Logs\hdrp\probe_build.log"
  Start-Process -Wait -FilePath $u -ArgumentList '-batchmode','-quit','-projectPath',"`"$proj`"",'-executeMethod','DeadFrequencyBuild.BuildWindows','-dfbuildout','Build/WindowsProbe','-logFile',"`"$log`""
  Select-String -Path $log -Pattern 'error CS|^\[DF\] Build' | Select -First 20 | % Line
}
$runs = @{
  'mandos' = @('-dfmode','mandos'); 'n1_controles' = @('-dfmode','controles'); 'n2_noche' = @('-dfnight','2','-dfmode','noche')
  'n5_onair' = @('-dfmode','onair'); 'intro' = @('-dfintro','{d}'); 'n4_noche' = @('-dfnight','4','-dfmode','noche')
}
$extra = @{ 'base' = @(); 'sincache' = @('-dfnoshadowcache'); 'sindlss' = @('-dfnodlss'); 'ninguno' = @('-dfnoshadowcache','-dfnodlss'); 'sinpso' = @('-dfnopso') }
foreach ($v in $Variantes) {
  foreach ($n in $Solo) {
    $d = Join-Path "$proj\Pruebas_dev" "${v}_$n"
    New-Item -ItemType Directory -Force $d | Out-Null
    Remove-Item "$d\estado.txt" -ErrorAction SilentlyContinue
    $a = $runs[$n]
    $shot = if ($a -contains '{d}') { @() } else { @('-dfshot',"`"$d`"") }
    $args = @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-dfmute') + $extra[$v] + $shot + @('-logFile',"`"$d\player.log`"") + ($a | ForEach-Object { if ($_ -eq '{d}') { "`"$d`"" } else { $_ } })
    $p = Start-Process -FilePath $exe -ArgumentList $args -PassThru
    if (-not $p.WaitForExit(420000)) { $p.Kill(); "${v} ${n}: TIMEOUT" }
    $res = Get-Content "$d\estado.txt" -ErrorAction SilentlyContinue
    "${v} ${n}: PASS=$(($res | Select-String '^PASS  ').Count) FAIL=$(($res | Select-String '^FAIL  ').Count)"
    Select-String -Path "$d\player.log" -Pattern '^\[FPS\]' -ErrorAction SilentlyContinue | ForEach-Object { "   $($_.Line)" }
  }
}

param([string]$tag = 'v1', [switch]$NoBuild, [string[]]$Modes = @('coroscare_abierta'))   # por defecto solo la puerta abierta
$s = 'D:\Juego de cloud\herramientas'
if (-not $NoBuild) { & "$s\u.ps1" -Methods 'DeadFrequencyBuild.BuildWindows' }
$exe = 'D:\Juego de cloud\dead-frequency-unity\Build\Windows\DeadFrequencyUnity.exe'
foreach ($m in $Modes) {
  $d = "D:\Juego de cloud\dead-frequency-unity\Pruebas_integracion\$($m)_$tag"
  New-Item -ItemType Directory -Force $d | Out-Null
  $p = Start-Process -FilePath $exe -ArgumentList @('-screen-fullscreen','0','-screen-width','1280','-screen-height','720','-dfmute','-dfshot',"`"$d`"",'-logFile',"`"$d\player.log`"",'-dfmode',$m,'-dfnight','4') -PassThru
  if (-not $p.WaitForExit(420000)) { $p.Kill(); "$m TIMEOUT" }
  "$m : " + ((Get-Content "$d\estado.txt" -ErrorAction SilentlyContinue | Select-String 'pruebas:|errores|coroscare') -join ' | ')
  Select-String -Path "$d\player.log" -Pattern 'Exception|NullReference' | Select-Object -First 5 | % { $_.Line }
}

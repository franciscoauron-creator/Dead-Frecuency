param([string[]]$Methods, [string]$Tag = 'run')
# Lanza Unity en batchmode una vez por método y resume el log.
$proj = 'D:\Juego de cloud\dead-frequency-unity'
$u = 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe'
foreach ($m in $Methods) {
  $log = "$proj\Logs\hdrp\${Tag}_$m.log"
  $s = Get-Date
  Start-Process -Wait -FilePath $u -ArgumentList '-batchmode','-quit','-projectPath',"`"$proj`"",'-executeMethod',$m,'-logFile',"`"$log`""
  "== $m  ($([int]((Get-Date)-$s).TotalSeconds) s)"
  Select-String -Path $log -Pattern 'error CS|^\[DF|\[Menu|\[Story|Exception|Shader error|Scripts have compiler|Exiting batchmode|executeMethod.*fail|Aborting' | Select -First 50 | % Line
}

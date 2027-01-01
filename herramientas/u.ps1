param([string[]]$Methods, [string]$Tag = 'run', [string]$Proyecto = '')
# Lanza Unity en batchmode una vez por metodo y resume el log. Por defecto, en el proyecto de esta misma copia del repositorio.
if (-not $Proyecto) { $Proyecto = Join-Path (Split-Path $PSScriptRoot) 'dead-frequency-unity' }
$proj = $Proyecto
New-Item -ItemType Directory -Force "$proj\Logs\hdrp" | Out-Null
$u = 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Unity.exe'
"Proyecto: $proj"
foreach ($m in $Methods) {
  $log = "$proj\Logs\hdrp\${Tag}_$m.log"
  $s = Get-Date
  Start-Process -Wait -FilePath $u -ArgumentList '-batchmode','-quit','-projectPath',"`"$proj`"",'-executeMethod',$m,'-logFile',"`"$log`""
  "== $m  ($([int]((Get-Date)-$s).TotalSeconds) s)"
  Select-String -Path $log -Pattern 'error CS|^\[DF|\[Menu|\[Story|Exception|Shader error|Scripts have compiler|Exiting batchmode|executeMethod|could not be found|Aborting' | Select -First 50 | % Line
}

# compilar_rapido.ps1 — compila SOLO los scripts del juego (segundos) y los mete en una copia del ejecutable de pruebas.
# Sirve mientras no cambien escenas, modelos, materiales ni sonidos (para eso, DeadFrequencyBuild.BuildWindows).
#   compilar_rapido.ps1                 -> comprueba que compila y actualiza Build\WindowsRapido
#   compilar_rapido.ps1 -SoloComprobar  -> solo errores
param([switch]$SoloComprobar, [string]$Base = 'D:\Juego de cloud\dead-frequency-unity\Build\WindowsProbador', [string]$Destino = 'D:\Juego de cloud\dead-frequency-unity\Build\WindowsRapido', [string]$Fuente = '')
$proj = 'D:\Juego de cloud\dead-frequency-unity'
$ud = 'C:\Program Files\Unity\Hub\Editor\6000.6.8f1\Editor\Data'
$dotnet = "$ud\DotNetSdk\dotnet.exe"
$csc = Get-ChildItem "$ud\DotNetSdk" -Recurse -Filter csc.dll -ErrorAction SilentlyContinue | Select-Object -First 1 -ExpandProperty FullName
$rsp = Get-ChildItem "$proj\Library\Bee\artifacts\*P.dag\Assembly-CSharp.rsp" | Sort-Object LastWriteTime | Select-Object -Last 1
if (-not $csc -or -not $rsp) { Write-Host 'Falta el compilador o el .rsp (compila antes una vez con Unity).'; exit 1 }
$out = "$proj\Temp_rapido"; New-Item -ItemType Directory -Force $out | Out-Null
# mismo .rsp que usa Unity, con la lista de .cs al día y otra salida
$lines = Get-Content $rsp.FullName | Where-Object { $_ -notmatch '^"?Assets/.*\.cs"?$' -and $_ -notmatch '^[-/](out|refout|pdb):' }
if (-not $Fuente) { $Fuente = "$proj\Assets\Scripts" }   # -Fuente: otra copia de Assets\Scripts (p. ej. la de git, si otro hilo tiene cambios a medias)
$cs = Get-ChildItem $Fuente -Recurse -Filter *.cs | Where-Object { $_.Extension -eq '.cs' -and $_.FullName -notmatch '\\Editor\\' } | ForEach-Object { '"' + $_.FullName + '"' }
$otros = Get-Content $rsp.FullName | Where-Object { $_ -match '^"?Assets/.*\.cs"?$' -and $_ -notmatch '^"?Assets/Scripts/' }
($lines + $otros + $cs + "-out:`"$out\Assembly-CSharp.dll`"") | Set-Content "$out\juego.rsp" -Encoding UTF8
Push-Location $proj
try { $r = & $dotnet exec $csc /nostdlib /noconfig "@$out\juego.rsp" } finally { Pop-Location }
$err = @($r | Select-String 'error CS')
$err | Select-Object -First 30 | ForEach-Object { Write-Host $_ }
if ($LASTEXITCODE -ne 0) { Write-Host "NO COMPILA ($($err.Count) errores)"; $r | Select-Object -First 5; exit 1 }
Write-Host 'Compila.'
if ($SoloComprobar) { exit 0 }
if (-not (Test-Path "$Destino\DeadFrequencyUnity.exe")) { robocopy $Base $Destino /E /NFL /NDL /NJH /NJS /NP | Out-Null }
Copy-Item "$out\Assembly-CSharp.dll" "$Destino\DeadFrequencyUnity_Data\Managed\Assembly-CSharp.dll" -Force
# los métodos de arranque nuevos se apuntan en RuntimeInitializeOnLoads.json (lo hace Unity al compilar de verdad)
$j = "$Destino\DeadFrequencyUnity_Data\RuntimeInitializeOnLoads.json"
$o = Get-Content $j -Raw | ConvertFrom-Json
if (-not ($o.root | Where-Object { $_.className -eq 'Probador' })) {
  $m = $o.root | Where-Object { $_.assemblyName -eq 'Assembly-CSharp' -and $_.loadTypes -eq 0 } | Select-Object -First 1
  $n = $m.PSObject.Copy(); $n.nameSpace = 'DeadFrequency'; $n.className = 'Probador'; $n.methodName = 'Boot'
  $o.root += $n
  [IO.File]::WriteAllText($j, ($o | ConvertTo-Json -Depth 6 -Compress))
}
Write-Host "Listo: $Destino"
exit 0

# Copia a Unity la estación exportada por build_art.py (modo export_unity) desde una carpeta temporal.
# NO abre Unity ni el juego. Pasos posteriores (los lanza el coordinador):
#   & 'D:\Juego de cloud\herramientas\u.ps1' -Methods 'DeadFrequencyBuild.SetupAll','DFWalkCheck.Run','DeadFrequencyBuild.BuildWindows'
#   & 'D:\Juego de cloud\herramientas\run_tests.ps1'
#
# Uso:
#   & 'D:\Juego de cloud\herramientas\mapa_v2_copiar_a_unity.ps1' -Export '<carpeta>\unity_prep'      (comprueba y copia)
#   & 'D:\Juego de cloud\herramientas\mapa_v2_copiar_a_unity.ps1' -Export '<carpeta>\unity_prep' -DryRun
#
# Qué hace:
#   1) Copia de seguridad de Assets\Station (fbx + json + .meta) en herramientas\backup_mapa\unity_Station_<fecha>.
#   2) Re-fusiona los unity_items del Locutor (blender\assets\char_locutor_v2\materiales.json) en el materiales.json
#      exportado (quitando antes los locutor_v2*), como en el pipeline del traspaso.
#   3) Copia estacion.fbx + materiales.json a Assets\Station y Textures\{UV,Baked,PBR,PHExtra} a Assets\Textures
#      (solo añade/actualiza; no borra nada en Unity).
#   DecalPrefixes: no hace falta tocar DeadFrequencyLook.cs (los decals nuevos usan materiales decal_*).
param([Parameter(Mandatory = $true)][string]$Export, [switch]$DryRun)
$ErrorActionPreference = 'Stop'
$unity = 'D:\Juego de cloud\dead-frequency-unity\Assets'
$src = Join-Path $Export 'Assets'
$py = Join-Path $PSScriptRoot 'blender5\blender-5.3.0-windows-x64\5.3\python\bin\python.exe'
$loc = 'D:\Juego de cloud\dead-frequency-web\blender\assets\char_locutor_v2\materiales.json'
foreach ($p in "$src\Station\estacion.fbx", "$src\Station\materiales.json", "$src\Textures", $loc, $py) {
  if (-not (Test-Path $p)) { throw "Falta: $p" }
}
# 2) Fusión del Locutor (en una copia: materiales_unity.json junto al exportado).
$merged = Join-Path $src 'Station\materiales_unity.json'
& $py -I -c @"
import json, sys
src, loc, out = sys.argv[1:4]
d = json.load(open(src, encoding='utf-8'))
items = [i for i in d['items'] if not i['name'].startswith('locutor_v2')]
extra = json.load(open(loc, encoding='utf-8'))['unity_items']
items += extra
json.dump({'items': items}, open(out, 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
print('materiales:', len(items), '(Locutor:', len(extra), ')')
"@ "$src\Station\materiales.json" $loc $merged
if ($LASTEXITCODE -ne 0) { throw 'Fallo al fusionar el Locutor' }
if ($DryRun) { "DryRun: listo para copiar desde $src"; return }
# 1) Copia de seguridad de lo que hay ahora en Unity.
$bk = Join-Path $PSScriptRoot ("backup_mapa\unity_Station_" + (Get-Date -Format 'yyyyMMdd_HHmm'))
New-Item -ItemType Directory -Force $bk | Out-Null
Copy-Item "$unity\Station\*" $bk -Force
"Copia de seguridad de Assets\Station en $bk"
# 3) Copia.
Copy-Item "$src\Station\estacion.fbx" "$unity\Station\estacion.fbx" -Force
Copy-Item $merged "$unity\Station\materiales.json" -Force
foreach ($d in 'UV', 'Baked', 'PBR', 'PHExtra') {
  if (Test-Path "$src\Textures\$d") {
    robocopy "$src\Textures\$d" "$unity\Textures\$d" /E /NJH /NJS /NP /NFL /NDL | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "robocopy falló en Textures\$d ($LASTEXITCODE)" }
  }
}
"Copiado a $unity (Station + Textures). Siguiente: SetupAll, DFWalkCheck.Run, BuildWindows y run_tests."

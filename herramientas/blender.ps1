# Punto único para llamar a Blender en el proyecto (Blender 5.x portable).
# Ruta: $env:DF_BLENDER si está definida; si no, la portable de herramientas\blender5.
# Respaldo (no se usa por defecto): C:\Program Files\Blender Foundation\Blender 4.5\blender.exe
#
# Uso:
#   & 'D:\Juego de cloud\herramientas\blender.ps1'                       -> devuelve la ruta de blender.exe
#   & 'D:\Juego de cloud\herramientas\blender.ps1' -b -P script.py '--' a b -> ejecuta Blender con esos argumentos
#       OJO: dentro de PowerShell el separador va ENTRECOMILLADO ('--'); sin comillas PowerShell se lo come.
#   powershell -File 'D:\Juego de cloud\herramientas\blender.ps1' -b -P script.py -- a b   (desde cmd/.bat: -- sin comillas)
#   $b = & 'D:\Juego de cloud\herramientas\blender.ps1'; & $b -b -P script.py -- a b      (forma más segura)
$ErrorActionPreference = 'Stop'
$exe = $env:DF_BLENDER
if (-not $exe) {
  $exe = Join-Path $PSScriptRoot 'blender5\blender-5.3.0-windows-x64\blender.exe'
  if (-not (Test-Path $exe)) {
    # Otra 5.x portable descomprimida en herramientas\blender5\
    $cand = Get-ChildItem (Join-Path $PSScriptRoot 'blender5') -Filter blender.exe -Recurse -Depth 1 -ErrorAction SilentlyContinue |
      Sort-Object FullName -Descending | Select-Object -First 1
    if ($cand) { $exe = $cand.FullName }
  }
}
if (-not (Test-Path $exe)) { throw "No se encuentra Blender: '$exe' (define `$env:DF_BLENDER o descomprime Blender 5 en herramientas\blender5)" }
if ($args.Count -eq 0) { return $exe }
& $exe @args
exit $LASTEXITCODE

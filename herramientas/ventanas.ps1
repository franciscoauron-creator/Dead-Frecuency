# ventanas.ps1 — reparte las ventanas de las pruebas por la pantalla principal, cada una en su hueco y sin taparse (30-12-2026, fran).
# Lo usan run_tests.ps1 y probador.ps1. No quita el foco ni vuelve a mover una ventana pasados 30 s (por si fran la cambia de sitio).
Add-Type -AssemblyName System.Windows.Forms
if (-not ('DFVentana' -as [type])) {
  Add-Type @'
using System; using System.Runtime.InteropServices;
public class DFVentana {
  [StructLayout(LayoutKind.Sequential)] public struct R { public int L, T, Rt, B; }
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out R r);
  [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr d, int x, int y, int w, int a, uint f);
}
'@
}
$null = [DFVentana]::SetProcessDPIAware()
function Get-Reparto([int]$n) {   # cuántas columnas y filas, y el tamaño del juego que cabe en cada hueco (16:9, 1280 como mucho)
  $a = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea; $n = [Math]::Max(1, $n)
  $c = [int][Math]::Ceiling([Math]::Sqrt($n)); $f = [int][Math]::Ceiling($n / $c); $w = [int][Math]::Floor($a.Width / $c); $h = [int][Math]::Floor($a.Height / $f)
  $g = [int]([Math]::Floor([Math]::Min(1280, [Math]::Min($w, ($h - 40) * 16 / 9)) / 64) * 64)
  return @{ x = $a.X; y = $a.Y; c = $c; w = $w; h = $h; ancho = $g; alto = [int]($g * 9 / 16) }
}
function Set-Hueco($rep, $e) {   # $e: p (proceso), t (cuándo se abrió), h (hueco)
  if (((Get-Date) - $e.t).TotalSeconds -gt 30 -or $e.p.HasExited) { return }
  $e.p.Refresh(); $v = $e.p.MainWindowHandle; if ($v -eq [IntPtr]::Zero) { return }
  $r = New-Object DFVentana+R; $null = [DFVentana]::GetWindowRect($v, [ref]$r)
  $x = $rep.x + ($e.h % $rep.c) * $rep.w + [Math]::Max(0, [int](($rep.w - ($r.Rt - $r.L)) / 2)); $y = $rep.y + [int][Math]::Floor($e.h / $rep.c) * $rep.h
  if ($r.L -ne $x -or $r.T -ne $y) { $null = [DFVentana]::SetWindowPos($v, [IntPtr]::Zero, $x, $y, 0, 0, 0x15) }   # sin cambiar tamaño, orden ni foco
}
function Get-HuecoLibre($vivas) { $h = 0; while (@($vivas | Where-Object { $_.h -eq $h }).Count) { $h++ }; return $h }

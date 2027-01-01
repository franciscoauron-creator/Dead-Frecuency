// Prueba de «Kila y la miel» fuera de Unity: un bot juega los tres bosques (con teclas y solo con ratón), se deja coger, mira al señor
// para que se pare, y se guardan imágenes (.ppm) y todos los sonidos (.wav). Sale con el número de fallos.
// Desde esta carpeta: dotnet run -c Release -- CARPETA_DE_SALIDA [SEMILLAS]
using System; using System.IO; using System.Diagnostics; using DeadFrequency; using J = DeadFrequency.KilaBosqueJuego;
static class Prueba
{
    static int mal; static string o; static byte[] d;
    static void Ve(string q, bool ok) { if (!ok) mal++; Console.WriteLine((ok ? "PASS  " : "FAIL  ") + q); }
    static void Foto(J j, string n) { j.Pinta(); using var f = File.Create(Path.Combine(o, n + ".ppm")); f.Write(System.Text.Encoding.ASCII.GetBytes("P6 320 240 255\n")); for (int y = 239; y >= 0; y--) for (int x = 0; x < 320; x++) f.Write(j.Imagen, (y * 320 + x) * 4, 3); }
    static void Wav(string n, float[] s) { using var w = new BinaryWriter(File.Create(Path.Combine(o, n + ".wav"))); int l = s.Length * 2, hz = KilaBosqueSonido.Hz; w.Write("RIFF".ToCharArray()); w.Write(36 + l); w.Write("WAVEfmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(hz); w.Write(hz * 2); w.Write((short)2); w.Write((short)16); w.Write("data".ToCharArray()); w.Write(l); foreach (var x in s) w.Write((short)(Math.Clamp(x, -1f, 1f) * 32767)); }
    static J Nuevo(int lv, int sem) { var j = new J(d, lv, sem); for (int i = 0; i < 50; i++) j.Paso(1 / 60f, 0, 0, false, false); j.Paso(1 / 60f, 0, 0, true, true); return j; }
    static float Juega(J j, bool raton, float dt) { float t = 0; while (!j.Terminado && t < 400) { float vx = 0, vy = 0; if (j.fase == J.Fase.Juego) j.Bot(out vx, out vy); if (raton) { j.Pinta(); j.Paso(dt, j.kx - j.camX + vx * 60, j.ky - 14 - j.camY + vy * 60, false, vx != 0 || vy != 0); } else j.Paso(dt, 0, 0, false, false, vx, vy); t += dt; } return t; }
    static int Main(string[] a)
    {
        o = a[0]; Directory.CreateDirectory(o); int sem = a.Length > 1 ? int.Parse(a[1]) : 3; var r = Directory.GetCurrentDirectory(); while (!Directory.Exists(Path.Combine(r, "dead-frequency-unity"))) r = Path.GetDirectoryName(r); d = File.ReadAllBytes(Path.Combine(r, "dead-frequency-unity/Assets/Resources/UI/KilaBosque/dibujos.bytes"));
        for (int lv = 0; lv < 3; lv++) for (int s = 1; s <= sem; s++) { var j = Nuevo(lv, s); float t = Juega(j, false, 1 / 60f); Ve($"bosque {lv}, semilla {s}: tarro en {j.tarro.sitio} y vuelta a casa en {t:0} s, cogida {j.Veces} veces", j.Terminado); }
        for (int lv = 0; lv < 3; lv++) { var j = Nuevo(lv, 50); float t = Juega(j, true, 1 / 30f); Ve($"bosque {lv}, solo con ratón y a 30 imágenes por segundo: {t:0} s, cogida {j.Veces}", j.Terminado); if (!j.Terminado) Console.WriteLine($"   en {j.kx / 16:0.0},{j.ky / 16:0.0} tarro {j.Tiene}"); }
        {   // dejarse coger con un tarro
            var j = Nuevo(2, 3); while (!j.Tiene) { j.Bot(out var vx, out var vy); j.Paso(1 / 60f, 0, 0, false, false, vx, vy); } while (j.fase != J.Fase.Juego) j.Paso(1 / 60f, 0, 0, false, false); float x0 = j.kx, y0 = j.ky; float t = 0;
            for (float q = 0; q < 1.5f; q += 1 / 60f) { j.Bot(out var vx, out var vy); j.Paso(1 / 60f, 0, 0, false, false, vx, vy); } bool foto = false;
            while (j.fase != J.Fase.Cogida && t < 90) { if (j.locEsta && j.Mira(j.lx, j.ly)) { float dx = j.kx - j.lx, dy = j.ky - j.ly; j.Paso(1 / 60f, 160 + Math.Sign(dx) * (Math.Abs(dx) > Math.Abs(dy) ? 10 : 0), 0, false, false); j.dir = Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? 2 : 3 : dy > 0 ? 0 : 1; } else j.Paso(1 / 60f, 0, 0, false, false); if (!foto && j.Peligro > .75f) { foto = true; Foto(j, "cerca"); } t += 1 / 60f; }
            Ve($"quieta y de espaldas, la coge a los {t:0} s", j.fase == J.Fase.Cogida); for (int i = 0; i < 70; i++) j.Paso(1 / 60f, 0, 0, false, false); Foto(j, "cogida"); while (j.fase == J.Fase.Cogida) j.Paso(1 / 60f, 0, 0, false, false); Ve("vuelve al sitio del tarro y lo conserva", j.Tiene && Math.Abs(j.kx - x0) < 1 && Math.Abs(j.ky - y0) < 1);
        }
        {   // la puerta sin tarro, y la entrada con él
            var j = Nuevo(0, 2); for (int i = 0; i < 150; i++) j.Paso(1 / 60f, 0, 0, false, false, 0, -1); Ve("sin el tarro, la casa no se abre", j.fase == J.Fase.Juego); Foto(j, "puerta_sin"); bool una = false;
            while (j.fase != J.Fase.Casa && j.Jugado < 200) { j.Bot(out var vx, out var vy); j.Paso(1 / 60f, 0, 0, false, false, vx, vy); if (!una && j.Tiene && j.fase == J.Fase.Juego && j.Jugado % 9 < 1 / 30f) { una = true; Foto(j, "vuelta"); } } foreach (var q in new[] { .3f, 1.2f, 2.5f }) { while (j.faseT < q) j.Paso(1 / 60f, 0, 0, false, false); Foto(j, "casa_" + (int)(q * 10)); } while (j.fase == J.Fase.Casa) j.Paso(1 / 60f, 0, 0, false, false); while (j.Visibles < 3) j.Paso(1 / 60f, 0, 0, false, false); Foto(j, "numero"); Ve("con él, entra y salen los números", j.fase == J.Fase.Fin);
        }
        {   // mirarlo: no avanza
            var j = Nuevo(2, 4); for (float q = 0; q < 60 && !(j.locEsta && j.Peligro > .3f); q += 1 / 60f) j.Paso(1 / 60f, 0, 0, false, false); float dx = j.lx - j.kx, dy = j.ly - j.ky; j.dir = Math.Abs(dx) > Math.Abs(dy) ? dx > 0 ? 2 : 3 : dy > 0 ? 0 : 1; j.Paso(1 / 60f, 0, 0, false, false); float lx = j.lx, ly = j.ly; for (int i = 0; i < 300; i++) j.Paso(1 / 60f, 0, 0, false, false); Ve("si Kila lo mira, no se mueve", j.locEsta && j.lx == lx && j.ly == ly); Foto(j, "mirado");
        }
        for (int m = 0; m < 3; m++) { var w = Stopwatch.StartNew(); var k = KilaBosqueSonido.Todo(m); long ms = w.ElapsedMilliseconds; bool ok = true; foreach (var p in k) { float pico = 0; foreach (var x in p.Value) { if (float.IsNaN(x)) ok = false; pico = Math.Max(pico, Math.Abs(x)); } ok &= pico > .1f && pico <= 1f; if (m == 2 || p.Key == "musica" || p.Key == "fondo") Wav((p.Key == "musica" || p.Key == "fondo" ? m + "_" : "") + p.Key, p.Value); } Ve($"sonidos del bosque {m}: {k.Count}, en {ms} ms", ok); }
        return mal;
    }
}

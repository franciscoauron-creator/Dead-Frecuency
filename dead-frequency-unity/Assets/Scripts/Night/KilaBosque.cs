// «Kila y la miel» dentro de KILOS (1-1-2027, fran): el minijuego de donde salen los tres números del sótano, uno por noche (6, 7 y 8).
// Aquí está lo que lo une a Unity: la imagen, el ratón, el sonido y la bandera que queda en la partida. El juego es KilaBosqueJuego.cs.
// · No es obligatorio: las noches se acaban sin él, pero sin los tres números sale el final malo (Flow.EndingId).
// · Mientras se juega, la noche está parada (Time.timeScale 0): ni el Locutor ni nadie viene. Por eso aquí todo va con el tiempo de verdad.
// · Se sale como del ordenador, con un clic en la franja de arriba, y al volver se sigue donde se dejó. Menos cuando Kila entra en casa con
//   el tarro: entonces todo se queda a oscuras, salen los números y no se puede salir hasta que se van (Encerrado).
// · El número no se apunta solo: lo escribe el jugador en la libreta. Si se le pasa, puede volver a jugar.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace DeadFrequency
{
    public class KilaBosque : MonoBehaviour
    {
        /// <summary>Qué bosque hay en el ordenador de cada noche y qué bandera deja.</summary>
        public static readonly (int noche, int bosque, string bandera)[] Noches = { (6, 0, "coro_baja"), (7, 1, "coro_media"), (8, 2, "coro_alta") };

        public KilaBosqueJuego Juego { get; private set; }
        public bool Abierto { get; private set; }
        /// <summary>Kila ya ha entrado en casa: la pantalla a oscuras y los números. No se sale hasta que acaba.</summary>
        public bool Encerrado => Abierto && Juego != null && (Juego.fase == KilaBosqueJuego.Fase.Casa || Juego.fase == KilaBosqueJuego.Fase.Fin);
        /// <summary>Solo lo negro: la sala entera se queda a oscuras.</summary>
        public bool Negro => Abierto && Juego != null && Juego.fase == KilaBosqueJuego.Fase.Fin;
        public bool Conseguido { get; private set; }
        public Action AlConseguir;
        public static KilaBosque Actual { get; private set; }
        /// <summary>Con los números en pantalla no se puede abrir la libreta: hay que acordarse.</summary>
        public static bool SinLibreta => Actual != null && Actual.Encerrado;
        /// <summary>En la noche 8 se anda con WASD; en las demás, solo ratón.</summary>
        public bool ConTeclas;
        /// <summary>Solo pruebas: juega el bot. </summary>
        internal bool DebugBot;
        internal static int? DebugSemilla;

        int bosque; string bandera; static byte[] dibujos;
        Texture2D chica; public RenderTexture Imagen { get; private set; }
        Task<Dictionary<string, float[]>> haciendo; readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        AudioSource musica, fondo, abejas, portadora, golpes; AudioSource[] todas; bool pausado;
        Vector2 raton; bool pulsa, sigue; float pintaEn, escala = 1f;

        /// <summary>El de esa noche, o null si no tiene.</summary>
        public static KilaBosque Pon(GameObject host, int noche)
        {
            foreach (var n in Noches) if (n.noche == noche) { var k = host.AddComponent<KilaBosque>(); k.bosque = n.bosque; k.bandera = n.bandera; k.ConTeclas = noche == 8; k.Prepara(); return k; }
            return null;
        }
        static byte[] Dibujos { get { if (dibujos == null) { var t = Resources.Load<TextAsset>("UI/KilaBosque/dibujos"); if (t == null) Debug.LogError("[Bosque] faltan los dibujos (Resources/UI/KilaBosque)"); else dibujos = t.bytes; } return dibujos; } }

        void Prepara()
        {
            Actual = this; int b = bosque; haciendo = Task.Run(() => KilaBosqueSonido.Todo(b));
            AudioSource F(bool loop) { var s = StationFind.MakeSource(gameObject, 0f, loop); s.ignoreListenerPause = true; return s; }
            musica = F(true); fondo = F(true); abejas = F(true); portadora = F(true); golpes = F(false); todas = new[] { musica, fondo, abejas, portadora, golpes };
        }
        void Recoge()
        {
            if (haciendo == null || !haciendo.IsCompleted) return; var h = haciendo; haciendo = null; if (h.IsFaulted) { Debug.LogError("[Bosque] sonido: " + h.Exception); return; }
            foreach (var p in h.Result) { var c = AudioClip.Create("bosque_" + p.Key, p.Value.Length, 1, KilaBosqueSonido.Hz, false); c.SetData(p.Value, 0); clips[p.Key] = c; }
            void Bucle(AudioSource s, string q) { if (clips.TryGetValue(q, out var c)) { s.clip = c; s.volume = 0f; if (Abierto) s.Play(); } }
            Bucle(musica, "musica"); Bucle(fondo, "fondo"); Bucle(abejas, "abejas"); Bucle(portadora, "portadora");
        }

        // ------------------------------------------------------------------ Abrir y cerrar
        public void Abre()
        {
            if (Abierto || Dibujos == null) return;
            if (Juego == null || Juego.Terminado) { int antes = 0; foreach (var n in Noches) { if (n.bandera == bandera) break; if (Flow.Active && Flow.HasFlag(n.bandera)) antes++; } Juego = new KilaBosqueJuego(Dibujos, bosque, DebugSemilla ?? UnityEngine.Random.Range(1, 1000000), antes); }
            if (chica == null) chica = new Texture2D(KilaBosqueJuego.An, KilaBosqueJuego.Al, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "bosque" };
            if (Imagen == null) { Imagen = new RenderTexture(KilaBosqueJuego.An * 4, KilaBosqueJuego.Al * 4, 0, RenderTextureFormat.ARGB32) { name = "bosque_x4", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; Imagen.Create(); }
            Abierto = true; escala = Time.timeScale > 0f ? Time.timeScale : 1f; pulsa = sigue = false; pausado = false; Para(); Recoge(); foreach (var s in todas) if (s.clip != null) s.Play(); Pinta();
        }
        /// <summary>Se deja como está y la noche sigue.</summary>
        public void Cierra()
        {
            if (!Abierto) return; Abierto = false; foreach (var s in todas) if (s != null) s.Stop();
            if (!PauseMenu.Paused) { Time.timeScale = escala; AudioListener.pause = false; }
        }
        static void Para() { Time.timeScale = 0f; AudioListener.pause = true; }
        void OnDisable() => Cierra();
        void OnDestroy() { Cierra(); if (Actual == this) Actual = null; if (Imagen != null) Imagen.Release(); if (chica != null) Destroy(chica); foreach (var c in clips.Values) Destroy(c); }

        // ------------------------------------------------------------------ Cada fotograma
        /// <summary>Dónde está el ratón, en la imagen de KILOS (1024 x 768).</summary>
        public void Raton(Vector2 p, bool clic, bool baja) { raton = new Vector2(p.x * KilaBosqueJuego.An / Kilos.An, p.y * KilaBosqueJuego.Al / Kilos.Al); pulsa |= clic; sigue = baja; }

        void Update()
        {
            Recoge(); if (!Abierto) return;
            bool quieto = PauseMenu.Paused || CodeNotebook.IsOpen; if (quieto != pausado) { pausado = quieto; foreach (var s in todas) if (quieto) s.Pause(); else s.UnPause(); }
            if (quieto) { pulsa = sigue = false; if (!PauseMenu.Paused) Para(); return; }
            Para(); float dt = Time.unscaledDeltaTime, x = 0f, y = 0f; if (ConTeclas) { x = Input.GetAxisRaw("Horizontal"); y = -Input.GetAxisRaw("Vertical"); }
            if (DebugBot) { pulsa = Juego.fase == KilaBosqueJuego.Fase.Titulo; if (Juego.fase == KilaBosqueJuego.Fase.Juego) Juego.Bot(out x, out y); }
            Juego.Paso(dt, raton.x, raton.y, pulsa, sigue, x, y); pulsa = false; Suena(dt);
            if (Juego.Terminado) { Acaba(); return; }
            pintaEn -= dt; if (pintaEn <= 0f) { pintaEn = Mathf.Max(0f, pintaEn + 1f / 60f); Pinta(); }
        }
        void Pinta() { Juego.Pinta(); chica.LoadRawTextureData(Juego.Imagen); chica.Apply(false); Graphics.Blit(chica, Imagen); }

        void Acaba()
        {
            Conseguido = true; if (Flow.Active && !AutoShot.Active) Flow.SetFlag(bandera);
            Cierra(); if (clips.TryGetValue("sale", out var c)) golpes.PlayOneShot(c, 0.8f); AlConseguir?.Invoke();
        }

        void Suena(float dt)
        {
            var f = Juego.fase; bool fin = f == KilaBosqueJuego.Fase.Fin, casa = f == KilaBosqueJuego.Fase.Casa, cogida = f == KilaBosqueJuego.Fase.Cogida, juega = f == KilaBosqueJuego.Fase.Juego;
            foreach (var q in Juego.Suena) if (clips.TryGetValue(q, out var c)) golpes.PlayOneShot(c, q == "paso" ? 0.5f : q == "pisa" ? 0.35f + 0.6f * Juego.Peligro : 0.9f);
            Juego.Suena.Clear(); float m = GameSettings.Music, pel = Juego.Peligro;
            void V(AudioSource s, float v, float k) => s.volume = Mathf.MoveTowards(s.volume, v, dt * k);
            V(musica, fin || casa || cogida ? 0f : m * (f == KilaBosqueJuego.Fase.Tarro ? 0.12f : 0.6f * (1f - 0.9f * pel)), fin || casa || cogida ? 3f : 0.8f);
            V(fondo, fin ? 0f : f == KilaBosqueJuego.Fase.Titulo ? 0.25f : 0.6f, fin ? 4f : 0.8f);
            V(abejas, juega ? 0.35f * Juego.Zumbido * Juego.Zumbido : 0f, 1.5f); V(portadora, juega ? 0.8f * pel * pel : 0f, juega ? 1.6f : 5f);
        }

        /// <summary>Para las pruebas de las noches 6 y 7: el bot lo juega entero en el ordenador de esa noche.</summary>
        internal static System.Collections.IEnumerator Prueba(Kilos k, Action<string, bool> check, Action<string> foto)
        {
            System.Collections.IEnumerator Real(Func<bool> ok, float max) { for (float t = Time.realtimeSinceStartup; Time.realtimeSinceStartup - t < max && !ok(); ) yield return null; }
            var b = k.Bosque; check("el ordenador tiene el minijuego de Kila", b != null); if (b == null) yield break; float reloj = Time.time;
            k.AbreYa(k.Miel); yield return Real(() => false, 1f); check("se abre y la noche se para", k.Jugando && Time.timeScale == 0f); foto("bosque_titulo"); yield return Real(() => false, 0.5f);
            b.DebugBot = true; yield return Real(() => b.Juego.Tiene, 120f); check("el bot encuentra el tarro", b.Juego.Tiene); yield return Real(() => b.Encerrado, 150f); check("y lo lleva a casa", b.Encerrado);
            yield return Real(() => b.Juego.Visibles == b.Juego.niv.numero.Length, 15f); yield return Real(() => false, 0.3f); foto("bosque_numero"); yield return Real(() => !k.Jugando, 8f); b.DebugBot = false;
            check("sale el " + b.Juego.niv.numero + " y todo vuelve a la normalidad", b.Conseguido && !k.Jugando && Time.timeScale > 0f && (DFTestMute.Mudo || !AudioListener.pause) && Time.time - reloj < 1f);
        }

        // ------------------------------------------------------------------ El icono del escritorio
        static Texture2D icono;
        /// <summary>La cabeza de Kila, del mismo dibujo del juego.</summary>
        public static Texture2D Icono
        {
            get
            {
                if (icono != null || Dibujos == null) return icono; var b = KilaBosqueJuego.Dibujo(Dibujos, "kila_abajo_0", out int w, out int h); const int n = 32; var d = new byte[n * n * 4]; int x0 = (w - n) / 2;
                for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { int u = x + x0; if (u < 0 || u >= w || y >= h) continue; int o = ((n - 1 - y) * n + x) * 4, i = (y * w + u) * 4; for (int k = 0; k < 4; k++) d[o + k] = b[i + k]; }
                icono = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "bosque_icono" }; icono.LoadRawTextureData(d); icono.Apply(false); return icono;
            }
        }
    }
}

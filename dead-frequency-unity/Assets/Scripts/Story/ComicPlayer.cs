// Historieta en pixel art narrada por Mikel (04-12-2026): la usan la intro (sección "intro") y el final de cada noche
// (secciones "noche1".."noche10"). Las viñetas están en Resources/Story/Comic/<img>.png (1280x720, pixel art ×4) y los
// textos en Resources/Story/Comic/historieta.json. Cada viñeta: imagen con un leve acercamiento, subtítulo de Mikel en la
// caja de diálogo minimalista y, si existe, su voz (Resources/Story/Comic/Voz/<voz>; hueco para grabarla más tarde).
// Animación (29-12-2026): "cuadros" son más fotogramas de la viñeta, "tiempos" el segundo en que entra cada uno, "sonidos" lo
// que suena al entrar (ruta en Resources; el primero es el de "img") y "repite" cada cuánto vuelve a empezar (0 = se queda en
// el último). "quien" cambia el rótulo de la caja (por defecto MIKEL); sin texto no hay caja.
// Clic (o ENTER) para avanzar: el primer clic completa el texto si aún se está escribiendo.
using System;
using UnityEngine;

namespace DeadFrequency
{
    public class ComicPlayer
    {
        [Serializable] public class Panel
        {
            public string img, texto, voz, quien;
            public string[] cuadros, sonidos;
            public float[] tiempos;
            public float repite;
        }
        [Serializable] class Book { public Panel[] intro, noche1, noche2, noche3, noche4, noche5, noche6, noche7, noche8, noche9, noche10; }

        static Book _book;
        static bool _loaded;

        static Book Load()
        {
            if (_loaded) return _book;
            _loaded = true;
            var ta = Resources.Load<TextAsset>("Story/Comic/historieta");
            if (ta == null) return null;
            try { _book = JsonUtility.FromJson<Book>(ta.text); } catch (Exception e) { Debug.LogWarning("[Comic] historieta.json: " + e.Message); }
            return _book;
        }

        /// <summary>Viñetas de una sección ("intro", "noche1"...). Null o vacío si no hay.</summary>
        public static Panel[] Section(string id)
        {
            var b = Load();
            if (b == null || string.IsNullOrEmpty(id)) return null;
            var f = typeof(Book).GetField(id, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public);
            var p = f != null ? f.GetValue(b) as Panel[] : null;
            if (p == null) return null;
            // Solo las viñetas cuya imagen existe.
            return Array.FindAll(p, x => x != null && !string.IsNullOrEmpty(x.img) && Resources.Load<Texture2D>("Story/Comic/" + x.img) != null);
        }

        /// <summary>¿Hay historieta suelta con ese nombre? No, si el interludio ya la coloca entre sus páginas (Page.Comic).</summary>
        public static bool Has(string id) { var s = Section(id); return s != null && s.Length > 0 && !NarrativeData.PlacesComic(id); }

        readonly Panel[] _panels;
        readonly StoryAudio _audio;
        readonly Action _onDone;
        Texture2D _tex, _prevTex;
        Texture2D[] _frames;   // fotogramas de la viñeta actual (el 0 es "img")
        int _frame;
        StorySound _voice;
        int _i = -1;
        float _t, _fade = 1f;
        bool _done;
        public bool Done => _done;
        public int Index => _i;
        public string TestFrame => _tex != null ? _tex.name : "";   // para InterludeTest
        public int Count => _panels != null ? _panels.Length : 0;

        const float CharsPerSec = 38f, FadeLen = 0.6f;

        public ComicPlayer(string section, StoryAudio audio, Action onDone)
        {
            _panels = Section(section) ?? new Panel[0];
            _audio = audio;
            _onDone = onDone;
            Next();
        }

        void Next()
        {
            _voice?.Stop(0.3f);
            _voice = null;
            _i++;
            if (_i >= _panels.Length) { _done = true; _onDone?.Invoke(); return; }
            _prevTex = _tex;
            _tex = Resources.Load<Texture2D>("Story/Comic/" + _panels[_i].img);
            var extra = _panels[_i].cuadros ?? new string[0];
            _frames = new Texture2D[1 + Mathf.Min(extra.Length, _panels[_i].tiempos?.Length ?? 0)];
            _frames[0] = _tex;
            for (int k = 1; k < _frames.Length; k++) _frames[k] = Resources.Load<Texture2D>("Story/Comic/" + extra[k - 1]);
            foreach (var x in _frames) if (x != null) x.filterMode = FilterMode.Point;
            _frame = 0;
            FrameSound();
            _t = 0f; _fade = 0f;
            if (_audio != null && !string.IsNullOrEmpty(_panels[_i].voz))
            {
                var clip = Resources.Load<AudioClip>("Story/Comic/Voz/" + _panels[_i].voz);
                if (clip != null) _voice = _audio.Play(clip, 1f, 1f, false, 0f, StoryBus.Voice);
            }
            if (_i > 0) _audio?.Play("Sfx/paper_turn", 0.35f);
        }

        void FrameSound()
        {
            var s = _panels[_i].sonidos;
            if (_audio != null && s != null && _frame < s.Length && !string.IsNullOrEmpty(s[_frame])) _audio.Play(Resources.Load<AudioClip>(s[_frame]), 0.6f);
        }

        void Animate()
        {
            if (_frames == null || _frames.Length < 2) return;
            var p = _panels[_i];
            float t = p.repite > 0f ? _t % p.repite : _t;
            int k = 0;
            while (k + 1 < _frames.Length && t >= p.tiempos[k]) k++;
            if (k == _frame) return;
            _frame = k;
            if (_frames[k] != null) _tex = _frames[k];
            FrameSound();
        }

        int Shown => _i >= 0 && _i < _panels.Length ? Mathf.Min(_panels[_i].texto?.Length ?? 0, Mathf.FloorToInt((_t - 0.35f) * CharsPerSec)) : 0;
        bool FullyShown => _i >= 0 && _i < _panels.Length && Shown >= (_panels[_i].texto?.Length ?? 0);

        /// <summary>Avanza: completa el texto o pasa a la siguiente viñeta.</summary>
        public void Click()
        {
            if (_done || _t < 0.25f) return;
            if (!FullyShown) { _t = 0.35f + (_panels[_i].texto?.Length ?? 0) / CharsPerSec + 0.01f; return; }
            // viñeta sin texto a medio animar (el libro de visitas, el teléfono del final): el primer clic la lleva al último dibujo
            var p = _panels[_i];
            if (string.IsNullOrEmpty(p.texto) && p.repite <= 0f && _frames.Length > 1 && _t < p.tiempos[_frames.Length - 2]) { _t = p.tiempos[_frames.Length - 2]; return; }
            Next();
        }

        public void Update(float dt, bool readInput = true)
        {
            if (_done) return;
            _t += dt;
            _fade = Mathf.Min(1f, _fade + dt / FadeLen);
            Animate();
            if (readInput && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))) Click();
        }

        void DrawImage(Texture2D tex, float alpha, float zoomT)
        {
            if (tex == null || alpha <= 0f) return;
            Rect fs = GuiKit.FullScreen;
            float s = Mathf.Max(fs.width / tex.width, fs.height / tex.height) * (1.0f + 0.03f * Mathf.Clamp01(zoomT / 12f));
            float w = tex.width * s, h = tex.height * s;
            var c = GUI.color; GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(fs.center.x - w / 2f, fs.center.y - h / 2f, w, h), tex, ScaleMode.StretchToFill, false);
            GUI.color = c;
        }

        /// <summary>Dibuja (dentro de GuiKit.BeginVirtual).</summary>
        public void Draw()
        {
            if (_i < 0 || _i >= _panels.Length) return;
            Rect fs = GuiKit.FullScreen;
            GuiKit.Fill(fs, Color.black);
            if (_fade < 1f) DrawImage(_prevTex, 1f - _fade, 12f);
            DrawImage(_tex, _fade, _t);

            string txt = _panels[_i].texto ?? "";
            int n = Shown;
            if (n > 0)
            {
                float bw = 820f, x = 640f - bw / 2f;
                float th = GuiKit.WrappedHeight(txt, bw - 48f, 20);
                var box = new Rect(x, fs.yMax - th - 58f, bw, th + 30f);
                GuiKit.Fill(box, new Color(0.02f, 0.02f, 0.03f, 0.88f));   // sobre dibujos claros el texto no se leía
                GuiKit.Fill(new Rect(box.x, box.y - 24f, 200f, 24f), new Color(0.02f, 0.02f, 0.03f, 0.7f));
                GuiKit.DialogBox(box, 0.92f);
                GuiKit.Text(string.IsNullOrEmpty(_panels[_i].quien) ? "MIKEL" : _panels[_i].quien, box.x + 18f, box.y - 22f, 13, new Color(0.83f, 0.78f, 0.62f, 0.9f), 0, true);
                GuiKit.Wrapped(txt.Substring(0, n), box.x + 24f, box.y + 15f + 20f, bw - 48f, 20, GuiKit.Ink, 1f, 1);
            }
            if (FullyShown && GuiKit.Blink(_t, 1.2f))
                GuiKit.Text("▸", fs.xMax - 46f, fs.yMax - 40f, 22, new Color(0.9f, 0.88f, 0.8f, 0.8f), 0, true);
            // Puntos de progreso.
            for (int k = 0; k < _panels.Length; k++)
                GuiKit.Fill(new Rect(fs.center.x - _panels.Length * 9f + k * 18f, fs.yMin + 16f, 10f, 4f), k == _i ? new Color(0.9f, 0.88f, 0.8f, 0.85f) : new Color(1f, 1f, 1f, 0.2f));
        }

        public void Stop() { _voice?.Stop(0.2f); }
    }
}

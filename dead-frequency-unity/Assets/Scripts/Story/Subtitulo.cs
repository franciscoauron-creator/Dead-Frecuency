// Subtítulos de las películas (30-12-2026, fran: «que los diálogos no salgan en recuadro sino que aparezcan poco a poco
// conforme hablan»). Sin caja: solo una sombra suave detrás de las letras. Cada palabra entra cuando se oye: se mira en qué
// momentos suena la voz y en cuáles calla, y las letras se reparten por lo que suena. Lo usan la intro, los vídeos entre
// noches y las frases de Mikel en el paseo (MikelPaseo).
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public static class Subtitulo
    {
        const int Size = 27;
        const float Row = 36f, MaxWidth = 1000f, WordFade = 0.2f, Lead = 0.06f;

        class Word { public string s; public int row; public float x, t; }
        class Plan { public List<string> rows; public float[] left; public readonly List<Word> words = new List<Word>(); }
        static readonly Dictionary<string, Plan> _plans = new Dictionary<string, Plan>();

        /// <summary>t: segundos desde que empieza la voz. len: lo que dura el subtítulo. who: quién habla (o null). up: cuánto subirlo.</summary>
        public static void Draw(string text, string who, AudioClip voice, float t, float len, float up = 0f)
        {
            if (string.IsNullOrEmpty(text) || t < 0f || t > len) return;
            var p = Get(text, voice, len);
            float outA = Mathf.Clamp01((len - t) / 0.4f), top = StoryGui.H - 54f - p.rows.Count * Row + 27f - up;
            if (who != null) Put(who, StoryGui.W / 2, top - 33f, 16, StoryGui.Hex("#d8b040"), 1, true, outA * Mathf.Clamp01(t / 0.25f));
            // Las palabras ya enteras de cada fila se pintan de una vez; las que están entrando, sueltas.
            int i = 0;
            for (int r = 0; r < p.rows.Count; r++)
            {
                string full = "";
                for (; i < p.words.Count && p.words[i].row == r; i++)
                {
                    var w = p.words[i];
                    float a = Mathf.Clamp01((t + Lead - w.t) / WordFade);
                    if (a >= 1f) full += (full.Length > 0 ? " " : "") + w.s;
                    else if (a > 0f) Put(w.s, w.x, top + r * Row, Size, StoryGui.Hex("#f2ead2"), 0, true, outA * a);
                }
                if (full.Length > 0) Put(full, p.left[r], top + r * Row, Size, StoryGui.Hex("#f2ead2"), 0, true, outA);
            }
        }

        /// <summary>Texto claro con sombra suave, legible sobre cualquier fondo. También lo usa el rótulo de la intro.</summary>
        public static void Put(string s, float x, float y, int size, Color c, int align, bool bold, float a)
        {
            StoryGui.Alpha = 1f;
            StoryGui.Soft(s, x, y + 1f, size, Color.black, align, bold, 7f, 0.7f * a);
            StoryGui.Soft(s, x, y + 1f, size, Color.black, align, bold, 2f, 0.95f * a);
            StoryGui.Text(s, x, y, size, c, align, bold, a);
        }

        static Plan Get(string text, AudioClip voice, float len)
        {
            string key = text + "|" + (voice != null ? voice.name : "");
            if (_plans.TryGetValue(key, out var p)) return p;
            p = new Plan { rows = StoryGui.Wrap(text, MaxWidth, Size, true) };
            p.left = new float[p.rows.Count];
            float bar = StoryGui.Measure("|", Size, true), total = 0f, before = 0f;
            foreach (var r in p.rows) foreach (var w in r.Split(' ')) total += Weight(w);
            for (int r = 0; r < p.rows.Count; r++)
            {
                p.left[r] = StoryGui.W / 2 - StoryGui.Measure(p.rows[r], Size, true) / 2f;
                string prev = "";
                foreach (var w in p.rows[r].Split(' '))
                {
                    if (w.Length == 0) continue;
                    p.words.Add(new Word { s = w, row = r, x = p.left[r] + StoryGui.Measure(prev + "|", Size, true) - bar, t = TimeAt(voice, before / Mathf.Max(1f, total), len) });
                    before += Weight(w);
                    prev += w + " ";
                }
            }
            _plans[key] = p;
            return p;
        }

        /// <summary>Lo que cuesta decir una palabra: sus letras; una cifra se dice con varias.</summary>
        static float Weight(string w)
        {
            float n = 0f;
            foreach (char c in w) n += char.IsDigit(c) ? 5f : char.IsLetter(c) ? 1f : 0f;
            return n;
        }

        static readonly Dictionary<AudioClip, float[]> _voiced = new Dictionary<AudioClip, float[]>();
        const float Step = 0.02f;

        /// <summary>Segundo en que la voz lleva dicha esa parte (0..1), sin contar los silencios.</summary>
        static float TimeAt(AudioClip c, float part, float len)
        {
            if (c == null) return part * len * 0.8f;
            var v = Voiced(c);
            if (v == null) return part * c.length;
            for (int i = 0; i < v.Length; i++) if (v[i] > part) return i * Step;
            return c.length;
        }

        static float[] Voiced(AudioClip c)
        {
            if (_voiced.TryGetValue(c, out var v)) return v;
            var d = new float[c.samples * c.channels];
            if (c.loadType == AudioClipLoadType.DecompressOnLoad && c.GetData(d, 0))
            {
                int win = Mathf.Max(1, (int)(c.frequency * c.channels * Step));
                v = new float[d.Length / win];
                float max = 0f;
                for (int i = 0; i < v.Length; i++) { float s = 0f; for (int k = 0; k < win; k++) s += Mathf.Abs(d[i * win + k]); v[i] = s / win; max = Mathf.Max(max, v[i]); }
                float sum = 0f;
                for (int i = 0; i < v.Length; i++) { if (v[i] > max * 0.06f) sum++; v[i] = sum; }
                if (sum > 0f) for (int i = 0; i < v.Length; i++) v[i] /= sum; else v = null;
            }
            _voiced[c] = v;
            return v;
        }
    }
}

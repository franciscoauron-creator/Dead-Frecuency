// Sonidos del sótano y de El Oyente (29-12-2026): síntesis propia hecha con herramientas\\sonido\\hacer_sonidos.py, en
// Resources/Audio/sotano. Cada llamada da una variante distinta de la anterior para que no suene a disco rayado.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public static class SotanoSfx
    {
        static readonly Dictionary<string, (AudioClip[] c, int last)> cache = new Dictionary<string, (AudioClip[] c, int last)>();

        public static AudioClip Step => Pick("paso", 5);
        public static AudioClip Knuckles => Pick("nudillos", 4);
        public static AudioClip Stumble => Pick("tropiezo", 2);
        public static AudioClip Glass => Pick("cristales", 3);
        public static AudioClip Drip => Pick("gota", 4);
        public static AudioClip Static => Pick("radio", 0);
        public static AudioClip Scream => Pick("grito", 0);
        public static AudioClip Ambience => Pick("ambiente", 0);

        static AudioClip Pick(string name, int n)
        {
            if (!cache.TryGetValue(name, out var e) || e.c[0] == null)
            {
                e.c = new AudioClip[Mathf.Max(1, n)]; e.last = -1;
                for (int i = 0; i < e.c.Length; i++)
                {
                    e.c[i] = Resources.Load<AudioClip>("Audio/sotano/" + name + (n == 0 ? "" : "_" + i));
                    if (e.c[i] == null) Debug.LogError("[Sotano] falta el sonido " + name + " " + i);
                }
            }
            int k = 0;
            if (n > 1) { k = e.last < 0 ? Random.Range(0, n) : (e.last + Random.Range(1, n)) % n; }
            e.last = k; cache[name] = e;
            return e.c[k];
        }
    }
}

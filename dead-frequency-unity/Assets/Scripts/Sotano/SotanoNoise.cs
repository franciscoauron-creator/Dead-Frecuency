// Sótano (04-12-2026): ruidos que puede oír El Oyente. Nadie le dice dónde está el jugador: solo le llegan ruidos
// con su punto de origen y su alcance (los muros los apagan a la mitad).
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public struct Noise
    {
        public Vector3 pos;
        public float radius;   // metros a los que se oye en campo abierto
        public string what;
        public float time;
    }

    public static class SotanoNoise
    {
        public static event Action<Noise> OnNoise;
        public static readonly List<Noise> Recent = new List<Noise>();

        public static void Emit(Vector3 pos, float radius, string what)
        {
            var n = new Noise { pos = pos, radius = radius, what = what, time = Time.time };
            Recent.Add(n);
            if (Recent.Count > 40) Recent.RemoveAt(0);
            OnNoise?.Invoke(n);
        }

        /// <summary>Alcance efectivo desde el oyente: cada muro entre medias le quita un 35 % (máx. 3 muros).</summary>
        public static float Audible(Noise n, Vector3 ear, int wallMask)
        {
            float r = n.radius;
            Vector3 a = n.pos + Vector3.up * 0.6f, b = ear;
            var hits = Physics.RaycastAll(a, (b - a).normalized, Vector3.Distance(a, b), wallMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits.Length && i < 3; i++) r *= 0.65f;
            return r;
        }

        public static void Clear() { Recent.Clear(); }
    }
}

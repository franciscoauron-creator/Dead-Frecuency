// Echar al Coro en las noches en 3D (6, 7, 8 y 9), donde no hay cámaras ni cuadro (29-12-2026: CALMAR ya no existe).
// Llega cantando a la puerta y se le echa manteniendo la linterna (el ratón) sobre él. Cada vez aguanta la luz un poco más;
// se le olvida si pasa un rato sin alumbrarlo. Mientras le da la luz, el canto baja de tono.
using UnityEngine;

namespace DeadFrequency
{
    public class LinternaCoro
    {
        const float First = 1.5f, Extra = 0.6f, Max = 3.9f, Forget = 40f;
        float lit, last = -999f;
        int uses;

        /// <summary>Segundos de luz que hacen falta ahora para echarlo.</summary>
        public float Need => Mathf.Min(Max, First + Extra * uses);
        /// <summary>0..1: lo que lleva alumbrado.</summary>
        public float K => Mathf.Clamp01(lit / Need);
        /// <summary>1 la primera vez y ×0,6 por cada una; cuanto más bajo, antes vuelve.</summary>
        public float Eff { get { Recover(); return Mathf.Pow(0.6f, uses); } }
        public void Reset() { uses = 0; lit = 0f; }

        void Recover()
        {
            int back = Mathf.FloorToInt((Time.time - last) / Forget);
            if (back > 0 && uses > 0) { uses = Mathf.Max(0, uses - back); last += back * Forget; }
        }

        /// <summary>Cada fotograma con el Coro en la puerta. True cuando se va.</summary>
        public bool Tick(bool aimed, float dt, AudioSource chant)
        {
            Recover();
            lit = aimed ? lit + dt : Mathf.Max(0f, lit - dt * 0.5f);
            if (chant != null) chant.pitch = 1f - 0.35f * K;
            if (lit < Need) return false;
            lit = 0f; uses++; last = Time.time;
            if (chant != null) chant.pitch = 1f;
            return true;
        }

        /// <summary>¿Apunta la linterna a algún punto del Coro, de las rodillas a las cabezas?</summary>
        public static bool Aimed(Ray ray, GameObject coro, Vector3 foot)
        {
            if (coro != null) foot = Marcha.On(coro).Now;
            for (int i = 0; i <= 5; i++)
            {
                Vector3 p = foot + Vector3.up * Mathf.Lerp(0.5f, 1.9f, i / 5f);
                if (Vector3.Dot(ray.direction, p - ray.origin) > 0f && Vector3.Cross(ray.direction, p - ray.origin).magnitude < 0.4f) return true;
            }
            return false;
        }
    }
}

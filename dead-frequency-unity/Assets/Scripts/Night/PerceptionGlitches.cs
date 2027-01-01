// Fallos de percepción (guion definitivo: «¿falla el equipo, manipula alguien el sistema o está cediendo la mente de Mikel?»).
// Noches 6-9: de 1 a 3 por noche, al azar. Solo efecto: no tocan la IA, la energía ni los fusibles.
//  0 · cámara fantasma: un muñeco se ve un momento en una cámara donde no está.
//  1 · luz sola: la luz de un pasillo parpadea sin que la toques.
//  2 · tu nombre: «Mikel...» muy bajo por la radio, sin nadie en el dial.
using System;
using System.Collections;
using UnityEngine;

namespace DeadFrequency
{
    public class PerceptionGlitches : MonoBehaviour
    {
        const float PhantomTime = 1.2f, ArmTimeout = 120f, WhisperWait = 40f;

        public static bool ForNight(int n) => n >= 6 && n <= 9;

        IEnumerator Start()
        {
            while (Night.Clock == null || !Night.Clock.Running) yield return null;
            bool test = Array.IndexOf(Environment.GetCommandLineArgs(), "-dfshot") >= 0;
            int count = test ? 3 : UnityEngine.Random.Range(1, 4);
            int[] kinds = { 0, 1, 2 };
            for (int i = kinds.Length - 1; i > 0; i--) { int j = UnityEngine.Random.Range(0, i + 1); (kinds[i], kinds[j]) = (kinds[j], kinds[i]); }
            float[] at = new float[count];
            for (int i = 0; i < count; i++) at[i] = UnityEngine.Random.Range(0.6f, 5.5f);
            Array.Sort(at);
            for (int i = 0; i < count; i++)
            {
                while (Night.Clock != null && Night.Clock.Running && Night.Clock.Hour < at[i]) yield return null;
                if (Night.Clock == null || !Night.Clock.Running) yield break;
                yield return Run(kinds[i]);
            }
        }

        IEnumerator Run(int kind)
        {
            if (kind == 0) { yield return Phantom(); yield break; }
            if (kind == 1) { Flash(); yield break; }
            float until = Time.time + WhisperWait;
            while (Time.time < until && (Night.Radio == null || !Night.Radio.Open)) yield return null;
            AudioClip c = Night.Clip("voice/mikel_susurro");
            if (c != null) AmbienceController.PlayClipOneShot(c, 0.35f, 1f, UnityEngine.Random.Range(-0.6f, 0.6f));
            Debug.Log("[DF] Fallo de percepción: susurro «Mikel»" + (c == null ? " (sin audio)" : ""));
        }

        void Flash()
        {
            var office = Night.Office as OfficeController;
            if (office == null) return;
            Side s = UnityEngine.Random.value < 0.5f ? Side.Left : Side.Right;
            if (office.LightOn(s)) s = s == Side.Left ? Side.Right : Side.Left;
            office.GhostFlash(s);
            Debug.Log("[DF] Fallo de percepción: luz sola " + s);
        }

        internal IEnumerator PhantomForTest() => Phantom();

        IEnumerator Phantom()
        {
            var presenter = FindFirstObjectByType<AnimatronicPresenter>();
            float give = Time.time + ArmTimeout;
            while (Time.time < give && presenter != null)
            {
                IOffice o = Night.Office; IAI ai = Night.AI;
                string room = o != null && o.CamerasUp ? o.WatchedRoom : null;
                if (room != null && ai != null && room != NightData.Archivo && room != NightData.Oficina && !Occupied(ai, room))
                {
                    CharId? who = Pick(ai, presenter, room);
                    if (who.HasValue)
                    {
                        AnimatronicPresenter.PhantomChar = who.Value;
                        AnimatronicPresenter.PhantomRoom = room;
                        Debug.Log("[DF] Fallo de percepción: " + who.Value + " en la cámara de " + room);
                        float end = Time.time + PhantomTime;
                        while (Time.time < end && o.CamerasUp && o.WatchedRoom == room) yield return null;
                        AnimatronicPresenter.PhantomRoom = null;
                        yield break;
                    }
                }
                yield return null;
            }
            Flash();   // no se dio la ocasión (no ha mirado cámaras vacías): otro fallo en su lugar
        }

        static bool Occupied(IAI ai, string room)
        {
            foreach (CharId c in ai.Active) if (ai.RoomOf(c) == room) return true;
            return false;
        }

        static CharId? Pick(IAI ai, AnimatronicPresenter p, string room)
        {
            int start = UnityEngine.Random.Range(0, ai.Active.Count);
            for (int i = 0; i < ai.Active.Count; i++)
            {
                CharId c = ai.Active[(start + i) % ai.Active.Count];
                if (c == CharId.Coro) continue;   // 31-12, fran: el Coro no aparece de la nada, tampoco aquí
                // Que no desaparezca de donde de verdad está a la vista (una puerta con la luz encendida).
                if (ai.AtDoor(c, Side.Left) || ai.AtDoor(c, Side.Right)) continue;
                if (p.HasAnchor(room, c)) return c;
            }
            return null;
        }

        void OnDestroy() { AnimatronicPresenter.PhantomRoom = null; }
    }
}

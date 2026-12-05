// Noche 7 · La otra voz (02-12-2026, ampliación pedida por fran): R. da una serie de INSTRUCCIONES por radio. Cada una:
// 1) Suena una voz «¿R.?» en una frecuencia; hay que sintonizarla y mirar su portadora en el osciloscopio de la radio:
//    la de R. (1590) es limpia; la del imitador (cualquier otra) tiembla.
// 2) La voz pide buscar otra frecuencia y mantenerla (p. ej. «el 740: es la línea de la persiana izquierda»).
//    Si era R., sostenerla 3 s cumple la instrucción (los fusibles se enfrían y el Locutor se calma).
//    Si era el imitador, sostenerla es caer en la trampa (el Locutor va a la puerta y salta el fusible de la radio).
// Sin textos de ayuda: la voz y el osciloscopio son las únicas pistas. Solo ratón (la radio: clic, arrastre y rueda).
using UnityEngine;

namespace DeadFrequency
{
    public class R7Instructions : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
            Ensure();
        }

        static void OnSceneLoaded(UnityEngine.SceneManagement.Scene s, UnityEngine.SceneManagement.LoadSceneMode m) => Ensure();

        static void Ensure()
        {
            if (FindAnyObjectByType<OfficeController>() == null || FindAnyObjectByType<R7Instructions>() != null) return;
            new GameObject("R7Instructions").AddComponent<R7Instructions>();
        }

        public const string CallKey = "r7_voz", TargetKey = "r7_destino";
        static readonly (string where, string why)[] Lines =
        {
            ("la línea de la persiana izquierda", "Mantenla y el relé dejará de calentarse."),
            ("el retorno del generador", "Mantenla: la corriente sobrante volverá al cuadro."),
            ("el piloto de la cabina del Estudio A", "Mantenla y el Locutor perderá su señal un rato."),
            ("la toma de tierra de la antena", "Mantenla: descargará los fusibles."),
            ("la sintonía del programa infantil", "Mantenla. Kila se quedará escuchando."),
        };

        NightDirector director;
        RadioController radio;
        int nightNumber = -1;
        public bool Active { get; private set; }
        public bool CallLive { get; private set; }
        public bool IsReal { get; private set; }
        public float CallFreq { get; private set; }
        public float TargetFreq { get; private set; }
        public bool Revealed { get; private set; }   // ya se oyó la instrucción
        public int Followed { get; private set; }     // instrucciones de R. cumplidas
        public int Traps { get; private set; }        // trampas del imitador en las que se cayó
        float nextCall, callUntil, holdFor;
        int count;

        void Update()
        {
            if (director == null) director = FindAnyObjectByType<NightDirector>();
            if (radio == null) radio = Night.Radio as RadioController;
            if (director == null || radio == null || director.Config == null) return;
            if (nightNumber < 0)
            {
                nightNumber = director.Config.NightNumber;
                Active = nightNumber == 7;
                if (!Active) { enabled = false; return; }
                radio.ExternalScope = () => CallLive && Tuned(CallFreq) ? (IsReal ? 1 : 2) : 0;
                nextCall = Time.time + 40f;
            }
            if (!director.Playing) return;
            if (!CallLive && Time.time >= nextCall && count < 5) Begin(Random.value < 0.55f);
            if (!CallLive) return;

            if (!Revealed && Tuned(CallFreq))
            {
                Revealed = true;
                var l = Lines[count % Lines.Length];
                radio.Say((IsReal ? "R.: «" : "¿R.?: «") + "Mikel, busca el " + TargetFreq.ToString("0") + ": es " + l.where + ". " + l.why + "»");
                radio.SetBossSignal(TargetKey, TargetFreq, "· · ·", 70f);
            }
            if (Revealed && Tuned(TargetFreq))
            {
                holdFor += Time.deltaTime;
                if (holdFor >= 3f) Resolve(true);
            }
            else holdFor = 0f;
            if (Time.time >= callUntil) Resolve(false);
        }

        bool Tuned(float f) => radio != null && radio.Open && Mathf.Abs(radio.Freq - f) <= RadioController.LOCK_RANGE;

        float FreeFreq(float avoid)
        {
            for (int i = 0; i < 60; i++)
            {
                float f = 600f + Random.Range(0, 95) * 10f;
                if (Mathf.Abs(f - avoid) < 120f || Mathf.Abs(f - 1590f) < 40f) continue;
                bool ok = true;
                foreach (var s in radio.Stations) if (Mathf.Abs(s.Value - f) <= 40f) { ok = false; break; }
                if (ok) return f;
            }
            return 740f;
        }

        /// <summary>Empieza una instrucción (real = de R.; si no, del imitador).</summary>
        public void Begin(bool real)
        {
            CallLive = true; IsReal = real; Revealed = false; holdFor = 0f; count++;
            CallFreq = real ? 1590f : (Random.value < 0.5f ? 1570f : 1580f);
            TargetFreq = FreeFreq(CallFreq);
            callUntil = Time.time + 35f;
            radio.SetBossSignal(CallKey, CallFreq, "¿R.?", real ? 150f : 128f);
            AmbienceController.PlayOneShot("radio_ring", 0.4f);
        }

        void Resolve(bool followed)
        {
            if (followed)
            {
                if (IsReal)
                {
                    Followed++;
                    (Night.Power as PowerSystem)?.Add(8f);
                    (Night.AI as AISystem)?.Calm(CharId.Locutor, 4f, 30f);
                    radio.Say("(Clic. La línea queda en silencio. Algo, en el cuadro, deja de zumbar.)");
                }
                else
                {
                    Traps++;
                    (Night.AI as AISystem)?.SendToDoor(CharId.Locutor);
                    Night.Power?.RepelSpike(true);
                    radio.Say("(La voz se ríe. No sonaba en 1590.)");
                }
            }
            CallLive = false; Revealed = false;
            radio.SetBossSignal(CallKey, null);
            radio.SetBossSignal(TargetKey, null);
            nextCall = Time.time + Random.Range(45f, 70f);
        }

        void OnDestroy() { if (radio != null) radio.ExternalScope = null; }
    }
}

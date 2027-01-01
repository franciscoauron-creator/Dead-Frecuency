// Noche 10 · DEAD FREQUENCY (jefe), 02-12-2026, según la propuesta de las noches 6-10 y Obsidian/Plan noche 10.md.
// El transmisor intenta emitir usando a Mikel como portadora: una barra de CORRUPCIÓN (0-100 %) sube sola, y más deprisa
// con los animatrónicos cerca. En el dial suena una frecuencia muerta (los aplausos del 83) que se desplaza; con el dial
// encima, PURGAR (botón especial de la radio) baja la corrupción y la hace saltar a otro punto. Fallar la purga sube.
// Por tramos: ≥30 % cortes de cámara · ≥50 % los botones de las persianas se intercambian · ≥75 % la radio se apaga sola.
// 100 % = el transmisor se lo lleva. Si la noche 9 quedó sin calibrar (flag n9_sin_calibrar) se empieza en el 25 %.
// Solo ratón: PURGAR es un botón de la radio y el dial se mueve con la rueda o arrastrándolo.
using UnityEngine;

namespace DeadFrequency
{
    public class DeadFrequencyBoss : NightBoss
    {
        public const string SignalKey = "dead";
        public const string UncalibratedFlag = "n9_sin_calibrar";
        public const float StartIfUncalibrated = 25f;
        public const float BaseRate = 0.2f;          // % por segundo de juego
        public const float PurgeDrop = 18f, MissPenalty = 6f, PurgeCooldown = 4f;
        const float FMin = 620f, FMax = 1580f;

        public override string Kind { get { return NightConfig.BossDeadFrequency; } }

        public float Corruption { get; private set; }
        public float Freq { get; private set; }
        public int Purges { get; private set; }
        public int Misses { get; private set; }
        public bool SwapDoors => Live && Corruption >= 50f;
        public bool Live { get; private set; }

        /// <summary>Con la noche 10 en marcha, OfficeClicks intercambia el verde y el rojo de las persianas.</summary>
        public static bool DoorsSwapped => Current is DeadFrequencyBoss d && d.SwapDoors;

        float nextDrift, nextCut, nextRadioOff, purgeReadyAt;
        bool killed;

        // La señal habla con la voz de Mikel según sube la corrupción, y el Locutor despide la temporada (29-12-2026).
        static readonly (float at, string voice, string text)[] SignalLines =
        {
            (30f, "n10_30", "Tu voz, por la radio: «…buenas noches, oyentes…»"),
            (50f, "n10_50", "Tu voz, por la radio: «…no se levante nadie…»"),
            (75f, "n10_75", "Tu voz, por la radio: «…mamá, estoy bien…»"),
            (90f, "n10_90", "Tu voz, por la radio: «…la emisión debe continuar.»"),
        };
        static readonly (float after, string voice, string text)[] LocutorLines =
        {
            (25f, "n10_loc_0", "Locutor: «¡Última noche de la temporada! El público en pie. Bueno, en pie no.»"),
            (150f, "n10_loc_1", "Locutor: «Le he guardado mi micrófono, Mikel. Está caliente todavía.»"),
        };
        int signalSaid, locutorSaid;
        float startedAt, speakAt;

        void Speak(string voice, string text)
        {
            AudioClip c = Night.Clip("voice/" + voice);
            AmbienceController.PlayVoice(c);
            float s = StoryTalk.Seconds(text, c != null ? c.length : 0f);
            speakAt = Time.time + s;
            Toast(text, s);
        }

        protected override void OnCreated()
        {
            Corruption = Flow.HasFlag(UncalibratedFlag) || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-dfsincalibrar") >= 0
                ? StartIfUncalibrated : 0f;
        }

        public override void OnNightStarted()
        {
            Live = true; startedAt = Time.time;
            Jump(1030f);
            nextDrift = Time.time + Random.Range(2f, 4f);
            nextCut = Time.time + Random.Range(6f, 12f);
            nextRadioOff = Time.time + Random.Range(15f, 30f);
            if (Radio != null)
                Radio.SetSpecial(new RadioController.SpecialAction { Label = "PURGAR", Ready = () => Time.time >= purgeReadyAt, Run = Purge });
        }

        public override void OnNightEnded() { Stop(); }
        public override void OnOutage() { Stop(); }
        protected override void OnDestroy() { Stop(); base.OnDestroy(); }

        void Stop()
        {
            Live = false;
            if (Radio != null) { Radio.SetBossSignal(SignalKey, null); Radio.SetSpecial(null); }
        }

        /// <summary>Lleva la frecuencia muerta a otro punto del dial, lejos de from y de las voces de los animatrónicos.</summary>
        void Jump(float from)
        {
            float f = from;
            for (int i = 0; i < 60; i++)
            {
                f = SignalFreq(Random.Range(FMin, FMax));
                if (Mathf.Abs(f - from) < 150f) continue;
                if (NearStation(f)) continue;
                break;
            }
            SetFreq(f);
        }

        bool NearStation(float f)
        {
            if (Radio == null) return false;
            foreach (var s in Radio.Stations) if (Mathf.Abs(s.Value - f) <= 40f) return true;
            return false;
        }

        void SetFreq(float f)
        {
            Freq = SignalFreq(Mathf.Clamp(f, FMin, FMax));
            if (Radio != null) Radio.SetBossSignal(SignalKey, Freq, "1610 · APLAUSOS DEL 83", 60f);
        }

        /// <summary>Botón PURGAR: con el dial sobre la frecuencia muerta baja la corrupción; si no, la sube.</summary>
        public void Purge()
        {
            if (!Live || Time.time < purgeReadyAt) return;
            purgeReadyAt = Time.time + PurgeCooldown;
            if (TunedTo(Freq))
            {
                Corruption = Mathf.Max(0f, Corruption - PurgeDrop);
                Purges++;
                Sfx("feedback", 0.7f, 0.7f);
                if (Radio != null) Radio.Say("Inviertes la fase. Los aplausos se cortan de golpe... y vuelven, lejos, en otro punto del dial.");
                Jump(Freq);
            }
            else
            {
                Corruption = Mathf.Min(100f, Corruption + MissPenalty);
                Misses++;
                Sfx("feedback", 0.5f, 1.4f);
                if (Radio != null) Radio.Say("La purga se pierde en la estática. Algo, en el transmisor, se ríe.");
            }
        }

        void Update()
        {
            if (!Live || !Playing || killed) return;
            float dt = Time.deltaTime;
            int near = 0;
            if (AI != null)
                foreach (CharId c in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro })
                {
                    string r = AI.RoomOf(c);
                    if (r == NightData.PuertaIzq || r == NightData.PuertaDer || r == NightData.Oficina) near++;
                }
            Corruption = Mathf.Min(100f, Corruption + BaseRate * (near >= 2 ? 1.5f : near == 1 ? 1.2f : 1f) * dt);

            if (Time.time >= speakAt)
            {
                if (signalSaid < SignalLines.Length && Corruption >= SignalLines[signalSaid].at)
                {
                    // si ha subido de golpe, solo la última
                    while (signalSaid + 1 < SignalLines.Length && Corruption >= SignalLines[signalSaid + 1].at) signalSaid++;
                    var l = SignalLines[signalSaid++]; Speak(l.voice, l.text);
                }
                else if (locutorSaid < LocutorLines.Length && Time.time - startedAt >= LocutorLines[locutorSaid].after)
                { var l = LocutorLines[locutorSaid++]; Speak(l.voice, l.text); }
            }

            if (Time.time >= nextDrift)
            {
                nextDrift = Time.time + Random.Range(2f, 4f);
                float f = Freq + (Random.value < 0.5f ? -10f : 10f);
                if (f < FMin || f > FMax || NearStation(f)) f = Freq - (f - Freq);
                SetFreq(f);
            }
            if (Corruption >= 30f && Time.time >= nextCut)
            {
                nextCut = Time.time + Random.Range(6f, 12f) * Mathf.Lerp(1f, 0.5f, (Corruption - 30f) / 70f);
                if (Cctv != null) Cctv.Interfere(Random.Range(1f, 3f));
            }
            if (Corruption >= 75f && Time.time >= nextRadioOff)
            {
                nextRadioOff = Time.time + Random.Range(15f, 30f);
                if (Radio != null && Radio.Open) { Radio.SetOpen(false); Sfx("fuse_pop", 0.5f); }
            }
            if (Corruption >= 100f)
            {
                killed = true;
                Stop();
                AmbienceController.PlayVoice(Night.Clip("voice/n10_pierde"));
                if (Director != null) Director.Kill(CharId.Locutor, "boss");
            }
        }

        // ------------------------------------------------------------------ Solo pruebas
        public void DebugSetCorruption(float v) { Corruption = Mathf.Clamp(v, 0f, 100f); }
        public void DebugReadyPurge() { purgeReadyAt = 0f; }

        // ------------------------------------------------------------------ Barra de corrupción (blanco y negro, como los fusibles)
        void OnGUI()
        {
            if (!Live || Event.current.type != EventType.Repaint || Jumpscare.Cinematic) return;
            GuiKit.BeginVirtual();
            float k = Corruption / 100f;
            var r = new Rect(GuiKit.W / 2f - 160f, HudTop() - 44f, 320f, 14f);
            Color ink = Corruption >= 75f
                ? Color.Lerp(new Color(0x5a / 255f, 0x0f / 255f, 0x0f / 255f), new Color(0x8a / 255f, 0x1a / 255f, 0x1a / 255f), Mathf.Sin(Time.time * 6f) * 0.5f + 0.5f)
                : new Color(0.9f, 0.89f, 0.85f, 1f);
            GuiKit.Fill(r, new Color(0f, 0f, 0f, 0.5f));
            GuiKit.Fill(new Rect(r.x + 2f, r.y + 2f, (r.width - 4f) * k, r.height - 4f), new Color(ink.r, ink.g, ink.b, 0.85f));
            GuiKit.Stroke(r, ink, 1f);
            foreach (float m in new[] { 0.3f, 0.5f, 0.75f }) GuiKit.Fill(new Rect(r.x + r.width * m, r.y - 3f, 1f, r.height + 6f), new Color(ink.r, ink.g, ink.b, 0.6f));
            GuiKit.Text("SEÑAL", r.x, r.y - 6f, 11, new Color(ink.r, ink.g, ink.b, 0.8f), 0, false);
        }
    }
}

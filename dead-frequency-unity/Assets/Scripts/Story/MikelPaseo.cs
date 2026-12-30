// Mikel en el paseo de antes de la primera noche (30-12-2026, fran): todavía no tiene linterna y dice que esto está muy
// oscuro. Si viene de la intro (LlegadaOficina), antes reacciona a la caja de música que suena en la radio de la oficina:
// vuelve la cabeza hacia allí y dice que esa canción la ha oído antes (de qué, se sabe después de la noche 2: la tarareaba
// Irene). Desde la noche 2 el paseo es el de siempre, con linterna. Lo crea Flow al cargar la escena.
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public class MikelPaseo : MonoBehaviour
    {
        /// <summary>¿Es el paseo de antes de pasar la primera noche? (Las pruebas que abren la escena suelta llevan linterna.)</summary>
        public static bool SinLinterna(Scene s) => Flow.Active && s.name == Flow.WalkScene && Flow.CurrentNight <= 1;

        public static void SceneLoaded(Scene s, LoadSceneMode m) { if (SinLinterna(s)) new GameObject("MikelPaseo").AddComponent<MikelPaseo>(); }

        class Frase { public string clip, text; }
        static readonly Frase Musica = new Frase { clip = "voice/n1_mikel_musica", text = "Esa música. Yo esa canción la he oído antes." };
        static readonly Frase Oscuro = new Frase { clip = "voice/n1_mikel_oscuro", text = "Esto está muy oscuro. Tenía que haber traído la linterna." };

        const float TurnAt = 1.0f, TurnTime = 1.5f, TurnMax = 26f, SayAt = 2.1f;

        FirstPersonWalker walker;
        LlegadaOficina arrival;
        AudioSource voice;
        AudioClip clip;
        Frase now;
        float t, sayT, sayLen, moved, turned, turn, quiet;
        bool music, dark, turnOff;
        Vector3 last;

        /// <summary>Para las pruebas: lo que ha dicho ya.</summary>
        public bool SaidMusic => music; public bool SaidDark => dark; public float Turned => turned;

        void Start()
        {
            walker = FindAnyObjectByType<FirstPersonWalker>();
            if (walker == null) { enabled = false; return; }
            arrival = FindAnyObjectByType<LlegadaOficina>();
            voice = StationFind.MakeSource(gameObject, 0f, false);
            Night.Clip(Musica.clip); Night.Clip(Oscuro.clip);
            last = walker.transform.position;
        }

        void Update()
        {
            if (PauseMenu.Paused) { if (voice.isPlaying) voice.Pause(); return; }
            voice.UnPause();
            if (arrival != null && arrival.Arrived) { voice.Stop(); now = null; enabled = false; return; }
            if (LoadingScreen.Busy) { last = walker.transform.position; return; }   // aún no se ve nada
            float dt = Time.deltaTime;
            t += dt;
            Vector3 p = walker.transform.position;
            moved += StationFind.Flat(p - last).magnitude; last = p;
            if (now != null) { sayT += dt; if (sayT > sayLen) { now = null; quiet = 0f; } }
            else quiet += dt;

            if (arrival != null)
            {
                TurnHead(dt);
                if (!music) { if (t >= SayAt) { music = true; Say(Musica); } return; }
                if (!dark && now == null && quiet > 1.2f && (moved > 2f || quiet > 4f)) { dark = true; Say(Oscuro); }
            }
            else if (!dark && t > 1.4f) { dark = true; Say(Oscuro); }
        }

        /// <summary>Vuelve la cabeza hacia la música. Si el jugador mira o anda por su cuenta, se deja.</summary>
        void TurnHead(float dt)
        {
            if (turnOff || t < TurnAt) return;
            if (turn == 0f)
            {
                var r = GameObject.Find("Llegada_radio");
                turn = Mathf.Clamp(Vector3.SignedAngle(walker.transform.forward, StationFind.Flat((r != null ? r.transform.position : Vector3.zero) - last), Vector3.up), -TurnMax, TurnMax);
            }
            if (moved > 0.15f || Mathf.Abs(Input.GetAxis("Mouse X")) + Mathf.Abs(Input.GetAxis("Mouse Y")) > 0.12f) { turnOff = true; return; }
            float k = Mathf.Clamp01((t - TurnAt) / TurnTime), want = turn * Mathf.SmoothStep(0f, 1f, k);
            walker.transform.Rotate(0f, want - turned, 0f);
            turned = want;
            if (k >= 1f) turnOff = true;
        }

        void Say(Frase f)
        {
            now = f; sayT = 0f;
            clip = Night.Clip(f.clip);
            sayLen = (clip != null ? clip.length : 3.5f) + 0.9f;
            if (clip == null) { Debug.LogError("[MikelPaseo] Falta la voz " + f.clip); return; }
            voice.clip = clip; voice.volume = GameSettings.Voices; voice.Play();
        }

        void OnGUI()
        {
            if (now == null || PauseMenu.Paused || Event.current.type != EventType.Repaint) return;
            GuiKit.BeginVirtual();
            Subtitulo.Draw(now.text, null, clip, sayT, sayLen, 60f);   // por encima de los controles
        }
    }
}

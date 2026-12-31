// Sótano (04-12-2026): reglas de la escena de prueba «PRUEBA: SÓTANO».
//  - Los pasos del jugador hacen ruido según cómo ande: corriendo se oyen de lejos, agachado casi nada.
//  - Los cristales del suelo crujen aunque vayas agachado.
//  - Escondites: taquillas y huecos. Dentro no te oye si no haces ruido, pero si viene a revisar ese escondite, te encuentra.
//  - Si te toca o te encuentra: grito, fundido y vuelves a la escalera; él vuelve a patrullar sin saber dónde estás.
// Prueba automática: -dfsotano <carpeta> (ver SotanoTest).
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class SotanoDirector : MonoBehaviour
    {
        public Transform spawn;
        public string label = "PRUEBA: SÓTANO";
        FirstPersonWalker walker;
        CharacterController cc;
        OyenteMind mind;
        int lastStep;
        float flash, fadeBack;
        AudioSource sfx, drip;
        float nextDrip = 3f;
        public int PlayerCaughtCount { get; private set; }
        public int PlayerNoises { get; private set; }
        public FirstPersonWalker Walker => walker;
        public OyenteMind Mind => mind;
        Collider[] glass;

        void Awake()
        {
            SotanoNoise.Clear();
            SotanoGraph.Reset();
            walker = FindAnyObjectByType<FirstPersonWalker>();
            if (walker != null) cc = walker.GetComponent<CharacterController>();
            mind = FindAnyObjectByType<OyenteMind>();
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.spatialBlend = 0f;
            // 29-12: el sótano estaba en silencio. Caldera y tuberías de fondo, y goteras sueltas alrededor del jugador.
            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = SotanoSfx.Ambience; amb.loop = true; amb.spatialBlend = 0f; amb.volume = 0.5f; amb.Play();
            var dg = new GameObject("Gotera");
            drip = dg.AddComponent<AudioSource>(); drip.spatialBlend = 1f; drip.minDistance = 1.5f; drip.maxDistance = 16f; drip.playOnAwake = false;
            var list = new System.Collections.Generic.List<Collider>();
            foreach (var c in FindObjectsByType<Collider>(FindObjectsSortMode.None)) if (c.isTrigger && c.name.StartsWith("Cristales")) list.Add(c);
            glass = list.ToArray();
            Time.timeScale = 1f;
        }

        void Update()
        {
            if (walker == null) return;
            if (drip != null && Time.time >= nextDrip)
            {
                nextDrip = Time.time + Random.Range(1.6f, 7f);
                Vector2 at = Random.insideUnitCircle.normalized * Random.Range(3f, 9f);
                drip.transform.position = walker.transform.position + new Vector3(at.x, 0f, at.y);
                drip.pitch = Random.Range(0.85f, 1.15f); drip.PlayOneShot(SotanoSfx.Drip, 0.35f);
            }
            // ruido de los pasos del jugador
            int step = Mathf.FloorToInt(walker.StepPhase);
            if (step != lastStep)
            {
                lastStep = step;
                float sp = walker.Speed01;            // 1 = corriendo
                float crouch = walker.Crouch01;
                float r = Mathf.Lerp(3.5f, 12f, Mathf.InverseLerp(0.45f, 1f, sp));
                r = Mathf.Lerp(r, 1.4f, crouch);
                if (sp > 0.05f) { SotanoNoise.Emit(walker.transform.position, r, "pasos"); PlayerNoises++; }
                foreach (var g in glass)
                    if (g != null && g.bounds.Contains(walker.transform.position + Vector3.up * 0.2f))
                    {
                        SotanoNoise.Emit(walker.transform.position, 9f, "cristales"); PlayerNoises++;
                        if (SotanoSfx.Glass != null) sfx.PlayOneShot(SotanoSfx.Glass, 0.7f);
                    }
            }
            flash = Mathf.Max(0f, flash - Time.deltaTime * 0.7f);
            if (fadeBack > 0f)
            {
                fadeBack -= Time.deltaTime;
                if (fadeBack <= 0f) { Respawn(); ShowDeath(); }
            }
            // pantalla de muerte (04-12, fran): hasta un clic (en las pruebas se quita sola)
            if (deathT >= 0f)
            {
                deathT += Time.deltaTime;
                bool auto = System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a.StartsWith("-dfsotano"));
                if ((deathT > 2.5f && Input.GetMouseButtonDown(0)) || (auto && deathT > 3f)) HideDeath();
            }
        }

        float deathT = -1f;
        public bool ShowingDeath => deathT >= 0f;

        void ShowDeath()
        {
            deathT = 0f;
            if (walker != null) walker.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
        }

        void HideDeath()
        {
            deathT = -1f;
            if (walker != null) walker.enabled = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        public bool PlayerTouching(Vector3 p, float r)
        {
            if (walker == null || fadeBack > 0f) return false;
            Vector3 d = walker.transform.position - p;
            return Mathf.Abs(d.y) < 1.6f && new Vector2(d.x, d.z).magnitude < r;
        }

        public bool PlayerHiddenAt(SotanoNode n)
        {
            if (walker == null || n == null || fadeBack > 0f) return false;
            Vector3 d = walker.transform.position - n.Pos;
            return Mathf.Abs(d.y) < 1.6f && new Vector2(d.x, d.z).magnitude < 0.9f;
        }

        public void PlayerCaught(OyenteMind m)
        {
            PlayerCaughtCount++;
            flash = 1f;
            fadeBack = 1.6f;
            if (SotanoSfx.Scream != null) sfx.PlayOneShot(SotanoSfx.Scream, 0.8f);
        }

        void Respawn()
        {
            if (spawn != null) TeleportPlayer(spawn.position, spawn.rotation);
            // él reaparece en la sala más lejana a la escalera
            SotanoNode far = null; float fd = 0f;
            foreach (var n in SotanoGraph.All)
                if (n.kind == NodeKind.Room && spawn != null)
                {
                    float d = Vector3.Distance(n.Pos, spawn.position);
                    if (d > fd) { fd = d; far = n; }
                }
            if (mind != null && far != null) mind.ResetAfterCatch(far.Pos, Quaternion.identity);
        }

        public void TeleportPlayer(Vector3 p, Quaternion r)
        {
            if (walker == null) return;
            if (cc != null) cc.enabled = false;
            walker.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, r.eulerAngles.y, 0f));
            if (cc != null) cc.enabled = true;
        }

        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.depth = 5;
            GuiKit.BeginVirtual();
            var fs = GuiKit.FullScreen;
            float black = fadeBack > 0f ? Mathf.Clamp01(1f - fadeBack / 1.6f) * 1.2f : 0f;
            if (flash > 0f) GuiKit.Fill(fs, new Color(0.5f, 0f, 0f, flash * 0.55f));
            if (black > 0f) GuiKit.Fill(fs, new Color(0f, 0f, 0f, Mathf.Clamp01(black)));
            if (MenuController.Pruebas) GuiKit.Text(label, fs.xMin + 18f, fs.yMin + 26f, 13, new Color(0.85f, 0.2f, 0.15f, 0.55f), 0, true);
            if (deathT >= 0f)
            {
                DeathScreen.Draw("oyente", deathT + 0.6f, "sotano");
                if (deathT > 2.5f) GuiKit.Text("Haz clic para volver a la escalera", GuiKit.W / 2f, GuiKit.Bottom - 48f, 18, GuiKit.Hex("#8f8a76"), 1);
            }
        }
    }
}

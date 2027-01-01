// Los enemigos llegan y se van andando (29-12-2026, fran: «que tengan una animación cuando se ponen en la puerta» y «en la
// noche fuera de la oficina no quiero que aparezcan de la nada, sino que se muevan»).
// Va en el soporte del muñeco (ArchivoNight.Spawn o AnimatronicPresenter). El soporte se queda SIEMPRE en el sitio final, así
// que las reglas de cada noche no cambian; lo que anda es el modelo, su hijo:
//  · Locutor: paso tieso de presentador, con las piernas y pies que no patinan. · Kila: anda como un oso de peluche pesado,
//  o a saltos entre las butacas; su postura la lleva KilaAnim (31-12). · El Coro no tiene piernas bajo la túnica: se desliza con un vaivén.
// 30-12 (fran: «los modelos se deforman»): los brazos ya no se mueven. En las dos mallas el brazo está pegado al cuerpo (el micro, la
// radio) y al girarlo se estiraba todo. Los pesos se rehicieron con herramientas/pesos_locutor_kila.py; se mide con -dfdeforma.
// Salen de un punto que no se ve desde donde está el jugador (detrás del marco o de una pared) y se van a otro igual.
using UnityEngine;

namespace DeadFrequency
{
    [DefaultExecutionOrder(-60)]   // antes de los huesos del Coro (CoroPoser) y de su ropa (CoroSpringBones)
    public class Marcha : MonoBehaviour
    {
        enum Kind { Locutor, Kila, Coro }
        enum State { Quieto, Llega, SeVa }

        Kind kind;
        State state = State.Quieto;
        Transform model;
        Vector3 basePos; Quaternion baseRot;       // el modelo dentro del soporte, tal como viene
        Vector3 a, b; float len, gone, heading, headingV, phase, hop, speed;
        bool destroyAtEnd;
        bool run; float runK;                      // 30-12: carrera por varios puntos (AcechoPaseo)
        bool stay;                                 // 31-12: andando por varios puntos y sin ocultarse al llegar (Andar)
        readonly System.Collections.Generic.Queue<Vector3> route = new System.Collections.Generic.Queue<Vector3>();
        Transform root, spine, head;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        Transform[] bones; Quaternion[] rest;
        float restFoot, legLen = 0.8f, seed;
        int lastStep;
        const int PasosKila = 33; static int pasoKila;   // las pisadas de la grabación entera, en su orden; siguen donde se quedaron
        AudioSource src;
        /// <summary>Anda por el techo, cabeza abajo (1-1-2027, noche 8). Los puntos del recorrido son del techo.</summary>
        public bool techo;
        Quaternion Cara(float yaw) => Quaternion.Euler(0f, yaw, 0f) * (techo ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity);
        KilaAnim osa; float va;                    // la postura de Kila y a cuánto va ahora (acelera y frena)

        public bool Moving => state != State.Quieto;
        /// <summary>Dónde está ahora mismo el muñeco (no su sitio final).</summary>
        public Vector3 Now => state == State.Quieto ? transform.position : Vector3.Lerp(a, b, Mathf.Clamp01(gone / Mathf.Max(0.01f, len)));
        /// <summary>Pruebas: metros andados en total y el salto más largo en un fotograma.</summary>
        public static float Walked, MaxJump;
        public static int Arrivals, Exits;

        public static Marcha On(GameObject holder)
        {
            var m = holder.GetComponent<Marcha>();
            if (m == null) { m = holder.AddComponent<Marcha>(); m.Init(); }
            return m;
        }

        /// <summary>Se muestra y viene andando hasta su sitio desde un escondite cercano.</summary>
        public static void Llegar(GameObject holder, Vector3 eye, float maxDist = 2.6f)
        {
            if (holder == null) return;
            LlegarDesde(holder, Escondite(holder.transform.position, eye, maxDist));
        }

        public static void LlegarDesde(GameObject holder, Vector3 from, float hop = 0f, float speedK = 1f)
        {
            if (holder == null) return;
            var m = On(holder);
            if (!holder.activeSelf) holder.SetActive(true);
            m.Go(State.Llega, from, holder.transform.position, hop, speedK);
            Arrivals++;
        }

        /// <summary>Se da la vuelta, se va andando y al llegar se oculta (o se destruye).</summary>
        public static void Irse(GameObject holder, Vector3 eye, bool destroy = false)
        {
            if (holder == null) return;
            var m = On(holder);
            IrseA(holder, Escondite(m.Now, eye, 2.6f), destroy);
        }

        public static void IrseA(GameObject holder, Vector3 to, bool destroy = false)
        {
            if (holder == null) return;
            if (!holder.activeInHierarchy) { if (destroy) Destroy(holder); return; }
            var m = On(holder);
            m.Go(State.SeVa, m.Now, to, 0f, m.kind == Kind.Kila ? 1.4f : 1.35f);
            m.destroyAtEnd = destroy;
            Exits++;
        }

        /// <summary>Echa a correr pasando por esos puntos. Al llegar al último NO se oculta: se queda allí (con el soporte ya en ese
        /// sitio) y quien lo llama decide, para que nunca desaparezca a la vista.</summary>
        public static void Correr(GameObject holder, System.Collections.Generic.IList<Vector3> points, float speedK)
        {
            if (holder == null || points == null || points.Count == 0 || !holder.activeInHierarchy) return;
            var m = On(holder);
            Vector3 from = m.Now;
            m.route.Clear();
            for (int i = 1; i < points.Count; i++) m.route.Enqueue(points[i]);
            m.runK = speedK;
            m.Go(State.SeVa, from, points[0], 0f, speedK, true);
            Exits++;
        }

        /// <summary>Como Correr, pero andando (31-12, noche 8: Kila va y viene por el pasillo). Al llegar se queda allí.</summary>
        public static void Andar(GameObject holder, System.Collections.Generic.IList<Vector3> points, float speedK)
        {
            if (holder == null || points == null || points.Count == 0 || !holder.activeInHierarchy) return;
            var m = On(holder);
            Vector3 from = m.Now;
            m.route.Clear();
            for (int i = 1; i < points.Count; i++) m.route.Enqueue(points[i]);
            m.runK = speedK;
            m.Go(State.SeVa, from, points[0], 0f, speedK, false, true);
            Exits++;
        }

        /// <summary>Kila se queda clavada, sin respirar ni mirar a los lados (true), o vuelve a moverse (false). Termina el gesto en unas décimas.</summary>
        public static void Clavar(GameObject holder, bool on)
        {
            if (holder == null) return;
            var m = On(holder); if (m.osa != null) m.osa.Fija = on;
        }

        /// <summary>Kila gira la cabeza de más: cabeceo y guiñada, en grados.</summary>
        public static void Cabeza(GameObject holder, Vector2 g) { var m = holder != null ? On(holder) : null; if (m != null && m.osa != null) m.osa.Cabeza = g; }

        /// <summary>Hacia dónde mira ahora mismo (grados).</summary>
        public float Heading => state == State.Quieto ? transform.eulerAngles.y : heading;

        /// <summary>Lo deja quieto en su sitio sin más (sustos, reinicios).</summary>
        public static void Parar(GameObject holder)
        {
            var m = holder != null ? holder.GetComponent<Marcha>() : null;
            if (m == null) return;
            m.state = State.Quieto; m.run = false; m.stay = false; m.route.Clear(); m.Restore(true);
        }

        /// <summary>Punto cercano al que se llega andando y que no se ve desde 'eye'. Si no hay ninguno, el más alejado que quede libre.</summary>
        public static Vector3 Escondite(Vector3 at, Vector3 eye, float maxDist)
        {
            Vector3 away = StationFind.Flat(at - eye);
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.forward;
            Vector3 best = at + away * 0.8f; float bestScore = float.NegativeInfinity;
            for (int k = 0; k < 24; k++)
            {
                Vector3 dir = Quaternion.Euler(0f, k * 15f, 0f) * away;
                float free = maxDist;
                if (Physics.SphereCast(at + Vector3.up * 0.9f, 0.22f, dir, out var hit, maxDist, ~0, QueryTriggerInteraction.Ignore)) free = hit.distance;
                for (float d = 0.8f; d <= free; d += 0.3f)
                {
                    Vector3 p = at + dir * d;
                    bool hidden = !Sees(eye, p + Vector3.up * 1.5f) && !Sees(eye, p + Vector3.up * 0.8f);
                    // escondido manda; luego, de lado mejor que de frente, y ni pegado ni lejísimos
                    float score = (hidden ? 10f : 0f) + Vector3.Dot(dir, away) * 0.6f - Mathf.Abs(d - 1.7f) * (hidden ? 0.8f : -0.8f);
                    if (score > bestScore) { bestScore = score; best = p; }
                }
            }
            return best;
        }

        static bool Sees(Vector3 eye, Vector3 p)
        {
            Vector3 d = p - eye; float l = d.magnitude;
            if (l < 0.7f) return true;
            d /= l;
            return !Physics.Raycast(eye + d * 0.5f, d, l - 0.6f, ~0, QueryTriggerInteraction.Ignore);
        }

        void Init()
        {
            model = transform.childCount > 0 ? transform.GetChild(0) : null;
            string n = (name + (model != null ? model.name : "")).ToLowerInvariant();
            kind = n.Contains("coro") ? Kind.Coro : n.Contains("mascota") || n.Contains("kila") ? Kind.Kila : Kind.Locutor;
            seed = Random.value * 10f;
            if (model == null) return;
            basePos = model.localPosition; baseRot = model.localRotation;
            src = StationFind.MakeSource(gameObject, 0f, false);
            src.spatialBlend = 1f; src.minDistance = 1.5f; src.maxDistance = 14f;
            if (kind == Kind.Coro) return;   // sus huesos los llevan CoroPoser o la propia noche
            Transform F(string b) => StationFind.FindDeep(model, b);
            if (kind == Kind.Kila && KilaAnim.Vale(F))
            {
                osa = new KilaAnim(transform, model, F);
                osa.Pisa = (n, corre) => { var c = Night.Clip("sfx/knock_" + (n & 1)); if (c != null) StationFind.PlayOneShot(src, c, corre ? 0.28f : 0.2f); };
                return;
            }
            root = F("root"); spine = F("spine"); head = F("head");
            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? ".L" : ".R";
                thigh[i] = F("thigh" + s); shin[i] = F("shin" + s); foot[i] = F("foot" + s);
            }
            bones = System.Array.FindAll(new[] { root, spine, head, thigh[0], thigh[1], shin[0], shin[1], foot[0], foot[1] }, t => t != null);
            rest = System.Array.ConvertAll(bones, t => t.localRotation);
            if (Legs) { restFoot = FootY(); legLen = Mathf.Max(0.2f, thigh[0].position.y - foot[0].position.y); }
            else Debug.LogWarning("[Marcha] " + name + ": sin huesos de piernas, se desliza.");
        }

        bool Legs => thigh[0] != null && thigh[1] != null && shin[0] != null && shin[1] != null && foot[0] != null && foot[1] != null;
        float FootY() => Mathf.Min(foot[0].position.y, foot[1].position.y) - transform.position.y;

        void Go(State s, Vector3 from, Vector3 to, float hopHeight, float speedK, bool running = false, bool stays = false)
        {
            run = running; stay = stays; if (!running && !stays) route.Clear();
            float was = heading; bool cont = state != State.Quieto;
            state = s; a = from; b = to; gone = 0f; hop = hopHeight; destroyAtEnd = false;
            len = Vector3.Distance(from, to);
            speed = (kind == Kind.Locutor ? 1.15f : kind == Kind.Kila ? (running || stays || hopHeight > 0f ? 2.1f : 0.95f) : 0.95f) * speedK;   // Kila, al llegar y al irse, al paso que dan sus patas
            // al llegar ya viene de cara a donde va; al irse empieza mirando al frente y se gira
            heading = s == State.SeVa ? (cont ? was : transform.eulerAngles.y) : Yaw(to - from, transform.eulerAngles.y);
            headingV = 0f;
            if (osa != null) { if (s == State.Llega && hop <= 0f) { va = speed; osa.YaAndando(va); } else if (!cont) va = 0f; }
            if (len < 0.02f) { End(); return; }
            Apply(0f);
            if (LogDir != null) StartCoroutine(Fotos());
        }

        static float Yaw(Vector3 d, float def) { d.y = 0f; return d.sqrMagnitude < 1e-4f ? def : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }

        void End()
        {
            if ((run || stay) && state == State.SeVa)
            {
                if (route.Count > 0) { Go(State.SeVa, b, route.Dequeue(), 0f, runK, run, stay); return; }
                run = false; stay = false; state = State.Quieto;
                transform.SetPositionAndRotation(b, Cara(heading));
                Restore();
                return;
            }
            bool leaving = state == State.SeVa;
            state = State.Quieto;
            Restore();
            if (!leaving) return;
            if (destroyAtEnd) Destroy(gameObject); else gameObject.SetActive(false);
        }

        void Restore(bool deGolpe = false)
        {
            if (osa != null) { if (deGolpe) osa.Reposo(); else osa.Mueve(transform.position, transform.rotation, 0f, 0f, false, -1f, 0f); return; }   // al llegar termina el gesto ella sola; aquí solo se recoloca, que el soporte se acaba de mover
            if (model != null) { model.localPosition = basePos; model.localRotation = baseRot; }
            if (bones != null) for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];
        }

        // ---- Pruebas: -dfmarcha <carpeta> apunta cada recorrido (y si empieza o acaba a la vista) y saca tres fotos.
        static string logDir; static bool logRead; static int logN;
        static string LogDir
        {
            get
            {
                if (logRead) return logDir;
                logRead = true;
                var a = System.Environment.GetCommandLineArgs(); int i = System.Array.IndexOf(a, "-dfmarcha");
                if (i >= 0 && i < a.Length - 1) { logDir = a[i + 1]; System.IO.Directory.CreateDirectory(logDir); }
                return logDir;
            }
        }

        bool Seen(Vector3 p)
        {
            Camera c = Camera.main; if (c == null) foreach (Camera k in Camera.allCameras) if (k.targetTexture == null) c = k;
            if (c == null) return false;
            foreach (float h in new[] { 0.5f, 1.0f, 1.5f })
            {
                Vector3 v = c.WorldToViewportPoint(p + Vector3.up * h);
                if (v.z > 0f && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f && Sees(c.transform.position, p + Vector3.up * h)) return true;
            }
            return false;
        }

        System.Collections.IEnumerator Fotos()
        {
            int n = ++logN; State s = state; Vector3 from = a, to = b; float t0 = Time.time;
            Debug.Log($"[MARCHA] {n} {name} {s} de {from:F2} a {to:F2} ({len:F2} m) sale_a_la_vista={Seen(from)} acaba_a_la_vista={Seen(to)}");
            foreach (float k in new[] { 0.12f, 0.5f, 0.85f })
            {
                while (state == s && b == to && gone < len * k) yield return null;
                if (state != s || b != to) yield break;
                yield return new WaitForEndOfFrame();
                if (logN < 40) DFFpsLog.Shot(System.IO.Path.Combine(logDir, $"m{n:00}_{kind}_{s}_{(int)(k * 100)}.png"));
            }
            while (state == s && b == to) yield return null;
            Debug.Log($"[MARCHA] {n} {name} {s} llegó en {Time.time - t0:F1} s");
        }

        void OnDisable() { osa?.Reposo(); if (state != State.Quieto) { state = State.Quieto; run = false; stay = false; route.Clear(); Restore(); } }

        void LateUpdate()
        {
            if (model == null) return;
            if (state == State.Quieto)
            {
                if (osa != null) osa.Mueve(transform.position, transform.rotation, 0f, 0f, false, -1f, Mathf.Min(Time.deltaTime, 0.05f));
                else if (kind != Kind.Coro) Idle();
                return;
            }
            Apply(Time.deltaTime);
        }

        void Apply(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);   // un tirón del ordenador no lo hace saltar
            float left = len - gone, turn = Mathf.Abs(Mathf.DeltaAngle(heading, Yaw(b - a, heading)));
            float v = speed * (run ? 1f : Mathf.Clamp(left / 0.45f, 0.3f, 1f));                 // frena al llegar
            if (osa != null && !run) v = speed * Mathf.Clamp(left / 0.25f, 0.45f, 1f);   // Kila llega a su paso y para en el último, sin arrastrar los pies
            if (state == State.SeVa) v *= Mathf.Clamp01(1.15f - turn / 110f);       // primero se gira, luego anda
            float salto = -1f;
            if (osa != null)
            {
                if (hop > 0f)
                {
                    // Un salto cada 1,2 m: el primer 7 % agachada, casi parada, el resto en el aire.
                    float n = Mathf.Max(1f, Mathf.Round(len / 1.2f)), u = gone / len * n; u -= Mathf.Floor(u);
                    salto = u < 0.07f ? 2f : (u - 0.07f) / 0.93f; v = speed * (salto > 1f ? 0.22f : 1.35f);
                }
                else { va = Mathf.MoveTowards(va, v, dt * (v < va ? 9f : run ? 12f : 4.5f)); v = va; }
            }
            float ds = Mathf.Min(v * dt, left);
            gone += ds; Walked += ds; MaxJump = Mathf.Max(MaxJump, ds);
            left = len - gone;
            float want = Yaw(b - a, heading);
            if (state == State.Llega && left < 0.55f) want = transform.eulerAngles.y;   // los últimos pasos ya mirando a su sitio
            heading = Mathf.SmoothDampAngle(heading, want, ref headingV, run ? 0.1f : kind == Kind.Coro ? 0.28f : osa != null ? 0.22f : 0.17f, osa != null && !run ? 380f : 900f, Mathf.Max(dt, 1e-4f));
            Vector3 pos = Vector3.Lerp(a, b, gone / len);
            if (osa != null && salto >= 0f && salto <= 1f) pos.y += hop * 4f * salto * (1f - salto);
            else if (hop > 0f && osa == null) pos.y += hop * Mathf.Abs(Mathf.Sin(Mathf.PI * gone / len * Mathf.Max(1f, Mathf.Round(len / 1.2f))));
            float amp = Mathf.Clamp01(v / speed);

            Quaternion face = Cara(heading);
            if (osa != null) { osa.Mueve(pos, face, dt > 0f ? ds / dt : v, ds, run, gone >= len - 0.004f ? -1f : salto, dt); Fin(); return; }
            float lean = 0f, roll = 0f, bob = 0f;
            if (kind == Kind.Coro)
            {
                phase += ds * 4.2f;
                lean = (run ? 15f : 7f) * amp; roll = Mathf.Sin(phase) * 2.6f * amp; bob = Mathf.Sin(phase * 2f) * 0.012f * amp;
            }
            else
            {
                float A = kind == Kind.Kila ? (run ? 26f : 22f) : run ? 36f : 25f;
                float step = 2f * legLen * Mathf.Sin(A * Mathf.Deg2Rad);            // lo que avanza cada paso: así el pie no patina
                // Corriendo, y Kila siempre (patas de 20 cm), hay un tramo en el aire entre pisada y pisada: la zancada es más larga que las piernas.
                float air = run ? (kind == Kind.Kila ? 0.07f : 0.05f) : kind == Kind.Kila ? 0.03f : 0f;
                if (air > 0f) step = Mathf.Max(step, kind == Kind.Kila ? (run ? 0.8f : 0.36f) : 1.05f);
                phase += Mathf.PI * ds / Mathf.Max(0.1f, step);
                lean = (run ? 13f : kind == Kind.Kila ? 9f : 3f) * amp;
                roll = Mathf.Sin(phase) * (kind == Kind.Kila ? 7f : 2.2f) * amp;
                PlaceModel(pos, face * Quaternion.Euler(lean, 0f, roll), 0f);
                Pose(A * amp, face);
                if (Legs) bob = restFoot - (FootY() - (pos.y - transform.position.y));   // el pie más bajo, siempre en el suelo
                bob += air * amp * Mathf.Sin(phase) * Mathf.Sin(phase);              // y en el aire con las piernas abiertas
                int st = Mathf.FloorToInt(phase / Mathf.PI);
                if (st != lastStep && dt > 0f)
                {
                    lastStep = st;
                    var c = Night.Clip(kind == Kind.Kila ? "sfx/kila_paso_" + pasoKila++ % PasosKila : "sfx/step_A_" + Mathf.Abs(st) % 3);
                    if (c != null) StationFind.PlayOneShot(src, c, kind == Kind.Kila ? 0.32f : 0.5f);
                }
            }
            PlaceModel(pos, face * Quaternion.Euler(lean, 0f, roll), bob);
            Fin();
        }

        void Fin()
        {
            if (gone >= len - 0.004f && (state == State.SeVa || Mathf.Abs(Mathf.DeltaAngle(heading, transform.eulerAngles.y)) < 1.5f)) End();
        }

        /// <summary>Coloca el modelo como si el soporte estuviera en p con giro r.</summary>
        void PlaceModel(Vector3 p, Quaternion r, float up)
        {
            model.SetPositionAndRotation(p + Vector3.up * up + r * Vector3.Scale(basePos, transform.lossyScale), r * baseRot);
        }

        void Pose(float A, Quaternion face)
        {
            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];
            Vector3 right = face * Vector3.right;
            for (int i = 0; i < 2; i++)
            {
                float s = Mathf.Sin(phase + (i == 0 ? 0f : Mathf.PI)), c = Mathf.Cos(phase + (i == 0 ? 0f : Mathf.PI));
                float knee = kind == Kind.Kila ? 0f : Mathf.Max(0f, c) * A * 1.5f + A * 0.12f;   // (Kila no tiene rodillas) dobla la rodilla solo cuando la pierna va hacia delante
                Turn(thigh[i], -s * A - knee * 0.3f, right);
                Turn(shin[i], knee, right);
                Turn(foot[i], s * A * 0.55f - knee * 0.45f, right);                           // la suela, casi plana
            }
            float twist = Mathf.Sin(phase) * (kind == Kind.Kila ? 3f : 6f) * A / 36f;
            Turn(spine, twist, Vector3.up); Turn(head, -twist, Vector3.up);          // los hombros, al contrario que las piernas; la cabeza, al frente
            Turn(head, Mathf.Sin(phase * 2f) * 1.6f, right);
        }

        internal static void Turn(Transform t, float deg, Vector3 axis) { if (t != null) t.rotation = Quaternion.AngleAxis(deg, axis) * t.rotation; }

        /// <summary>Parado también respira: cambia el peso de lado despacio y mueve un poco la cabeza.</summary>
        void Idle()
        {
            if (bones == null) return;
            float t = Time.time + seed;
            if (spine != null) spine.localRotation = rest[System.Array.IndexOf(bones, spine)];
            if (head != null) head.localRotation = rest[System.Array.IndexOf(bones, head)];
            Turn(spine, Mathf.Sin(t * 1.3f) * 1.1f, transform.right);
            Turn(spine, Mathf.Sin(t * 0.7f) * 1.4f, transform.forward);
            Turn(head, (Mathf.PerlinNoise(t * 0.35f, seed) - 0.5f) * 14f, Vector3.up);
            Turn(head, (Mathf.PerlinNoise(seed, t * 0.3f) - 0.5f) * 10f, transform.forward);
        }
    }
}

// El Oyente · cabeza (04-12-2026). NO sabe dónde está el jugador: solo oye ruidos (SotanoNoise) y nota el contacto.
//  Patrulla   va de sala en sala (primero las que hace más que no visita) y se para a escuchar.
//  Escucha    un ruido flojo: se para, gira la radio hacia él; si se repite, va a mirar.
//  Investiga  va al último punto donde oyó algo (más rápido si fue fuerte).
//  Busca      revisa las salas, esquinas y escondites cercanos a ese punto, del más cercano al más lejano,
//             saltándose los que ya revisó hace poco (memoria). En los escondites se agacha y mira dentro.
//  Esquinas   antes de doblar una esquina se asoma.
// Si toca al jugador (o lo encuentra en el escondite que está revisando), lo atrapa.
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class OyenteMind : MonoBehaviour
    {
        public enum State { Patrol, Listen, Investigate, Search, Peek, CheckHide, Caught }

        public int wallMask = 1;
        public State Now { get; private set; } = State.Patrol;
        public string StateName => Now.ToString();
        /// <summary>Resumen para el registro de la prueba.</summary>
        public string Trace => $"{Now} pos={transform.position:F1} vel={(body != null ? body.Velocity.magnitude : 0f):F2} ruta={ri}/{route.Count}" +
                               (ri < route.Count ? $" sig={route[ri]:F1}" : "") + (currentTarget != null ? $" obj={currentTarget.name}" : "") +
                               $" fps={1f / Mathf.Max(1e-4f, Time.smoothDeltaTime):F0} agachado={(body != null ? body.Crouch01 : 0f):F2} tropieza={(body != null && body.Stumbling)}";

        // memoria
        public Vector3? LastHeard { get; private set; }
        public float LastHeardTime { get; private set; } = -99f;
        public float Suspicion { get; private set; }
        readonly Dictionary<SotanoNode, float> checkedAt = new Dictionary<SotanoNode, float>();
        readonly Dictionary<string, float> roomVisit = new Dictionary<string, float>();
        public IReadOnlyDictionary<SotanoNode, float> Checked => checkedAt;

        // contadores para la prueba
        public int Heard, Ignored, Investigations, Searches, HidesChecked, Peeks, Catches, Revisits;
        public SotanoNode LastHideChecked { get; private set; }

        OyenteBody body;
        SotanoDirector dir;
        readonly List<Vector3> route = new List<Vector3>();
        readonly List<SotanoNode> routeNodes = new List<SotanoNode>();
        int ri;
        bool hunting;
        float waitUntil, stateT;
        Vector3 listenAt;
        readonly Queue<SotanoNode> searchList = new Queue<SotanoNode>();
        SotanoNode currentTarget;
        AudioSource radio;

        void Awake()
        {
            body = GetComponent<OyenteBody>();
            dir = FindAnyObjectByType<SotanoDirector>();
        }

        void OnEnable() { SotanoNoise.OnNoise += Hear; }
        void OnDisable() { SotanoNoise.OnNoise -= Hear; }

        void Start()
        {
            if (body.Head != null)
            {
                radio = body.Head.gameObject.AddComponent<AudioSource>();
                radio.clip = SotanoSfx.Static; radio.loop = true; radio.spatialBlend = 1f;
                radio.minDistance = 1f; radio.maxDistance = 16f; radio.rolloffMode = AudioRolloffMode.Linear; radio.volume = 0.35f;
                radio.Play();
            }
            Patrol();
        }

        // ------------------------------------------------------------ oído
        void Hear(Noise n)
        {
            if (Now == State.Caught || n.what == "oyente") return;
            Vector3 ear = body.Head != null ? body.Head.position : transform.position + Vector3.up * 1.9f;
            float eff = SotanoNoise.Audible(n, ear, wallMask);
            float d = Vector3.Distance(Flat(n.pos), Flat(transform.position));
            if (d > eff) { Ignored++; return; }
            float strength = 1f - d / Mathf.Max(0.01f, eff);
            Heard++;
            body.Alert(n.pos);   // la radio gira de golpe hacia el ruido
            Suspicion = Mathf.Clamp01(Suspicion + 0.25f + strength * 0.6f);
            if (strength > 0.35f || Suspicion > 0.6f) Investigate(n.pos, strength > 0.6f || Suspicion > 0.9f);
            else if (Now == State.Patrol || Now == State.Search || Now == State.Listen) { Now = State.Listen; listenAt = n.pos; waitUntil = Time.time + 2.2f; body.Steer(Vector3.zero); unverified = true; }
            // memoria: el último punto oído, aunque fuera flojo
            LastHeard = n.pos; LastHeardTime = Time.time;
        }

        // ------------------------------------------------------------ órdenes
        public void Investigate(Vector3 p, bool hunt)
        {
            LastHeard = p; LastHeardTime = Time.time;
            Investigations++; unverified = false;
            Now = State.Investigate; hunting = hunt;
            searchList.Clear();
            PathTo(p, true);
        }

        void Patrol()
        {
            Now = State.Patrol; hunting = false; unverified = false;
            SotanoNode best = null; float bestT = float.MaxValue;
            foreach (var n in SotanoGraph.All)
            {
                if (n.kind != NodeKind.Room) continue;
                if (Vector3.Distance(n.Pos, transform.position) < 2.5f) continue;
                roomVisit.TryGetValue(n.room ?? n.name, out float tv);
                tv += Random.value * 6f;   // un poco de azar
                if (tv < bestT) { bestT = tv; best = n; }
            }
            currentTarget = best;
            if (best != null) PathTo(best.Pos, false);
        }

        void BeginSearch()
        {
            Now = State.Search; Searches++;
            searchList.Clear();
            if (LastHeard == null) { Patrol(); return; }
            var origin = LastHeard.Value;
            var cands = new List<(SotanoNode n, float d)>();
            foreach (var n in SotanoGraph.All)
            {
                if (n.kind == NodeKind.Pass || n.kind == NodeKind.Low) continue;
                float d = Vector3.Distance(n.Pos, origin);
                if (d > 9f) continue;
                if (checkedAt.TryGetValue(n, out float t) && Time.time - t < 90f) { Revisits++; continue; }   // memoria: ya lo miró
                cands.Add((n, d + (n.kind == NodeKind.Hide ? -1.5f : 0f)));   // los escondites, antes
            }
            cands.Sort((a, b) => a.d.CompareTo(b.d));
            for (int i = 0; i < cands.Count && i < 6; i++) searchList.Enqueue(cands[i].n);
            NextSearch();
        }

        void NextSearch()
        {
            if (searchList.Count == 0) { Suspicion *= 0.5f; Patrol(); return; }
            currentTarget = searchList.Dequeue();
            Now = State.Search;
            PathTo(currentTarget.Pos - (currentTarget.kind == NodeKind.Hide ? currentTarget.peek.normalized * 1.05f : Vector3.zero), false);
        }

        // ------------------------------------------------------------ caminos
        void PathTo(Vector3 p, bool exact)
        {
            route.Clear(); routeNodes.Clear(); ri = 0; peekedAt = -1;
            var a = SotanoGraph.Nearest(transform.position, true, wallMask, true);
            var b = SotanoGraph.Nearest(p, true, wallMask, true);   // los escondites son hojas: nunca se pasa por dentro
            var path = SotanoGraph.Path(a, b);
            if (path != null)
                foreach (var n in path) { route.Add(n.Pos); routeNodes.Add(n); }
            route.Add(p); routeNodes.Add(null);
            // si ya está más cerca del segundo punto que del primero, se salta el primero
            if (route.Count > 2 && Vector3.Distance(transform.position, route[1]) < Vector3.Distance(route[0], route[1])) ri = 1;
        }

        bool FollowRoute()
        {
            if (ri >= route.Count) { body.Steer(Vector3.zero); return true; }
            if (body.Fallen) { body.Steer(Vector3.zero); return false; }   // en el suelo: espera a levantarse
            Vector3 to = route[ri] - transform.position; to.y = 0f;
            float reach = ri == route.Count - 1 ? 0.35f : 0.55f;
            // esquina (04-12, fran: «que se pueda asomar por las esquinas»): se para ANTES de doblar, todavía tapado por
            // el muro, y se asoma con la radio agarrándose al canto con el brazo largo
            {
                var cn = routeNodes[ri];
                if (cn != null && cn.kind == NodeKind.Corner && ri + 1 < route.Count && peekedAt != ri && to.magnitude < 1.35f && to.magnitude > reach)
                {
                    Vector3 next = route[ri + 1] - route[ri]; next.y = 0f;
                    if (next.sqrMagnitude > 0.01f && (Vector3.Angle(to, next) > 35f || cn.peek.sqrMagnitude > 0.01f))
                    {
                        peekedAt = ri;
                        prevState = Now; Now = State.Peek; Peeks++;
                        // mira hacia donde sigue el camino, desde detrás del muro
                        peekDir = (route[ri] + next.normalized * 2.5f - transform.position); peekDir.y = 0f; peekDir.Normalize();
                        waitUntil = Time.time + (hunting ? 1.1f : 2.2f);
                        body.Steer(Vector3.zero);
                        return false;
                    }
                }
            }
            // recorta las curvas: si desde aquí ya se puede ir derecho al siguiente punto, no hace falta pisar este
            if (ri + 1 < route.Count && to.magnitude < 1.5f && to.magnitude >= reach && (routeNodes[ri] == null || routeNodes[ri].kind != NodeKind.Corner) && WayClear(route[ri + 1]))
            {
                ri++;
                to = route[ri] - transform.position; to.y = 0f;
                reach = ri == route.Count - 1 ? 0.35f : 0.55f;
            }
            if (to.magnitude < reach)
            {
                var node = routeNodes[ri];
                ri++;
                // esquina: si el camino dobla, se asoma antes de seguir (si no se asomó ya al acercarse)
                if (node != null && node.kind == NodeKind.Corner && ri < route.Count && peekedAt != ri - 1)
                {
                    Vector3 next = route[ri] - transform.position; next.y = 0f;
                    Vector3 came = to.sqrMagnitude > 0.01f ? to : transform.forward;
                    if (Vector3.Angle(transform.forward, next) > 35f || node.peek.sqrMagnitude > 0.01f)
                    {
                        prevState = Now; Now = State.Peek; Peeks++;
                        peekDir = next.sqrMagnitude > 0.01f ? next.normalized : node.peek;
                        waitUntil = Time.time + 1.7f;
                        body.Steer(Vector3.zero);
                        return false;
                    }
                }
                if (ri >= route.Count) { body.Steer(Vector3.zero); return true; }
                to = route[ri] - transform.position; to.y = 0f;
            }
            float sp = hunting ? body.huntSpeed : body.walkSpeed;
            // llegada suave al último punto: frena a tiempo (no se pasa de largo ni se mete encima de lo que busca)
            if (ri == route.Count - 1) sp = Mathf.Min(sp, Mathf.Sqrt(2f * 2.0f * Mathf.Max(0f, to.magnitude - 0.3f)) + 0.15f);
            body.Steer(to.normalized * sp);
            return false;
        }

        /// <summary>¿Cabe el cuerpo en línea recta hasta ese punto?</summary>
        bool WayClear(Vector3 p)
        {
            Vector3 a = transform.position, d = p - a; d.y = 0f;
            if (d.magnitude < 0.05f) return true;
            foreach (float h in new[] { 0.55f, 1.2f })
                if (Physics.SphereCast(a + Vector3.up * h, 0.45f, d.normalized, out _, d.magnitude, wallMask, QueryTriggerInteraction.Ignore)) return false;
            return true;
        }

        State prevState;
        Vector3 peekDir;
        int peekedAt = -1;

        // ------------------------------------------------------------ bucle
        void Update()
        {
            if (body == null || !body.Ready) return;
            stateT += Time.deltaTime;
            Suspicion = Mathf.Max(0f, Suspicion - Time.deltaTime * 0.03f);

            // contacto
            if (Now != State.Caught && dir != null && dir.PlayerTouching(transform.position, 0.75f)) { Catch(); return; }

            body.ForceCrouch(0f);
            if (Now != State.Peek) body.Peek(transform.forward, 0f);
            switch (Now)
            {
                case State.Patrol:
                    body.LookAt(null);
                    if (FollowRoute())
                    {
                        if (currentTarget != null) roomVisit[currentTarget.room ?? currentTarget.name] = Time.time;
                        Now = State.Listen; listenAt = transform.position + transform.forward * 4f; waitUntil = Time.time + 2.5f;
                    }
                    break;
                case State.Listen:
                    body.Steer(Vector3.zero);
                    // barre con la radio de un lado a otro, hacia lo último que oyó
                    float sweep = Mathf.Sin(Time.time * 1.4f) * 2.2f;
                    body.LookAt(listenAt + transform.right * sweep + Vector3.up * 1.2f, 0.9f);
                    if (Time.time > waitUntil)
                    {
                        // oyó algo flojo: tras escuchar, va despacio a comprobarlo
                        if (unverified && LastHeard != null && Time.time - LastHeardTime < 20f) { unverified = false; pendingSearch = false; Investigate(LastHeard.Value, false); }
                        else if (pendingSearch) { pendingSearch = false; NextSearch(); }
                        else if (LastHeard != null && Time.time - LastHeardTime < 20f && Suspicion > 0.3f) BeginSearch();
                        else Patrol();
                    }
                    break;
                case State.Investigate:
                    body.LookAt(LastHeard.HasValue ? LastHeard.Value + Vector3.up * 0.8f : (Vector3?)null, 0.6f);
                    if (FollowRoute())
                    {
                        Now = State.Listen; listenAt = LastHeard ?? transform.position; waitUntil = Time.time + 1.8f;
                        Suspicion = Mathf.Max(Suspicion, 0.5f);
                    }
                    break;
                case State.Search:
                    body.LookAt(null);
                    if (FollowRoute())
                    {
                        if (currentTarget != null && currentTarget.kind == NodeKind.Hide)
                        {
                            Now = State.CheckHide; waitUntil = Time.time + 2.4f; stateT = 0f;
                            HidesChecked++; LastHideChecked = currentTarget;
                        }
                        else
                        {
                            if (currentTarget != null) checkedAt[currentTarget] = Time.time;
                            Now = State.Listen; listenAt = transform.position + transform.forward * 3f; waitUntil = Time.time + 1.4f;
                            pendingSearch = true;
                        }
                    }
                    break;
                case State.CheckHide:
                {
                    body.Steer(Vector3.zero);
                    var h = currentTarget;
                    Vector3 face = h != null ? (h.Pos - transform.position) : transform.forward; face.y = 0f;
                    body.Face(face);
                    body.ForceCrouch(0.55f);
                    if (h != null) body.LookAt(h.Pos + Vector3.up * 0.9f, 1f);
                    if (stateT > 1.2f && h != null && dir != null && dir.PlayerHiddenAt(h)) { Catch(); return; }
                    if (Time.time > waitUntil)
                    {
                        if (h != null) checkedAt[h] = Time.time;
                        NextSearch();
                    }
                    break;
                }
                case State.Peek:
                    body.Steer(Vector3.zero);
                    body.Peek(peekDir, 1f);
                    if (Time.time > waitUntil) Now = prevState;
                    break;
                case State.Caught:
                    body.Steer(Vector3.zero);
                    break;
            }
            if (Now != State.Listen) pendingSearch = false;

            // cuerpo: ánimo (cambia respiración, prisa, olfateo y espasmos) y estática que falla con los espasmos
            body.SetMood(Now == State.Listen || Now == State.CheckHide || Now == State.Peek ? OyenteBody.Mood.Listen
                         : hunting && Now == State.Investigate ? OyenteBody.Mood.Hunt : OyenteBody.Mood.Calm);
            if (radio != null)
            {
                float g = body.Glitch01;
                radio.pitch = 1f + (g > 0.05f ? Random.Range(-0.35f, 0.35f) * g : 0f);
                radio.volume = 0.35f + 0.4f * g;
            }
        }

        bool pendingSearch, unverified;

        void Catch()
        {
            Catches++;
            if (Now == State.CheckHide && currentTarget != null) checkedAt[currentTarget] = Time.time;   // ese escondite ya lo miró
            Now = State.Caught;
            body.Steer(Vector3.zero);
            if (dir != null) dir.PlayerCaught(this);
        }

        /// <summary>Tras atrapar: vuelve a patrullar desde otro punto, sin recordar dónde estaba el jugador.</summary>
        public void ResetAfterCatch(Vector3 p, Quaternion r)
        {
            body.Teleport(p, r);
            LastHeard = null; Suspicion = 0f; searchList.Clear();
            Patrol();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}





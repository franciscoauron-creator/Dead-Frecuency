using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    /// <summary>
    /// Poses del Coro v2 con sus huesos, según dónde esté (oficina, cámaras y susto). Se aplica cada fotograma encima de
    /// la pose de reposo, antes de los muelles de la ropa (CoroSpringBones), que reaccionan a los cambios:
    ///  - inclinación del cuerpo, cuellos estirados hacia su objetivo (la cámara que lo graba o la oficina) y brazos;
    ///  - las cabezas miran alrededor despacio y, cuando lo vigilas por la cámara de su sala, se giran de golpe hacia ti;
    ///  - de vez en cuando una cabeza da un tirón, como un muñeco.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class CoroPoser : MonoBehaviour
    {
        public enum Pose { Idle, Peek, Out, Corridor, Hunch, Door, Lunge }

        public Pose pose = Pose.Idle;
        public Transform target;      // cámara CCTV de su sala, la oficina (puerta) o la cámara del jugador (susto)
        public string room;           // para saber si lo están vigilando

        [Header("Guion (susto): con scripted, estos valores mandan sobre la pose")]
        public bool scripted;
        public float sLean, sSide, sReach, sDown;
        public float armRaiseL, armRaiseR;      // brazo entero hacia delante/arriba (º; 90 = horizontal al frente)
        public float forearmL, forearmR;        // codo (º, positivo = doblarlo más)
        public float armInward;                 // juntar las manos hacia el centro (º), para agarrar
        public float stareForce = -1f;          // ≥0: fija cuánto te miran las cabezas
        public float handIK;                    // 0-1: las manos van a handTarget, cada una por su lado (agarrar el cuello)
        public Vector3 handTarget;
        public float handSpread = 0.08f;        // media separación entre las manos (m)
        public readonly float[] handW = { 1f, 1f };   // peso del IK por mano (0 = arm.L, 1 = arm.R): puñetazos con una sola
        public float surround;                  // 0-1: las tres cabezas te rodean (izquierda, arriba, derecha) en vez de amontonarse
        public float neckStretch = 1f;          // >1: los cuellos se alargan
        public float sideKick;                  // sacudida lateral extra del cuerpo (º) cuando le golpeas
        public float surroundSpread = 0.32f;    // separación lateral de las cabezas de los lados al rodearte (m)

        // Cabeza fija: se queda clavada donde estaba (posición y giro) aunque el cuerpo se mueva al golpear.
        int lockHead = -1;
        Vector3 lockPos;
        Quaternion lockRot;

        /// <summary>La cabeza que queda en medio vista desde 'view' (la de los lados son las otras dos).</summary>
        public int MiddleHead(Transform view)
        {
            float[] x = new float[3];
            for (int h = 0; h < 3; h++) x[h] = head[h] != null ? view.InverseTransformPoint(HeadCenter(h)).x : 0f;
            for (int h = 0; h < 3; h++)
            {
                int lower = 0;
                for (int o = 0; o < 3; o++) if (x[o] < x[h]) lower++;
                if (lower == 1) return h;
            }
            return 1;
        }

        public void LockHead(int h)
        {
            if (h < 0 || h > 2 || head[h] == null) { lockHead = -1; return; }
            lockHead = h; lockPos = HeadCenter(h); lockRot = head[h].rotation;
        }

        public void UnlockHead() { lockHead = -1; }

        public Vector3 HeadCenterOf(int h) => head[h] != null ? HeadCenter(h) : transform.position;

        /// <summary>Sitios fijos para las tres cabezas (en el mundo) y punto al que miran todas.</summary>
        public bool headGoalsOn;
        public readonly Vector3[] headGoal = new Vector3[3];
        public Vector3 headLook;
        public Vector3 headUp = Vector3.up;      // hacia dónde apunta la coronilla de las cabezas fijas

        /// <summary>Índices de las cabezas ordenadas de izquierda a derecha vistas desde 'view'.</summary>
        public int[] HeadsLeftToRight(Transform view)
        {
            int[] o = { 0, 1, 2 };
            System.Array.Sort(o, (p, q) => view.InverseTransformPoint(HeadCenter(p)).x.CompareTo(view.InverseTransformPoint(HeadCenter(q)).x));
            return o;
        }
        public bool noTwitch;

        struct P
        {
            public float lean, side, reach, down, arms;
            public P(float lean, float side, float reach, float down, float arms) { this.lean = lean; this.side = side; this.reach = reach; this.down = down; this.arms = arms; }
            public static P Lerp(P a, P b, float t) => new P(Mathf.Lerp(a.lean, b.lean, t), Mathf.Lerp(a.side, b.side, t), Mathf.Lerp(a.reach, b.reach, t),
                                                            Mathf.Lerp(a.down, b.down, t), Mathf.Lerp(a.arms, b.arms, t));
        }

        // inclinación hacia el objetivo, inclinación lateral, cuánto estira los cuellos (0-1), cabezas gachas (º), brazos (º)
        static P Params(Pose p)
        {
            switch (p)
            {
                case Pose.Peek: return new P(10f, 0f, 0.65f, 0f, 0f);       // asomado: los cuellos salen por la abertura del telón
                case Pose.Out: return new P(4f, 0f, 0.25f, -5f, 25f);       // fuera del telón, el libro en alto
                case Pose.Corridor: return new P(12f, 0f, 0.45f, 0f, 10f);  // avanzando por el pasillo
                case Pose.Hunch: return new P(22f, 0f, 0.05f, 30f, 30f);    // encorvado sobre el generador
                case Pose.Door: return new P(16f, 6f, 0.6f, -5f, 15f);      // en la puerta, los cuellos hacia la oficina
                case Pose.Lunge: return new P(18f, 0f, 0.7f, -10f, 40f);    // el susto
                default: return new P(0f, 0f, 0.1f, 10f, 0f);
            }
        }

        Transform chest, spine;
        readonly Transform[,] neck = new Transform[3, 3];
        readonly Transform[] head = new Transform[3], headEnd = new Transform[3], forearm = new Transform[2], arm = new Transform[2];
        readonly List<Transform> posed = new List<Transform>();
        readonly List<Quaternion> rest = new List<Quaternion>();
        readonly Vector3[] faceLocal = new Vector3[3], upLocal = new Vector3[3];
        readonly float[] seed = new float[3];
        readonly Vector3[,] stretchRest = new Vector3[3, 3];
        readonly int[] slot = new int[3];
        bool faceReady;
        P cur;
        bool curSet;
        float stare;                  // 0 = cada cabeza a lo suyo, 1 = las tres te miran
        float twitchUntil, nextTwitch;
        int twitchHead;
        Vector3 twitchAxis;
        static CctvController cctv;

        void Awake()
        {
            chest = StationFind.FindDeep(transform, "chest");
            spine = StationFind.FindDeep(transform, "spine");
            Add(chest);
            for (int h = 0; h < 3; h++)
            {
                for (int k = 0; k < 3; k++) Add(neck[h, k] = StationFind.FindDeep(transform, "neck" + h + "_" + (k + 1)));
                Add(head[h] = StationFind.FindDeep(transform, "head" + h));
                headEnd[h] = head[h] != null ? StationFind.FindDeep(head[h], "head" + h + "_end") : null;
                seed[h] = Random.value * 100f;
            }
            Add(arm[0] = StationFind.FindDeep(transform, "arm.L"));
            Add(arm[1] = StationFind.FindDeep(transform, "arm.R"));
            Add(forearm[0] = StationFind.FindDeep(transform, "forearm.L"));
            Add(forearm[1] = StationFind.FindDeep(transform, "forearm.R"));
            nextTwitch = Time.time + Random.Range(2f, 5f);
            for (int h = 0; h < 3; h++)
                for (int k = 0; k < 3; k++)
                {
                    Transform c = k < 2 ? neck[h, k + 1] : head[h];
                    stretchRest[h, k] = c != null ? c.localPosition : Vector3.zero;
                }
            // El Coro es rígido (su malla va entera con 'root'): los huesos se quedan en reposo para que las cabezas
            // que usa el juego (HeadCenterOf, encuadres) coincidan con las de la malla.
            enabled = false;
        }

        void Add(Transform t)
        {
            if (t == null) return;
            posed.Add(t);
            rest.Add(t.localRotation);
        }

        Transform[] hand;

        /// <summary>IK sencillo (CCD de brazo y antebrazo): cada mano va a su lado del objetivo, sin cruzarse.</summary>
        void ReachHands(Transform front)
        {
            if (hand == null) hand = new[] { StationFind.FindDeep(transform, "hand.L"), StationFind.FindDeep(transform, "hand.R") };
            Vector3 dir = StationFind.Flat(handTarget - front.position);
            if (dir.sqrMagnitude < 1e-4f) dir = front.forward;
            Vector3 lateral = Vector3.Cross(Vector3.up, dir.normalized);
            for (int s = 0; s < 2; s++)
            {
                if (arm[s] == null || forearm[s] == null || hand[s] == null) continue;
                // Cada mano a su lado según dónde está su hombro: así nunca se cruzan.
                float side = Mathf.Sign(Vector3.Dot(arm[s].position - front.position, lateral));
                Vector3 tgt = handTarget + lateral * side * handSpread;
                for (int it = 0; it < 4; it++)
                    foreach (Transform b in new[] { forearm[s], arm[s] })
                    {
                        Quaternion q = Quaternion.FromToRotation(hand[s].position - b.position, tgt - b.position);
                        b.rotation = Quaternion.Slerp(Quaternion.identity, q, handIK * handW[s]) * b.rotation;
                    }
                AimElbow(arm[s], forearm[s], hand[s], Vector3.down * 0.7f + lateral * side, handIK * handW[s]);
            }
        }

        Vector3 HeadCenter(int h) => headEnd[h] != null ? Vector3.Lerp(head[h].position, headEnd[h].position, 0.45f) : head[h].position + head[h].up * 0.1f;

        void LateUpdate()
        {
            for (int i = 0; i < posed.Count; i++) posed[i].localRotation = rest[i];
            for (int h = 0; h < 3; h++)
                for (int k = 0; k < 3; k++)
                {
                    Transform c = k < 2 ? neck[h, k + 1] : head[h];
                    if (c != null) c.localPosition = stretchRest[h, k] * neckStretch;
                }
            Transform front = transform.parent != null ? transform.parent : transform;
            if (!faceReady)
            {
                // El modelo mira al frente de su soporte (igual que en la noche 3): de ahí sale el "frente" de cada cara.
                for (int h = 0; h < 3; h++) if (head[h] != null) faceLocal[h] = Quaternion.Inverse(head[h].rotation) * front.forward;
                // Y su coronilla (hacia arriba en reposo): con frente + coronilla el giro de la cabeza queda bien definido.
                for (int h = 0; h < 3; h++) if (head[h] != null) upLocal[h] = Quaternion.Inverse(head[h].rotation) * Vector3.up;
                faceReady = true;
            }
            P want = scripted ? new P(sLean, sSide, sReach, sDown, 0f) : Params(pose);
            if (!curSet) { cur = want; curSet = true; }
            cur = scripted ? want : P.Lerp(cur, want, 1f - Mathf.Exp(-Time.deltaTime * 3f));

            Vector3 tp = target != null ? target.position : front.position + front.forward * 3f + Vector3.up * 1.5f;
            Vector3 fwd = StationFind.Flat(tp - front.position);
            fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : front.forward;
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;

            if (chest != null)
                chest.rotation = Quaternion.AngleAxis(cur.lean, right) * Quaternion.AngleAxis(cur.side + sideKick, fwd) * chest.rotation;
            for (int s = 0; s < 2; s++)
                if (forearm[s] != null) forearm[s].rotation = Quaternion.AngleAxis(-cur.arms, right) * forearm[s].rotation;
            if (scripted)
                for (int s = 0; s < 2; s++)
                {
                    if (arm[s] == null) continue;
                    // El lado del brazo respecto al cuerpo (izquierda/derecha del modelo, sin suponer ejes del FBX).
                    float side = Mathf.Sign(Vector3.Dot(arm[s].position - front.position, right));
                    arm[s].rotation = Quaternion.AngleAxis(-side * armInward, Vector3.up) * Quaternion.AngleAxis(-(s == 0 ? armRaiseL : armRaiseR), right) * arm[s].rotation;
                    if (forearm[s] != null)
                        forearm[s].rotation = Quaternion.AngleAxis(-(s == 0 ? forearmL : forearmR), right) * forearm[s].rotation;
                }

            if (handIK > 0f) ReachHands(front);

            bool watched = pose == Pose.Door || pose == Pose.Lunge;
            if (!watched && room != null)
            {
                if (cctv == null) cctv = FindAnyObjectByType<CctvController>();
                watched = cctv != null && cctv.WatchedRoom == room;
            }
            // Te mira de golpe; deja de mirarte despacio.
            stare = Mathf.MoveTowards(stare, watched ? 1f : 0f, Time.deltaTime * (watched ? 5f : 0.6f));
            if (stareForce >= 0f) stare = stareForce;

            if (!noTwitch && Time.time >= nextTwitch)
            {
                twitchHead = Random.Range(0, 3);
                twitchAxis = Random.onUnitSphere;
                twitchUntil = Time.time + 0.25f;
                nextTwitch = Time.time + Random.Range(3f, 7f);
            }

            for (int h = 0; h < 3; h++)
            {
                if (head[h] == null) continue;
                float t = Time.time * 0.35f + seed[h];
                // Cuellos: cada vértebra se dobla un poco hacia el objetivo, más cuanto más arriba, con un vaivén lento.
                Vector3 baseP = neck[h, 0] != null ? neck[h, 0].position : head[h].position;
                Vector3 reachDir = Vector3.Slerp(Vector3.up, (tp - baseP).normalized, 0.75f);
                if (surround > 0f)
                {
                    // Te rodean: la cabeza de la izquierda va a tu izquierda, la del centro por encima y la de la derecha a tu derecha.
                    if (h == 0)
                    {
                        float[] lat = new float[3];
                        for (int q = 0; q < 3; q++) lat[q] = neck[q, 0] != null ? Vector3.Dot(neck[q, 0].position - front.position, right) : q;
                        for (int q = 0; q < 3; q++) { slot[q] = 0; for (int o = 0; o < 3; o++) if (lat[o] < lat[q]) slot[q]++; }
                    }
                    // Un poco por delante de ti (-fwd) para que las tres entren en la imagen.
                    Vector3 off = slot[h] == 0 ? -right * surroundSpread + Vector3.up * 0.05f : slot[h] == 2 ? right * surroundSpread + Vector3.up * 0.05f : Vector3.up * 0.26f;
                    off -= fwd * 0.22f;
                    reachDir = Vector3.Slerp(reachDir, (tp + off - baseP).normalized, surround);
                }
                for (int k = 0; k < 3; k++)
                {
                    Transform b = neck[h, k];
                    if (b == null) continue;
                    Transform child = k < 2 ? neck[h, k + 1] : head[h];
                    if (child == null) continue;
                    Vector3 dir = child.position - b.position;
                    float w = Mathf.Lerp(cur.reach * (0.35f + 0.2f * k), 0.5f + 0.25f * k, surround);
                    Quaternion bend = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(dir, reachDir), w);
                    Quaternion sway = Quaternion.AngleAxis(7f * (Mathf.PerlinNoise(t, k) - 0.5f) * 2f, Vector3.up)
                                    * Quaternion.AngleAxis(5f * (Mathf.PerlinNoise(k, t) - 0.5f) * 2f, right);
                    b.rotation = sway * bend * b.rotation;
                }
                // Cabeza: mira a su aire (o te mira si la vigilas) y, encima, gacha según la pose.
                Vector3 c = HeadCenter(h);
                Vector3 face = head[h].rotation * faceLocal[h];
                Vector3 wander = Quaternion.AngleAxis(50f * (Mathf.PerlinNoise(t * 0.7f, 10f + h) - 0.5f) * 2f, Vector3.up)
                               * Quaternion.AngleAxis(20f * (Mathf.PerlinNoise(20f + h, t * 0.7f) - 0.5f) * 2f, right) * (tp - c).normalized;
                Vector3 look = Vector3.Slerp(wander, (tp - c).normalized, stare);
                Quaternion turn = Quaternion.FromToRotation(face, look);
                turn.ToAngleAxis(out float ang, out Vector3 axis);
                if (ang > 180f) ang -= 360f;
                turn = Quaternion.AngleAxis(Mathf.Clamp(ang, -75f, 75f), axis);
                head[h].rotation = Quaternion.AngleAxis(cur.down * (1f - stare), right) * turn * head[h].rotation;
                if (h == twitchHead && Time.time < twitchUntil)
                    head[h].rotation = Quaternion.AngleAxis(28f, twitchAxis) * head[h].rotation;
            }
            KeepHeadsOut();
            if (lockHead >= 0)
            {
                for (int it = 0; it < 3; it++) PushHead(lockHead, lockPos);
                head[lockHead].rotation = lockRot;
            }
            if (headGoalsOn)
            {
                // Cada cabeza a su sitio fijo (en el mundo) y mirando a headLook: no se mueven aunque el cuerpo golpee.
                for (int it = 0; it < 4; it++)
                    for (int h = 0; h < 3; h++) if (head[h] != null) PushHead(h, headGoal[h]);
                for (int h = 0; h < 3; h++)
                {
                    if (head[h] == null) continue;
                    Vector3 to = headLook - HeadCenter(h);
                    if (to.sqrMagnitude < 1e-6f) continue;
                    // Mirar con la coronilla hacia headUp: sin esto la cabeza puede quedar boca abajo o dar la vuelta entera.
                    Quaternion look = Quaternion.LookRotation(to, headUp);
                    Quaternion local = Quaternion.LookRotation(faceLocal[h], upLocal[h]);
                    head[h].rotation = look * Quaternion.Inverse(local);
                }
            }
        }

        // ------------------------------------------------------------------ Colisiones de las cabezas
        const float BodyRadius = 0.40f;   // radio del cuerpo (capa ~0,30) + radio de la cabeza (~0,10)
        const float HeadGap = 0.23f;      // distancia mínima entre centros de dos cabezas

        /// <summary>Ninguna cabeza se mete en el cuerpo ni en otra cabeza: si pasa, se gira la base de su cuello
        /// (que nace en el cuello de oro) para sacarla. Se aplica al final de cada pose, sea la que sea.</summary>
        void KeepHeadsOut()
        {
            if (spine == null || head[0] == null) return;
            Vector3 collar = Vector3.zero; int nc = 0;
            for (int h = 0; h < 3; h++) if (neck[h, 0] != null) { collar += neck[h, 0].position; nc++; }
            if (nc == 0) return;
            collar /= nc;
            Vector3 a = transform.position, ab = collar - a;   // de los pies (bajo del hábito) al cuello de oro
            Vector3 bodyFwd = (transform.parent != null ? transform.parent : transform).forward;
            for (int it = 0; it < 3; it++)
            {
                for (int h = 0; h < 3; h++)
                {
                    if (head[h] == null || neck[h, 0] == null) continue;
                    Vector3 c = HeadCenter(h);
                    float t = Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude);
                    Vector3 q = a + ab * t;
                    Vector3 d = c - q;
                    if (d.magnitude >= BodyRadius) continue;
                    // Por encima del cuello de oro no hay cuerpo (es donde nacen los cuellos).
                    if (t >= 0.999f && Vector3.Dot(c - collar, ab.normalized) > 0.05f) continue;
                    Vector3 dir = d.sqrMagnitude > 1e-6f ? d.normalized : bodyFwd;
                    PushHead(h, q + dir * BodyRadius);
                }
                for (int i = 0; i < 3; i++)
                    for (int j = i + 1; j < 3; j++)
                    {
                        if (head[i] == null || head[j] == null) continue;
                        Vector3 ci = HeadCenter(i), cj = HeadCenter(j), dij = cj - ci;
                        float dist = dij.magnitude;
                        if (dist >= HeadGap) continue;
                        Vector3 n = dist > 1e-5f ? dij / dist : Vector3.Cross(Vector3.up, bodyFwd).normalized;
                        float push = (HeadGap - dist) * 0.5f;
                        PushHead(i, ci - n * push);
                        PushHead(j, cj + n * push);
                    }
            }
        }

        /// <summary>Lleva el centro de la cabeza h hacia 'want' girando la base y la mitad de su cuello.</summary>
        void PushHead(int h, Vector3 want)
        {
            for (int k = 0; k < 2; k++)
            {
                Transform b = neck[h, k];
                if (b == null) continue;
                Vector3 from = HeadCenter(h) - b.position, to = want - b.position;
                if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f) continue;
                b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), k == 0 ? 0.7f : 1f) * b.rotation;
            }
        }

        /// <summary>Gira el brazo sobre el eje hombro-mano (sin mover la mano) para que el codo apunte a 'pole'.</summary>
        public static void AimElbow(Transform upper, Transform fore, Transform hand, Vector3 pole, float w)
        {
            if (upper == null || fore == null || hand == null || w <= 0f) return;
            Vector3 axis = hand.position - upper.position;
            if (axis.sqrMagnitude < 1e-6f) return;
            axis.Normalize();
            Vector3 cur = Vector3.ProjectOnPlane(fore.position - upper.position, axis);
            Vector3 want = Vector3.ProjectOnPlane(pole, axis);
            if (cur.sqrMagnitude < 1e-6f || want.sqrMagnitude < 1e-6f) return;
            float ang = Vector3.SignedAngle(cur, want, axis) * w;
            upper.rotation = Quaternion.AngleAxis(ang, axis) * upper.rotation;
        }
    }
}

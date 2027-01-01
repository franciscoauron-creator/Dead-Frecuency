// El Oyente · cuerpo con movimiento 100 % procedural. Sin clips de animación.
// v3 (04-12-2026, fran: «mejora las animaciones procedurales»): más detalle en todas las capas.
// El paquete Animation Rigging NO está instalado (es una descarga y necesita el visto bueno de fran), así que el IK es
// propio: TwoBoneIK analítico en las piernas y CCD en el brazo largo, con los huesos ik_* del rig como reposo.
//  - Pasos con curva: el pie sube rápido y baja más despacio; al apoyar, la pelvis recibe un golpe (muelle) y el pie
//    se hunde un poco. La pierna derecha (más fina y corta) a veces arrastra la punta al salir y a veces cede (tropiezo).
//  - Cojera: el peso cae hacia la pierna corta cuando la buena está en el aire (la pelvis se ladea y baja).
//  - El brazo largo es una tercera pata: arrastra los nudillos antes de levantarlos, apoya el peso al plantarlos y,
//    quieto, los recoloca arrastrándolos o da golpecitos. Al tropezar estira el brazo para no caerse.
//  - Columna (lumbar_01/02 + spine_01..04): respiración que sube como una onda (más rápida al cazar, contenida al
//    escuchar), contrapeso a la cojera, giro al andar, agacharse suave según el techo y asomarse ladeándose.
//  - Cabeza (la radio): sigue lo que oye con retraso (muelle); un ruido la hace girar de golpe (con rebote) y el cuerpo
//    la sigue. Al escuchar inclina la radio y «olfatea» (cabeceos cortos).
//  - Espasmos de la radio: tirones bruscos de la cabeza, el brazo corto y el pecho (Glitch01 sube: OyenteMind distorsiona
//    la estática con eso).
//  - Brazo corto: tiembla siempre, se agita al cazar y da sacudidas en los espasmos.
//  - Cables colgantes (huesos cable_*): cadenas con física (verlet) que se balancean con el movimiento.
//  - Micro-movimientos en reposo: el peso pasa de una pierna a otra, la columna se recoloca y la cabeza hace tics.
// v4 (04-12-2026, fran: «más detalle en las animaciones», «otro brazo mucho más corto», «un cóccix móvil»):
//  - Tercer brazo (arm_mini_*): pegado al pecho, tiembla; de vez en cuando se estira y agarra el aire (más a menudo al
//    escuchar o cazar); sacudidas en los espasmos.
//  - Cóccix (tail_*): cola corta con muelle: se balancea contra la cadera al andar, se retrasa en los giros, se encoge
//    al agacharse o escuchar, se levanta al cazar y da latigazos en los espasmos.
//  - Inercia: el tronco se inclina al arrancar y se echa atrás al frenar (con rebote).
//  - Cabeceo al apoyar el peso y balanceo del pie (despega de punta, apoya de talón).
//  - El brazo corto tantea hacia lo que escucha.
//  - Muelles con subpasos fijos (estables aunque baje la tasa de fotogramas; antes podían dar NaN).
// v5 (29-12-2026, fran: «que tenga un movimiento más natural»):
//  - Marcha con reloj de fase (StepLimbs/Gait): cada extremidad tiene su turno en la zancada. Antes daba el paso la que
//    quedaba lejos y la izquierda siempre iba primero: corriendo, la derecha no llegaba a pisar y colgaba detrás.
//    Orden de cojo con muleta: brazo largo y pierna corta a la vez, los dos pies en el suelo, pierna buena, y otra vez.
//  - El pie cae donde va a hacer falta: por delante de la cadera, contando lo que andará y girará hasta apoyar.
//  - El cuerpo no va a velocidad constante: se apresura sobre la pierna corta y se demora sobre la buena.
//  - La cadera baja lo justo para que la pierna de apoyo llegue al suelo, gira con la zancada y se echa sobre quien pisa.
//  - Gira con aceleración (antes, a 140°/s de golpe), afloja en las curvas y anda hacia donde mira.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency.Sotano
{
    public class OyenteBody : MonoBehaviour
    {
        public enum Mood { Calm, Listen, Hunt }

        // ------------------------------------------------------------ ajustes
        public float walkSpeed = 1.05f, huntSpeed = 1.9f, turnRate = 140f;
        public float stumbleChance = 0.12f;
        public LayerMask groundMask = ~0;
        public float standHeight = 2.15f;   // con las válvulas

        // ------------------------------------------------------------ estado público
        public Vector3 Velocity { get; private set; }
        public float Crouch01 { get; private set; }
        public bool Stumbling => stumbleT > 0f;
        public int Steps { get; private set; }
        public int Stumbles { get; private set; }
        public float MinCeilingSeen { get; private set; } = 99f;
        public float MaxCrouch { get; private set; }
        public float MaxPeek { get; private set; }
        public Transform Head => head;
        public event Action<Vector3, float> OnFootstep;   // punto, volumen (0..1)
        public bool Ready { get; private set; }
        /// <summary>Error del IK de las piernas en el último fotograma (m): lo lejos que queda el tobillo de su objetivo.</summary>
        public float LastIkError { get; private set; }
        /// <summary>0..1: lo «rota» que está la radio ahora (espasmo o chasquido). OyenteMind lo usa para la estática.</summary>
        public float Glitch01 { get; private set; }
        public Mood CurrentMood => mood;
        // contadores de la prueba
        public int Spasms { get; private set; }
        public int Sniffs { get; private set; }
        public int Drags { get; private set; }
        public int Taps { get; private set; }
        public int Alerts { get; private set; }
        public int CableChains => cables.Count;
        public float MaxCableSwing { get; private set; }     // grados respecto a colgar recto
        public float MaxHeadLag { get; private set; }        // grados entre lo que quiere mirar y lo que mira
        public float MaxShortArmSwing { get; private set; }
        public bool HasLumbar => lumbar[0] != null && lumbar[1] != null;
        public bool HasTail => tail[0] != null;
        public bool HasMiniArm => miniArm[0] != null;
        public float MaxTailSwing { get; private set; }      // grados
        public float MaxMiniArmSwing { get; private set; }
        public int Reaches { get; private set; }             // veces que el brazo mini agarra el aire
        public float MaxInertiaLean { get; private set; }

        // ---- paredes, esquinas y caídas (04-12, fran: «partes de su cuerpo atraviesan las paredes», «que se pueda asomar
        //      por las esquinas», «que cuando te esté persiguiendo se pueda caer al suelo»)
        public float bodyRadius = 0.42f;
        public float fallChance = 0.08f;          // por paso de la pierna corta corriendo al cazar
        public bool Fallen => fallT > 0f;
        public int Falls { get; private set; }
        public int WallPushes { get; private set; }
        public int Grips { get; private set; }
        public bool Gripping => gripW > 0.5f;
        public Vector3 GripPoint => gripPoint;
        /// <summary>Lo más que una parte (radio, brazos, cola, cables) se ha metido en una pared DESPUÉS de corregir (m).</summary>
        public float MaxWallPen { get; private set; }
        /// <summary>Lo más baja que ha quedado la radio sobre el suelo al caer (m).</summary>
        public float MinHeadOverFloor { get; private set; } = 9f;
        public static bool MeasurePen;            // la prueba lo enciende: comprueba otra vez tras corregir
        float fallT, fallLen, fallSide = 1f, fall01; Vector3 fallFwd;
        const float FallDrop = 0.5f, FallRise = 1.3f;
        Vector3 gripPoint; float gripW, gripVel; bool gripSearched, gripFound;

        // ---- brazo largo con más vida (05-12, fran: «que el brazo más largo tenga más movimiento»): tantea las paredes al
        //      escuchar, se lanza hacia los ruidos y hacia lo que persigue, y se balancea como un péndulo al andar
        public int Gropes { get; private set; }        // veces que tantea una pared
        public int ArmReaches { get; private set; }    // veces que lanza el brazo hacia un ruido o hacia lo que caza
        public bool Reaching => reachW > 0.7f;
        Vector3 reachP, reachFrom, reachSlide; float reachW, reachVel, armReachT, reachLen, reachCool = 2f; bool reachOn;

        // ------------------------------------------------------------ órdenes (las da OyenteMind)
        Vector3 desiredVel;
        float forceCrouch;
        Vector3? lookTarget; float lookW;
        Vector3 peekDir = Vector3.forward; float peekTarget;
        Mood mood;

        public void Steer(Vector3 v) { v.y = 0f; desiredVel = v; }
        public void ForceCrouch(float a) { forceCrouch = Mathf.Clamp01(a); }
        public void LookAt(Vector3? p, float w = 1f) { lookTarget = p; lookW = Mathf.Clamp01(w); if (p != null) lastLook = p.Value; }
        public void Peek(Vector3 dir, float amount) { dir.y = 0f; if (dir.sqrMagnitude > 1e-4f) peekDir = dir.normalized; peekTarget = Mathf.Clamp01(amount); }
        public void SetMood(Mood m) { mood = m; }
        /// <summary>Un ruido: la radio gira de golpe hacia él (con rebote) y, si está quieto, el cuerpo la sigue.</summary>
        public void Alert(Vector3 p)
        {
            if (!Ready) return;
            Vector3 d = p - head.position;
            if (d.sqrMagnitude < 0.01f) return;
            alertDir = d.normalized; alertT = 0.7f; Alerts++;
            lastLook = p; alertLookT = 1.6f;
            // el brazo largo se lanza hacia el ruido (si no está agarrado ni en el suelo)
            Vector3 fl = p - transform.position; fl.y = 0f;
            if (arm != null && gripW < 0.05f && fallT <= 0f && fl.magnitude > 0.3f)
            {
                StartReach(transform.position + fl.normalized * Mathf.Min(1.5f, fl.magnitude) + Vector3.up * 0.8f, 0.8f, Vector3.down * 0.5f);
                ArmReaches++; reachCool = 1.2f;
            }
            if (UnityEngine.Random.value < 0.5f) StartSpasm(0.18f);   // el susto hace chasquear la radio
        }

        // ------------------------------------------------------------ rig
        Transform model, pelvis, head, neck;
        readonly Transform[] spine = new Transform[4];
        readonly Transform[] lumbar = new Transform[2];
        readonly Transform[] shortArm = new Transform[3];
        readonly Transform[] miniArm = new Transform[3];
        readonly Transform[] tail = new Transform[3];
        readonly Dictionary<Transform, Quaternion> bindRot = new Dictionary<Transform, Quaternion>();
        Vector3 pelvisBindLocal;
        Vector3 headFwdLocal;

        class Limb
        {
            public string name;
            public Transform a, b, c;            // pierna: muslo, espinilla, nudillo (c = tobillo)
            public Transform[] chain;            // brazo: cadena CCD
            public Vector3 tipLocal;             // brazo: punta en el espacio del último hueso
            public float la, lb;
            public Vector3 restLocal, poleLocal; // en el espacio de la raíz
            public Vector3 planted, from, to;
            public bool stepping; public float t, dur, lift, stride;
            public float drag;                   // parte del paso (0..1) que arrastra por el suelo antes de levantar
            public float sinceContact = 9f;      // tiempo desde que apoyó (para hundirse un poco)
            public float press;                  // cuánto peso carga al apoyar (hundimiento)
            public bool weak;
            public float tipLift;                // altura del tobillo/punta sobre el suelo en reposo
            public Vector3 center;               // dónde pisa a mitad del apoyo, andando (espacio de la raíz)
            public bool gait;                    // este paso es de la marcha: su destino se recalcula hasta que casi apoya
            public float s0, share;              // turno en la zancada: cuándo levanta y qué parte está en el aire
            public float roll, load = 1f;        // balanceo del pie y peso que carga, suavizados
        }
        Limb legL, legR, arm;
        readonly List<Limb> limbs = new List<Limb>();

        class Cable
        {
            public Transform[] bones;
            public Vector3[] restDirLocal;       // dirección al siguiente punto en el espacio de cada hueso
            public float[] len;
            public Vector3[] p, prev;            // partículas: 0 = raíz (fija), n = punta
        }
        readonly List<Cable> cables = new List<Cable>();

        float stumbleT, stumbleSide = 1f, idleT;
        // marcha (v5)
        float gaitPhase, gaitW, yawVel, hipDrop, hipDropVel, hipYaw, hipSide; bool gaiting;
        Vector3? faceDir;
        /// <summary>Quieto, se gira hacia aquí dando pasos (hay que pedirlo en cada fotograma).</summary>
        public void Face(Vector3 dir) { dir.y = 0f; if (dir.sqrMagnitude > 1e-4f) faceDir = dir.normalized; }
        float groundY;
        AudioSource stepSrc;

        // capas suavizadas
        float crouchVel, peekAmt, peekVel, lookWs, huntB, listenB;
        Vector3 lastLook;
        float alertLookT;
        Vector3 headDir, headDirVel, slowDir;
        Vector3 alertDir; float alertT;
        float joltPos, joltVel;                   // golpe de la pelvis al apoyar (muelle)
        float breathPhase;
        float spasmT, spasmLen, spasmNext = 3f, spasmTick; Quaternion spasmQ = Quaternion.identity, spasmArmQ = Quaternion.identity;
        float sniffNext = 2f, sniffT;
        float idleActNext = 5f;
        float crackle;
        // v4
        float inertia, inertiaVel; Vector3 prevVel; float prevYaw, yawRate;
        float tailYaw, tailYawVel, tailPitch, tailPitchVel;
        float reachT, reachNext = 4f, reachSide;
        float nod, nodVel;
        Vector3 shortArmAim;

        /// <summary>Muelle amortiguado con subpasos fijos (≤ 8 ms): estable a cualquier tasa de fotogramas.</summary>
        static void Spring(ref float x, ref float v, float target, float k, float c, float dt)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.008f), 1, 40); float h = dt / n;
            for (int i = 0; i < n; i++) { v += ((target - x) * k - v * c) * h; x += v * h; }
            if (float.IsNaN(x) || float.IsInfinity(x) || float.IsNaN(v)) { x = target; v = 0f; }
        }

        static bool Finite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) ||
                                          float.IsInfinity(v.x) || float.IsInfinity(v.y) || float.IsInfinity(v.z));

        static Transform Find(Transform r, string n)
        {
            foreach (var t in r.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t;
            return null;
        }

        void Awake() { Setup(); }

        public void Setup()
        {
            if (Ready) return;
            var smrs = GetComponentsInChildren<SkinnedMeshRenderer>(true);
            if (smrs.Length == 0) { Debug.LogWarning("[Oyente] sin malla con huesos"); return; }
            foreach (var s in smrs) s.updateWhenOffscreen = true;
            model = transform.childCount > 0 ? transform.GetChild(0) : smrs[0].transform;
            pelvis = Find(transform, "pelvis"); head = Find(transform, "head"); neck = Find(transform, "neck");
            for (int i = 0; i < 4; i++) spine[i] = Find(transform, "spine_0" + (i + 1));
            lumbar[0] = Find(transform, "lumbar_01"); lumbar[1] = Find(transform, "lumbar_02");
            for (int i = 0; i < 3; i++) shortArm[i] = Find(transform, "arm_short_L_0" + (i + 1));
            for (int i = 0; i < 3; i++) miniArm[i] = Find(transform, "arm_mini_0" + (i + 1));
            for (int i = 0; i < 3; i++) tail[i] = Find(transform, "tail_0" + (i + 1));
            var tLook = Find(transform, "ik_target_look"); var tHead = Find(transform, "ik_target_head");
            if (pelvis == null || head == null || tLook == null || tHead == null) { Debug.LogWarning("[Oyente] faltan huesos del rig"); return; }

            // Orientar el modelo: la radio mira hacia ik_target_look → +Z de este objeto.
            Vector3 fwd = tLook.position - tHead.position; fwd.y = 0f;
            if (fwd.sqrMagnitude > 1e-4f)
            {
                var q = Quaternion.FromToRotation(fwd.normalized, transform.forward);
                model.rotation = q * model.rotation;
                model.position = transform.position + q * (model.position - transform.position);
            }
            float minY = float.MaxValue;
            foreach (var n in new[] { "ik_target_foot_L", "ik_target_foot_R", "ik_target_arm_long" })
            { var t = Find(transform, n); if (t != null) minY = Mathf.Min(minY, t.position.y); }

            foreach (var t in model.GetComponentsInChildren<Transform>(true)) bindRot[t] = t.localRotation;
            pelvisBindLocal = pelvis.localPosition;
            headFwdLocal = Quaternion.Inverse(head.rotation) * transform.forward;
            headDir = slowDir = transform.forward;

            legL = MakeLeg("L"); legR = MakeLeg("R"); if (legR != null) legR.weak = true;
            arm = MakeArm();
            if (legL != null) limbs.Add(legL);
            if (legR != null) limbs.Add(legR);
            if (arm != null) limbs.Add(arm);
            MakeCables();

            stepSrc = gameObject.AddComponent<AudioSource>();
            stepSrc.spatialBlend = 1f; stepSrc.minDistance = 1.5f; stepSrc.maxDistance = 22f; stepSrc.rolloffMode = AudioRolloffMode.Linear;
            stepSrc.playOnAwake = false;
            groundY = transform.position.y;
            float h = tHead.position.y - transform.position.y;
            Debug.Log($"[Oyente] rig listo: {limbs.Count} extremidades, cabeza a {h:F2} m, pies a {minY - transform.position.y:F2} m, " +
                      $"lumbares {(HasLumbar ? "sí" : "no")}, brazo corto {(shortArm[0] != null ? "sí" : "no")}, brazo mini {(HasMiniArm ? "sí" : "no")}, " +
                      $"cóccix {(HasTail ? "sí" : "no")}, cables {cables.Count}, piernas {(legL != null ? legL.la + legL.lb : 0f):F2}/{(legR != null ? legR.la + legR.lb : 0f):F2} m, cadera a {(legL != null ? legL.a.position.y - transform.position.y : 0f):F2} m");
            prevYaw = transform.eulerAngles.y;
            Ready = limbs.Count == 3;
        }

        Limb MakeLeg(string s)
        {
            var a = Find(transform, $"leg_{s}_thigh"); var b = Find(transform, $"leg_{s}_shin"); var c = Find(transform, $"leg_{s}_knuckle");
            var target = Find(transform, $"ik_target_foot_{s}"); var pole = Find(transform, $"ik_pole_knee_{s}");
            if (a == null || b == null || c == null || target == null) return null;
            var L = new Limb { name = "pierna_" + s, a = a, b = b, c = c };
            L.la = Vector3.Distance(a.position, b.position); L.lb = Vector3.Distance(b.position, c.position);
            L.restLocal = transform.InverseTransformPoint(c.position);
            L.tipLift = c.position.y - transform.position.y;
            L.poleLocal = pole != null ? transform.InverseTransformPoint(pole.position) : L.restLocal + Vector3.forward + Vector3.up * 0.5f;
            L.center = new Vector3(L.restLocal.x, 0f, transform.InverseTransformPoint(a.position).z + (s == "L" ? 0.03f : -0.05f));
            L.restLocal.y = 0f;
            L.stride = s == "L" ? 0.5f : 0.38f;
            L.planted = Ground(transform.TransformPoint(L.restLocal));
            return L;
        }

        Limb MakeArm()
        {
            var chain = new List<Transform>();
            for (int i = 2; i <= 6; i++) { var t = Find(transform, $"arm_long_0{i}"); if (t != null) chain.Add(t); }
            var tip = Find(transform, "ik_target_arm_long");
            if (chain.Count < 3 || tip == null) return null;
            var L = new Limb { name = "brazo", chain = chain.ToArray() };
            var last = L.chain[L.chain.Length - 1];
            L.tipLocal = last.InverseTransformPoint(tip.position);
            L.restLocal = transform.InverseTransformPoint(tip.position);
            L.tipLift = tip.position.y - transform.position.y;
            L.restLocal.y = 0f; L.center = L.restLocal;
            L.stride = 0.62f;
            L.planted = Ground(transform.TransformPoint(L.restLocal));
            return L;
        }

        void MakeCables()
        {
            foreach (char c in "ABCDEFGH")
            {
                var list = new List<Transform>();
                for (int i = 1; i <= 6; i++) { var t = Find(transform, $"cable_{c}_0{i}"); if (t == null) break; list.Add(t); }
                if (list.Count == 0) continue;
                int n = list.Count;
                var C = new Cable { bones = list.ToArray(), restDirLocal = new Vector3[n], len = new float[n], p = new Vector3[n + 1], prev = new Vector3[n + 1] };
                for (int i = 0; i < n; i++)
                {
                    Vector3 next = i + 1 < n ? list[i + 1].position
                                 : list[i].position + (n > 1 ? (list[i].position - list[i - 1].position) : Vector3.down * 0.12f);
                    C.len[i] = Mathf.Max(0.02f, Vector3.Distance(list[i].position, next));
                    C.restDirLocal[i] = Quaternion.Inverse(list[i].rotation) * (next - list[i].position).normalized;
                    C.p[i] = C.prev[i] = list[i].position;
                    if (i == n - 1) C.p[n] = C.prev[n] = next;
                }
                cables.Add(C);
            }
        }

        Vector3 Ground(Vector3 p)
        {
            if (Physics.Raycast(new Vector3(p.x, transform.position.y + 1.2f, p.z), Vector3.down, out var hit, 3.5f, groundMask, QueryTriggerInteraction.Ignore))
                return hit.point;
            return new Vector3(p.x, transform.position.y, p.z);
        }

        float Ceiling(Vector3 p)
        {
            Vector3 o = new Vector3(p.x, groundY + 0.3f, p.z);
            if (Physics.Raycast(o, Vector3.up, out var hit, 3f, groundMask, QueryTriggerInteraction.Ignore)) return hit.distance + 0.3f;
            return 3.3f;
        }

        // ------------------------------------------------------------ bucle
        void Update()
        {
            if (!Ready) return;
            float dt = Mathf.Min(Time.deltaTime, 0.2f);   // a 5 fps sigue a velocidad real (no a cámara lenta)

            // Velocidad: acelera y frena con peso; al tropezar casi se para.
            Vector3 want = desiredVel * (Stumbling ? 0.15f : 1f) * Mathf.Lerp(1f, 0.55f, Crouch01);
            if (want.sqrMagnitude > 0.01f)
            {   // en las curvas afloja y va hacia donde mira el cuerpo, no de lado
                float off = Vector3.SignedAngle(transform.forward, want, Vector3.up), ab = Mathf.Abs(off);
                want = Quaternion.AngleAxis(ab < 110f ? -off * 0.5f : 0f, Vector3.up) * want * Mathf.Lerp(1f, 0.25f, Mathf.InverseLerp(25f, 110f, ab));
            }
            if (fallT > 0f)
            {   // caído: la inercia lo arrastra un poco al caer y luego nada
                fallT -= dt;
                float e = fallLen - fallT;
                want = e < FallDrop ? fallFwd * 0.9f * (1f - e / FallDrop) : Vector3.zero;
                Velocity = Vector3.MoveTowards(Velocity, want, dt * 6f);
                if (fallT <= 0f) { fallT = 0f; }
            }
            else Velocity = Vector3.MoveTowards(Velocity, want, dt * 2.2f);
            // no se mete por las paredes: frena la parte de la velocidad que va contra un muro cercano
            Velocity = SlideAlongWalls(Velocity);
            transform.position += Velocity * (dt * StrideRhythm());
            KeepOffWalls();

            var g = Ground(transform.position);
            groundY = Mathf.Lerp(groundY, g.y, 1f - Mathf.Exp(-dt * 10f));
            transform.position = new Vector3(transform.position.x, groundY, transform.position.z);

            // Giro con peso: arranca y para poco a poco. Hacia donde quiere ir; quieto, hacia donde le piden (Face) o hacia
            // el ruido que le sobresalta.
            Vector3 hv = Velocity; hv.y = 0f;
            {
                Vector3? to = null; float max = turnRate, acc = 420f;
                Vector3 dv = desiredVel; dv.y = 0f;
                if (fallT > 0f) { }
                else if (dv.sqrMagnitude > 0.02f) to = dv;
                else if (faceDir.HasValue) to = faceDir;
                else if (alertT > 0f && alertT < 0.55f && Vector3.Angle(transform.forward, Flat(alertDir)) > 25f) { to = Flat(alertDir); max = 200f; acc = 1100f; }
                float wantYaw = to.HasValue ? Mathf.Clamp(Vector3.SignedAngle(transform.forward, to.Value, Vector3.up) * 3.4f, -max, max) : 0f;
                yawVel = Mathf.MoveTowards(yawVel, wantYaw, acc * dt);
                if (Mathf.Abs(yawVel) > 0.01f) transform.rotation = Quaternion.AngleAxis(yawVel * dt, Vector3.up) * transform.rotation;
                faceDir = null;
            }

            // Techo: delante y encima. Si no cabe, se agacha (suave, con muelle).
            float c0 = Ceiling(transform.position), c1 = Ceiling(transform.position + transform.forward * 0.7f);
            float ceil = Mathf.Min(c0, c1);
            MinCeilingSeen = Mathf.Min(MinCeilingSeen, ceil);
            float need = Mathf.Clamp01((standHeight + 0.05f - ceil) / 0.8f);
            float cr = Mathf.Max(need, forceCrouch);
            Crouch01 = Mathf.Clamp01(Mathf.SmoothDamp(Crouch01, cr, ref crouchVel, need > Crouch01 ? 0.22f : 0.45f, 3f, dt));
            MaxCrouch = Mathf.Max(MaxCrouch, Crouch01);

            peekAmt = Mathf.SmoothDamp(peekAmt, fallT > 0f ? 0f : peekTarget, ref peekVel, 0.35f, 4f, dt);
            MaxPeek = Mathf.Max(MaxPeek, peekAmt);
            UpdateGrip(dt);
            UpdateArmReach(dt);
            fall01 = FallCurve();
            if (stumbleT > 0f) stumbleT -= dt;
            idleT = hv.magnitude < 0.05f ? idleT + dt : 0f;
            alertT = Mathf.Max(0f, alertT - dt);
            alertLookT = Mathf.Max(0f, alertLookT - dt);

            // Transiciones suaves entre estados.
            huntB = Mathf.MoveTowards(huntB, mood == Mood.Hunt ? 1f : 0f, dt * 1.5f);
            listenB = Mathf.MoveTowards(listenB, mood == Mood.Listen ? 1f : 0f, dt * 1.8f);
            float wantLook = lookTarget != null ? lookW : alertLookT > 0f ? 0.9f : 0f;
            lookWs = Mathf.MoveTowards(lookWs, wantLook, dt * 1.6f);

            // Golpe de la pelvis (muelle) y respiración.
            Spring(ref joltPos, ref joltVel, 0f, 140f, 13f, dt);
            // Inercia: se inclina al acelerar y se echa atrás al frenar (con rebote); cabeceo al apoyar.
            float accF = dt > 1e-4f ? Vector3.Dot(Velocity - prevVel, transform.forward) / dt : 0f;
            prevVel = Velocity;
            Spring(ref inertia, ref inertiaVel, Mathf.Clamp(accF * 5f, -12f, 12f), 55f, 6f, dt);
            MaxInertiaLean = Mathf.Max(MaxInertiaLean, Mathf.Abs(inertia));
            Spring(ref nod, ref nodVel, 0f, 90f, 9f, dt);
            float yawNow = transform.eulerAngles.y;
            yawRate = Mathf.Lerp(yawRate, dt > 1e-4f ? Mathf.DeltaAngle(prevYaw, yawNow) / dt : 0f, 1f - Mathf.Exp(-dt * 8f));
            prevYaw = yawNow;
            breathPhase += dt * Mathf.Lerp(Mathf.Lerp(1.5f, 1.0f, listenB), 3.6f, huntB);

            UpdateSpasm(dt);
            UpdateSniff(dt);
            StepLimbs(dt);
            foreach (var L in limbs) L.sinceContact += dt;
            IdleActs(dt);
        }

        void UpdateSpasm(float dt)
        {
            spasmNext -= dt;
            if (spasmT <= 0f && spasmNext <= 0f)
            {
                StartSpasm(UnityEngine.Random.Range(0.25f, 0.6f));
                // al cazar o escuchar, la radio falla más a menudo
                spasmNext = UnityEngine.Random.Range(4f, 9f) * Mathf.Lerp(1f, 0.45f, Mathf.Max(huntB, listenB));
            }
            if (spasmT > 0f)
            {
                spasmT -= dt; spasmTick -= dt;
                if (spasmTick <= 0f)
                {   // tirones a saltos (cada 40-70 ms), no un giro suave
                    spasmTick = UnityEngine.Random.Range(0.04f, 0.07f);
                    float a = UnityEngine.Random.Range(8f, 22f);
                    spasmQ = Quaternion.Euler(UnityEngine.Random.Range(-a, a), UnityEngine.Random.Range(-a, a), UnityEngine.Random.Range(-a * 1.3f, a * 1.3f));
                    spasmArmQ = Quaternion.Euler(UnityEngine.Random.Range(-35f, 35f), UnityEngine.Random.Range(-20f, 20f), UnityEngine.Random.Range(-35f, 35f));
                }
            }
            else { spasmQ = Quaternion.Slerp(spasmQ, Quaternion.identity, 1f - Mathf.Exp(-dt * 12f)); spasmArmQ = Quaternion.Slerp(spasmArmQ, Quaternion.identity, 1f - Mathf.Exp(-dt * 8f)); }
            // chasquidos sueltos aunque no haya espasmo
            crackle = Mathf.Max(0f, crackle - dt * 4f);
            if (UnityEngine.Random.value < dt * 0.6f) crackle = UnityEngine.Random.Range(0.2f, 0.5f);
            Glitch01 = Mathf.Clamp01(Mathf.Max(spasmT > 0f ? 0.7f + 0.3f * Mathf.PerlinNoise(Time.time * 30f, 1f) : 0f, crackle));
        }

        void StartSpasm(float len)
        {
            if (spasmT > 0f) return;
            spasmT = spasmLen = len; spasmTick = 0f; Spasms++;
            foreach (var C in cables)   // el tirón sacude los cables
                for (int i = 1; i < C.p.Length; i++) C.prev[i] -= UnityEngine.Random.insideUnitSphere * 0.02f;
        }

        void UpdateSniff(float dt)
        {
            if (sniffT > 0f) { sniffT -= dt; return; }
            if (listenB < 0.5f) { sniffNext = Mathf.Min(sniffNext, 1.2f); return; }
            sniffNext -= dt;
            if (sniffNext <= 0f) { sniffT = 0.55f; Sniffs++; sniffNext = UnityEngine.Random.Range(1.4f, 3.2f); }
        }

        void IdleActs(float dt)
        {
            if (idleT < 0.8f || arm == null || arm.stepping) { idleActNext = Mathf.Max(idleActNext, 0.9f); return; }
            idleActNext -= dt;
            if (idleActNext > 0f) return;
            idleActNext = UnityEngine.Random.Range(3.5f, 8f);
            if (UnityEngine.Random.value < 0.55f)
            {   // arrastra los nudillos unos centímetros (como quien tamborilea en el suelo)
                Vector3 side = transform.right * UnityEngine.Random.Range(-0.15f, 0.15f) + transform.forward * UnityEngine.Random.Range(-0.06f, 0.1f);
                BeginStep(arm, Ground(arm.planted + side), 0.6f, 0.005f, 1f); Drags++;
            }
            else
            {   // golpecito: levanta un poco los nudillos y los deja caer en el mismo sitio
                BeginStep(arm, arm.planted, 0.28f, 0.05f, 0f); Taps++;
            }
        }

        /// <summary>Ritmo de la zancada: el cuerpo se apresura mientras lo aguanta la pierna corta y se demora sobre la buena.</summary>
        float StrideRhythm() => 1f + gaitW * Mathf.Lerp(0.16f, 0.08f, huntB) * Mathf.Cos((gaitPhase - 0.72f) * 2f * Mathf.PI);

        /// <summary>Reloj de la zancada. Pone en marcha a cada extremidad cuando le toca y lleva los pies a donde harán falta.</summary>
        void Gait(float dt)
        {
            Vector3 v = Flat(Velocity); float sp = v.magnitude;
            if (gaiting && (sp < 0.1f || fallT > 0f)) gaiting = false;
            else if (!gaiting && sp > 0.14f && Flat(desiredVel).sqrMagnitude > 0.02f && fallT <= 0f && legL != null && legR != null)
            {   // arranca con el pie que más atrás está
                gaiting = true;
                Vector3 dir = v / sp;
                float bl = Vector3.Dot(legL.planted - transform.TransformPoint(legL.center), dir), br = Vector3.Dot(legR.planted - transform.TransformPoint(legR.center), dir);
                gaitPhase = legL.stepping || (!legR.stepping && br < bl) ? 0f : 0.54f;
            }
            gaitW = Mathf.MoveTowards(gaitW, gaiting ? 1f : 0f, dt * 2.5f);
            if (!gaiting) return;

            // turnos: brazo y pierna corta casi a la vez (la muleta apoya un poco antes), luego la pierna buena
            float run = Mathf.InverseLerp(walkSpeed, huntSpeed, sp);
            if (arm != null) { arm.s0 = 0.93f; arm.share = 0.42f; }
            legR.s0 = 0f; legR.share = Mathf.Lerp(0.42f, 0.45f, run);
            legL.s0 = 0.54f; legL.share = Mathf.Lerp(0.36f, 0.42f, run);
            float strideLen = Mathf.Lerp(Mathf.Lerp(0.5f, 0.98f, Mathf.Clamp01(sp / walkSpeed)), 1.36f, run) * Mathf.Lerp(1f, 0.8f, Crouch01);
            float T = Mathf.Clamp(strideLen / sp, 0.6f, 1.6f);
            gaitPhase = Mathf.Repeat(gaitPhase + dt / T, 1f);

            foreach (var L in limbs)
            {
                bool isArm = L == arm;
                float into = Mathf.Repeat(gaitPhase - L.s0, 1f);
                bool other = !isArm && (L == legL ? legR : legL).stepping;
                if (!L.stepping && !(isArm && ArmBusy))
                {
                    bool turn = into < L.share * 0.45f && L.sinceContact > 0.12f;
                    // red de seguridad: la pierna ya no llega a su apoyo (un empujón, una curva cerrada)
                    if (!isArm && !turn) turn = Vector3.Distance(L.a.position, L.planted + Vector3.up * L.tipLift) > (L.la + L.lb) * 1.12f;
                    if (turn && !(other && run < 0.5f))
                    {
                        float lift = isArm ? 0.2f : L.weak ? 0.09f : 0.14f + 0.04f * run;
                        float drag = isArm ? Mathf.Lerp(0.2f, 0.1f, huntB) : L.weak && UnityEngine.Random.value < 0.6f ? 0.2f : 0f;
                        BeginStep(L, L.planted, L.share * T, lift, drag);
                        L.gait = true;
                        if (drag > 0f) Drags++;
                    }
                }
                if (L.stepping && L.gait)
                {
                    L.dur = Mathf.Max(0.18f, L.share * T);
                    if (L.t < 0.8f)
                    {
                        float rem = (1f - L.t) * L.dur;
                        var turnQ = Quaternion.AngleAxis(Mathf.Clamp(yawVel * rem, -45f, 45f), Vector3.up);
                        Vector3 p = transform.position + v * rem + turnQ * (transform.rotation * L.center) + turnQ * v * ((1f - L.share) * T * 0.5f);
                        if (isArm) p += transform.forward * (Crouch01 * 0.3f);
                        p = ClampToWalls(p); if (isArm) p = ArmFit(p);
                        L.to = Ground(p);
                    }
                }
            }
        }

        bool ArmBusy => gripW > 0.05f || reachW > 0.3f || (fallT > 0f && fallLen - fallT < FallDrop + 0.1f);   // agarrado a la esquina, tanteando o apoyando la caída

        void BeginStep(Limb L, Vector3 to, float dur, float lift, float drag)
        {
            L.gait = false;
            L.stepping = true; L.t = 0f; L.from = L.planted; L.to = to; L.dur = dur; L.lift = lift; L.drag = drag;
        }

        void StepLimbs(float dt)
        {
            float speed01 = Mathf.Clamp01(Velocity.magnitude / huntSpeed);
            Gait(dt);
            bool legBusy = (legL != null && legL.stepping) || (legR != null && legR.stepping);
            foreach (var L in limbs)
            {
                if (L.stepping)
                {
                    L.t += dt / L.dur;
                    if (L.t >= 1f)
                    {
                        L.stepping = false; L.planted = L.to; L.sinceContact = 0f;
                        bool quiet = L.lift < 0.06f;   // arrastre o golpecito
                        float vol = quiet ? 0.2f : L == arm ? 0.55f : L.weak ? 0.7f : 0.9f;
                        if (!quiet) Steps++;
                        L.press = quiet ? 0.004f : L == arm ? 0.02f : 0.012f + speed01 * 0.01f;
                        joltVel -= quiet ? 0f : (L == arm ? 0.18f : L.weak ? 0.42f : 0.3f) * (0.6f + speed01);
                        if (!quiet) nodVel += (L.weak ? 1.6f : 1.1f) * (0.6f + speed01);   // la radio cabecea al cargar el peso
                        if (!quiet) tailYawVel += (L == legL ? 1f : -1f) * 40f * (0.5f + speed01);   // la cola recibe el golpe
                        OnFootstep?.Invoke(L.planted, vol);
                        PlayStep(L.planted, vol, L == arm);
                        // cazando a la carrera, la pierna corta a veces falla del todo: se cae al suelo
                        if (!quiet && L.weak && fallT <= 0f && huntB > 0.6f && Velocity.magnitude > 1.2f && UnityEngine.Random.value < fallChance) Fall();
                        else if (!quiet && L.weak && Velocity.magnitude > 0.5f && UnityEngine.Random.value < stumbleChance) Stumble();
                    }
                    continue;
                }
                if (fallT > 0f && L != arm) continue;          // en el suelo las piernas no dan pasos
                if (L == arm && ArmBusy) continue;
                if (gaiting && !(L == arm && armBlocked)) continue;   // andando manda el reloj de la zancada
                Vector3 lead = Velocity * (L == arm ? 0.45f : 0.3f);
                // agachado o girando deprisa: apoya los nudillos por delante, como un bastón
                if (L == arm) lead += transform.forward * (Crouch01 * 0.45f + Mathf.Clamp01(Mathf.Abs(yawRate) / 120f) * 0.35f);
                Vector3 ideal = ClampToWalls(transform.TransformPoint(L.restLocal) + lead);
                if (L == arm) ideal = ArmFit(ideal);
                ideal = Ground(ideal);
                // el brazo quedó metido en un muro (el cuerpo se ha movido o ha girado): da un paso para recogerlo
                if (L == arm && armBlocked) { armBlocked = false; BeginStep(L, ideal, 0.3f, 0.1f, 0f); continue; }
                float d = Vector3.Distance(Flat(ideal), Flat(L.planted));
                float dy = Mathf.Abs(ideal.y - L.planted.y);
                bool far = d > (Mathf.Abs(yawVel) > 20f ? 0.24f : L.stride) || dy > 0.3f;   // girando en el sitio, pasos cortos
                bool settle = idleT > 0.4f && d > 0.12f;     // quieto: recoloca el pie que quedó lejos
                bool isLeg = L != arm;
                if ((far || settle) && !(isLeg && legBusy))
                {
                    float quick = Mathf.Lerp(1f, 0.7f, huntB);
                    float dur = (L == arm ? 0.46f : L.weak ? 0.26f : 0.34f) * quick;
                    float lift = (L == arm ? 0.24f : L.weak ? 0.1f : 0.15f) + dy * 0.6f;
                    // arrastre: los nudillos del brazo casi siempre; la pierna corta a veces arrastra la punta
                    float drag = L == arm ? Mathf.Lerp(0.32f, 0.12f, huntB) : L.weak && UnityEngine.Random.value < 0.6f ? 0.22f : 0f;
                    if (settle && !far) { lift *= 0.5f; dur *= 0.8f; }
                    BeginStep(L, ideal, dur, lift, drag);
                    if (drag > 0f) Drags++;
                    if (isLeg) legBusy = true;
                }
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Stumble()
        {
            stumbleT = 0.55f;
            stumbleSide = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            Stumbles++;
            OnFootstep?.Invoke(transform.position, 1f);   // el tropiezo hace más ruido
            if (stepSrc != null && SotanoSfx.Stumble != null) stepSrc.PlayOneShot(SotanoSfx.Stumble, 0.9f);
            joltVel -= 0.6f;
            // estira el brazo largo hacia delante para no caerse
            if (arm != null && !arm.stepping)
                BeginStep(arm, Ground(ClampToWalls(transform.position + transform.forward * 0.8f + transform.right * (0.35f * stumbleSide))), 0.22f, 0.12f, 0f);
            StartSpasm(0.3f);
        }

        // ------------------------------------------------------------ caída
        /// <summary>Se cae de bruces: cae (0,5 s), se queda en el suelo retorciéndose (1,6-2,6 s) y se levanta (1,3 s).</summary>
        public void Fall()
        {
            if (fallT > 0f || !Ready) return;
            fallLen = fallT = FallDrop + UnityEngine.Random.Range(1.6f, 2.6f) + FallRise;
            fallSide = UnityEngine.Random.value < 0.5f ? -1f : 1f;
            Vector3 hv = Velocity; hv.y = 0f;
            fallFwd = hv.sqrMagnitude > 0.01f ? hv.normalized : transform.forward;
            Falls++;
            stumbleT = 0f;
            OnFootstep?.Invoke(transform.position + fallFwd, 1f);   // el golpe contra el suelo se oye de lejos
            if (stepSrc != null)
            {
                if (SotanoSfx.Stumble != null) stepSrc.PlayOneShot(SotanoSfx.Stumble, 1f);
                if (SotanoSfx.Step != null) { stepSrc.pitch = 0.6f; stepSrc.PlayOneShot(SotanoSfx.Step, 1f); }
            }
            joltVel -= 1.2f;
            StartSpasm(0.5f);
            // el brazo largo se lanza al suelo por delante para parar el golpe
            if (arm != null) BeginStep(arm, Ground(ClampToWalls(transform.position + fallFwd * 1.15f + transform.right * (0.3f * fallSide))), 0.32f, 0.2f, 0f);
            foreach (var C in cables) for (int i = 1; i < C.p.Length; i++) C.prev[i] -= Vector3.up * 0.05f + fallFwd * 0.04f;
        }

        /// <summary>0 de pie … 1 en el suelo: cae con gravedad (rápido al final), se queda, y se levanta en dos tiempos.</summary>
        float FallCurve()
        {
            if (fallT <= 0f) return 0f;
            float e = fallLen - fallT;
            if (e < FallDrop) { float u = e / FallDrop; return u * u; }
            if (fallT > FallRise) return 1f;
            float r = 1f - fallT / FallRise;            // 0..1 al levantarse
            // primero se apoya en el brazo (sube la mitad), un respiro, y luego se endereza
            float a = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(r / 0.45f)) * 0.5f;
            float b = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((r - 0.6f) / 0.4f)) * 0.5f;
            return 1f - a - b;
        }

        // ------------------------------------------------------------ brazo largo: tantear, lanzarse, alcanzar
        void StartReach(Vector3 p, float len, Vector3 slide)
        {
            if (arm == null) return;
            // no atraviesa: si hay muro entre el hombro y el punto, se queda tocando el muro
            Vector3 sh = arm.chain[0].position;
            if (WallCast(sh, p, out RaycastHit h)) p = h.point + h.normal * 0.06f;
            p.y = Mathf.Max(p.y, groundY + 0.15f);
            reachP = reachFrom = p; reachSlide = slide; armReachT = 0f; reachLen = len; reachOn = true;
        }

        void UpdateArmReach(float dt)
        {
            reachCool -= dt;
            if (reachOn)
            {
                armReachT += dt;
                float u = Mathf.Clamp01(armReachT /Mathf.Max(0.05f, reachLen));
                reachP = reachFrom + reachSlide * Mathf.SmoothStep(0f, 1f, u);   // tantear: desliza la mano por el muro
                if (u >= 1f) reachOn = false;
            }
            bool blocked = gripW > 0.05f || fallT > 0f || arm == null;
            if (blocked) reachOn = false;
            float target = reachOn ? 1f : 0f;
            reachW = Mathf.Clamp01(Mathf.SmoothDamp(reachW, target, ref reachVel, reachOn && reachLen < 0.7f ? 0.08f : 0.2f, 12f, dt));
            if (blocked || reachOn || reachCool > 0f || arm.stepping) return;

            Vector3 pos = transform.position, fwd = transform.forward;
            Vector3? tgt = lookTarget ?? (alertLookT > 0f ? lastLook : (Vector3?)null);
            if (huntB > 0.6f && tgt.HasValue)
            {   // cazando: zarpazos hacia lo que persigue
                Vector3 to = tgt.Value - pos; to.y = 0f;
                if (to.magnitude < 5f && Vector3.Angle(fwd, to) < 70f)
                {
                    Vector3 p = pos + to.normalized * 1.5f + Vector3.up * UnityEngine.Random.Range(0.7f, 1.4f);
                    StartReach(p, 0.45f, to.normalized * 0.25f);
                    ArmReaches++; reachCool = UnityEngine.Random.Range(1.0f, 2.0f);
                    return;
                }
            }
            if (listenB > 0.5f || idleT > 1.5f)
            {   // escuchando o quieto: tantea el muro más cercano (como un ciego), deslizando la mano
                Vector3 o = pos + Vector3.up * 1.1f; RaycastHit best = default; bool any = false;
                foreach (var d in new[] { fwd, transform.right, -transform.right, (fwd + transform.right).normalized, (fwd - transform.right).normalized })
                    if (WallCast(o, o + d * 1.5f, out RaycastHit h) && (!any || h.distance < best.distance)) { best = h; any = true; }
                if (any)
                {
                    Vector3 n = best.normal; n.y = 0f; n.Normalize();
                    Vector3 tan = Vector3.Cross(Vector3.up, n) * (UnityEngine.Random.value < 0.5f ? -1f : 1f);
                    Vector3 p = best.point + n * 0.05f; p.y = groundY + UnityEngine.Random.Range(0.6f, 1.5f);
                    StartReach(p, UnityEngine.Random.Range(1.2f, 2.0f), tan * 0.45f + Vector3.down * 0.15f);
                    Gropes++; reachCool = UnityEngine.Random.Range(2.5f, 5f);
                    return;
                }
                // sin muro cerca: palpa el suelo por delante
                Vector3 g = Ground(ClampToWalls(pos + fwd * 1.1f + transform.right * UnityEngine.Random.Range(-0.5f, 0.5f)));
                StartReach(g + Vector3.up * 0.05f, 1.2f, transform.right * UnityEngine.Random.Range(-0.3f, 0.3f));
                Gropes++; reachCool = UnityEngine.Random.Range(3f, 6f);
            }
        }

        // ------------------------------------------------------------ esquinas: se asoma y se agarra al canto con el brazo largo
        void UpdateGrip(float dt)
        {
            bool want = peekTarget > 0.5f && fallT <= 0f;
            if (want && !gripSearched) { gripSearched = true; gripFound = FindEdge(out gripPoint); if (gripFound) Grips++; }
            if (!want) { gripSearched = false; }
            float target = want && gripFound ? Mathf.Clamp01(peekAmt * 1.4f) : 0f;
            gripW = Mathf.Clamp01(Mathf.SmoothDamp(gripW, target, ref gripVel, 0.18f, 6f, dt));
            if (!want && gripW < 0.02f) { gripFound = false; gripW = 0f; }
        }

        /// <summary>Busca el canto de la pared del lado al que se asoma: abanico de rayos a la altura del pecho, del frente
        /// hacia ese lado; el canto está donde un rayo choca cerca y el siguiente ya pasa de largo.</summary>
        bool FindEdge(out Vector3 p)
        {
            p = Vector3.zero;
            Vector3 fwd = transform.forward;
            float side = Mathf.Sign(Vector3.SignedAngle(fwd, peekDir, Vector3.up));
            if (Mathf.Abs(Vector3.SignedAngle(fwd, peekDir, Vector3.up)) < 8f) side = 1f;
            Vector3 o = transform.position + Vector3.up * 1.3f;
            // el canto es un salto entre dos rayos seguidos: uno choca cerca y el otro pasa de largo (o choca mucho más lejos),
            // en cualquier orden (según venga el muro por delante o por el lado)
            bool prevHit = false; RaycastHit prev = default;
            float bestD = 99f; bool found = false;
            for (int a = -10; a <= 120; a += 4)
            {
                Vector3 d = Quaternion.AngleAxis(a * side, Vector3.up) * fwd;
                bool hit = WallCast(o, o + d * 3.0f, out RaycastHit h);
                if (a > -10)
                {
                    RaycastHit? near = null;
                    if (prevHit && (!hit || h.distance > prev.distance + 0.5f)) near = prev;
                    else if (hit && (!prevHit || prev.distance > h.distance + 0.5f)) near = h;
                    if (near.HasValue && near.Value.distance < 2.4f && near.Value.distance < bestD)
                    {
                        Vector3 n = near.Value.normal; n.y = 0f; n.Normalize();
                        p = near.Value.point + n * 0.04f;
                        p.y = transform.position.y + 1.25f;
                        bestD = near.Value.distance; found = true;
                    }
                }
                prevHit = hit; prev = h;
            }
            return found;
        }

        // ------------------------------------------------------------ paredes
        /// <summary>Rayo contra los muros (capa del suelo; el jugador está en Ignore Raycast). Solo cuenta superficies verticales.</summary>
        bool WallCast(Vector3 a, Vector3 b, out RaycastHit hit)
        {
            Vector3 d = b - a; float len = d.magnitude;
            if (len < 1e-4f) { hit = default; return false; }
            if (Physics.Raycast(a, d / len, out hit, len, groundMask, QueryTriggerInteraction.Ignore) && Mathf.Abs(hit.normal.y) < 0.6f) return true;
            return false;
        }

        static readonly float[] probeH = { 0.45f, 1.15f, 1.85f };
        Vector3 SlideAlongWalls(Vector3 v)
        {
            Vector3 hv = v; hv.y = 0f;
            if (hv.sqrMagnitude < 1e-4f) return v;
            foreach (float h in probeH)
            {
                if (h > 1.2f && Crouch01 > 0.5f) continue;
                Vector3 o = new Vector3(transform.position.x, groundY + h * Mathf.Lerp(1f, 0.6f, Crouch01), transform.position.z);
                if (WallCast(o, o + hv.normalized * (bodyRadius + 0.25f), out RaycastHit hit))
                {
                    Vector3 n = hit.normal; n.y = 0f; n.Normalize();
                    float into = Vector3.Dot(hv, -n);
                    if (into > 0f) hv += n * into * Mathf.Clamp01(1f - (hit.distance - bodyRadius) / 0.25f);
                }
            }
            return new Vector3(hv.x, v.y, hv.z);
        }

        /// <summary>Empuja el cuerpo fuera de los muros: 12 rayos alrededor a 3 alturas; cada choque más cerca que el
        /// radio del cuerpo es una restricción y el empuje las cumple todas (sin sumar dos veces el mismo muro).</summary>
        void KeepOffWalls()
        {
            Vector3 push = Vector3.zero;
            foreach (float h in probeH)
            {
                if (h > 1.2f && Crouch01 > 0.5f) continue;
                Vector3 o = new Vector3(transform.position.x, groundY + h, transform.position.z) + push;
                for (int k = 0; k < 12; k++)
                {
                    Vector3 d = Quaternion.Euler(0f, k * 30f, 0f) * Vector3.forward;
                    if (!WallCast(o, o + d * bodyRadius, out RaycastHit hit)) continue;
                    Vector3 n = hit.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) continue; n.Normalize();
                    float need = (bodyRadius - hit.distance) * Mathf.Max(0.2f, Vector3.Dot(-d, n));
                    AddConstraint(ref push, n, need);
                }
            }
            if (push.sqrMagnitude > 1e-6f) { transform.position += push; WallPushes++; }
        }

        static void AddConstraint(ref Vector3 push, Vector3 n, float need)
        {
            if (need <= 0f) return;
            float have = Vector3.Dot(push, n);
            if (have < need) push += n * (need - have);
        }

        bool armBlocked;
        /// <summary>El brazo largo es más ancho que medio pasillo: si un hueso suyo (o la mano) queda al otro lado de un
        /// muro, gira el brazo entero desde el hombro hacia dentro lo justo (y el codo si hace falta).</summary>
        void ArmWallFix()
        {
            if (arm == null) return;
            var ch = arm.chain; var last = ch[ch.Length - 1];
            Vector3 axis = transform.position;
            for (int it = 0; it < 20; it++)
            {
                float worst = 0f; int wj = -1; Vector3 wn = Vector3.zero, wp = Vector3.zero;
                for (int j = 1; j <= ch.Length; j++)
                {
                    Vector3 p = j < ch.Length ? ch[j].position : last.TransformPoint(arm.tipLocal);
                    Vector3 o = new Vector3(axis.x, Mathf.Max(p.y, groundY + 0.2f), axis.z), q = new Vector3(p.x, o.y, p.z);
                    Vector3 d = q - o; float len = d.magnitude; if (len < 0.05f) continue;
                    const float m = 0.14f;   // algo más que la medida: el hueso tiene grosor
                    if (!WallCast(o, q + d / len * m, out RaycastHit h)) continue;
                    Vector3 n = h.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) continue; n.Normalize();
                    float pen = (len + m - h.distance) * Mathf.Max(0.3f, Vector3.Dot(d / len, -n));
                    // un dintel o una viga (alto, con hueco debajo): apartarlo de lado no sirve, se baja el brazo
                    if (o.y > groundY + 1.75f)
                    {
                        Vector3 lo = new Vector3(o.x, groundY + 1.6f, o.z), lq = new Vector3(q.x, lo.y, q.z);
                        if (!WallCast(lo, lq + d / len * m, out _)) { n = Vector3.down; pen = Mathf.Min(pen, 0.2f); }
                    }
                    if (pen > worst) { worst = pen; wj = j; wn = n; wp = p; }
                }
                if (wj < 0 || worst < 0.005f) return;
                // girar desde el hombro (y, para la mano, también desde el codo) para meter ese punto hacia dentro
                // (en un hueco estrecho, como una puerta, también se dobla el hueso justo anterior)
                int pivot = it % 3 == 0 ? 0 : Mathf.Max(0, wj - (it % 3 == 1 ? 2 : 1));
                Vector3 s = ch[pivot].position, r = wp - s;
                if (r.sqrMagnitude < 1e-4f) return;
                Vector3 ax = Vector3.Cross(r, wn); if (ax.sqrMagnitude < 1e-6f) return; ax.Normalize();
                float ang = Mathf.Atan2(worst, r.magnitude) * Mathf.Rad2Deg * 1.05f;
                ch[pivot].rotation = Quaternion.AngleAxis(Mathf.Min(ang, 60f), ax) * ch[pivot].rotation;
            }
        }
        /// <summary>Nudillos del brazo largo: si el muro de ese lado está cerca, los apoya más cerca del cuerpo (deja 0,45 m
        /// hasta el muro para que el arco del brazo no lo atraviese).</summary>
        Vector3 ArmFit(Vector3 p)
        {
            Vector3 o = new Vector3(transform.position.x, groundY + 0.4f, transform.position.z);
            Vector3 q = new Vector3(p.x, o.y, p.z), d = q - o; float len = d.magnitude;
            if (len < 0.05f) return p;
            d /= len;
            float clear = 9f;
            foreach (float h in new[] { 0.4f, 1.2f })
            {
                Vector3 oo = new Vector3(o.x, groundY + h, o.z);
                if (WallCast(oo, oo + d * (len + 0.5f), out RaycastHit hit)) clear = Mathf.Min(clear, hit.distance);
            }
            if (clear > len + 0.45f) return p;
            Vector3 r = o + d * Mathf.Max(0.25f, clear - 0.45f);
            return new Vector3(r.x, p.y, r.z);
        }

        /// <summary>Un punto (pie, nudillos) que caería al otro lado de un muro se queda en este lado.</summary>
        Vector3 ClampToWalls(Vector3 p)
        {
            Vector3 o = new Vector3(transform.position.x, groundY + 0.35f, transform.position.z);
            Vector3 q = new Vector3(p.x, groundY + 0.35f, p.z);
            if (WallCast(o, q, out RaycastHit hit))
            {
                Vector3 n = hit.normal; n.y = 0f; n.Normalize();
                Vector3 r = hit.point + n * 0.14f;
                return new Vector3(r.x, p.y, r.z);
            }
            return p;
        }

        readonly List<Vector3> partPts = new List<Vector3>(16);
        readonly List<string> partNames = new List<string>(16);
        float penLogNext;
        /// <summary>Qué parte se metió más en un muro (para el registro de la prueba).</summary>
        public string WorstPenInfo { get; private set; } = "";
        /// <summary>Puntos de las partes que sobresalen del cuerpo: la radio (centro, frente y los lados), el cuello,
        /// los brazos corto y mini, la cola y la punta del brazo largo.</summary>
        void CollectParts()
        {
            partPts.Clear(); partNames.Clear();
            Vector3 hf = head.rotation * headFwdLocal; hf.y = 0f; if (hf.sqrMagnitude < 1e-4f) hf = transform.forward; hf.Normalize();
            Vector3 hr = Vector3.Cross(Vector3.up, hf);
            P("radio", head.position); P("radio_frente", head.position + hf * 0.3f);
            P("radio_der", head.position + hr * 0.3f); P("radio_izq", head.position - hr * 0.3f);
            if (neck != null) P("cuello", neck.position);
            if (spine[3] != null) P("pecho", spine[3].position);
            foreach (var b in shortArm) if (b != null) P(b.name, b.position);
            if (miniArm[2] != null) P(miniArm[2].name, miniArm[2].position);
            foreach (var b in tail) if (b != null) P(b.name, b.position);
            if (arm != null) foreach (var b in arm.chain) P(b.name, b.position);
            foreach (var C in cables) P("cable", C.p[C.p.Length - 1]);
        }
        void P(string n, Vector3 p) { partPts.Add(p); partNames.Add(n); }

        /// <summary>Si alguna parte queda al otro lado de un muro (el rayo desde el eje del cuerpo, a su altura, choca
        /// antes de llegar), mueve todo el cuerpo lo justo para sacarla. Devuelve lo más que se metía.</summary>
        float PushPartsOutOfWalls(bool apply)
        {
            CollectParts();
            Vector3 push = Vector3.zero; float worst = 0f;
            Vector3 axis = transform.position;
            for (int pi = 0; pi < partPts.Count; pi++)
            {
                var p = partPts[pi];
                if (!Finite(p)) continue;
                Vector3 o = new Vector3(axis.x, Mathf.Max(p.y, groundY + 0.25f), axis.z);
                Vector3 q = new Vector3(p.x, o.y, p.z);
                Vector3 d = q - o; float len = d.magnitude;
                if (len < 0.05f) continue;
                const float margin = 0.1f;   // grosor de los huesos
                if (!WallCast(o, q + d / len * margin, out RaycastHit hit)) continue;
                Vector3 n = hit.normal; n.y = 0f; if (n.sqrMagnitude < 1e-4f) continue; n.Normalize();
                float pen = (len + margin - hit.distance) * Mathf.Max(0.3f, Vector3.Dot(d / len, -n));
                if (pen - margin > worst)
                {
                    worst = pen - margin;
                    if (!apply && worst > MaxWallPen && Time.timeSinceLevelLoad > 3f)
                        WorstPenInfo = $"{partNames[pi]} {worst * 100f:F0} cm en {hit.collider.name} (cuerpo {transform.position:F2}, parte {p:F2}, a {p.y - groundY:F2} m del suelo, rayo {hit.distance:F2} de {len:F2} m)";
                }
                if (apply && pen > 0.15f && Time.time > penLogNext)
                {
                    penLogNext = Time.time + 1f;
                    Debug.Log($"[Oyente] {partNames[pi]} se mete {pen * 100f:F0} cm en {hit.collider.name}: cuerpo {transform.position:F2}, parte {p:F2}, normal {hit.normal:F2}");
                }
                // el brazo largo no empuja el cuerpo (en un pasillo estrecho lo echaría contra la otra pared): se recoge él
                // (ArmFit replanta los nudillos más cerca)
                if (partNames[pi].StartsWith("arm_long") && (arm == null || partNames[pi] != arm.chain[0].name)) { armBlocked = true; continue; }   // el hombro sí empuja
                if (partNames[pi] == "cable") continue;   // los cables se apartan solos (CablesOffWalls)
                AddConstraint(ref push, n, pen);
                // choque de frente con algo que tapa solo un lado (el marco de una puerta, un pilar): se aparta hacia el
                // lado libre en vez de quedarse atascado empujando
                if (apply && Vector3.Dot(n, transform.forward) < -0.6f)
                {
                    float sideOfHit = Vector3.Dot(hit.point - new Vector3(axis.x, hit.point.y, axis.z), transform.right);
                    if (Mathf.Abs(sideOfHit) > 0.08f) push -= transform.right * Mathf.Sign(sideOfHit) * Mathf.Min(0.03f, pen * 0.5f);
                }
            }
            if (apply && push.sqrMagnitude > 1e-6f)
            {
                push = Vector3.ClampMagnitude(push, Mathf.Max(0.03f, 3f * Time.deltaTime));   // se aparta deprisa, pero sin saltos (antes, hasta 60 cm en un fotograma)
                transform.position += push;   // los apoyos se quedan donde están: las piernas se estiran un poco
                WallPushes++;
            }
            return worst;
        }

        /// <summary>Los cables no atraviesan muros: cada eslabón que cruza uno se queda en la superficie y pierde velocidad.</summary>
        void CablesOffWalls(Cable C)
        {
            for (int i = 1; i < C.p.Length; i++)
            {
                // (cualquier superficie, no solo muros: un cable que cae sobre una mesa se queda encima, no dentro)
                if (Physics.Linecast(C.p[i - 1], C.p[i], out RaycastHit hit, groundMask, QueryTriggerInteraction.Ignore))
                {
                    C.p[i] = hit.point + hit.normal * 0.03f;
                    C.prev[i] = C.p[i];
                }
            }
        }

        void PlayStep(Vector3 p, float vol, bool knuckles = false)
        {
            if (stepSrc == null) return;
            stepSrc.pitch = UnityEngine.Random.Range(0.85f, 1.1f) * (vol < 0.3f ? 1.25f : 1f);
            stepSrc.PlayOneShot(knuckles ? SotanoSfx.Knuckles : SotanoSfx.Step, vol);
        }

        /// <summary>Dónde está ahora la punta de una extremidad: arrastre, arco del paso (sube rápido, baja despacio) y
        /// hundimiento al cargar el peso.</summary>
        Vector3 LimbPos(Limb L)
        {
            if (!L.stepping)
            {
                Vector3 q = L.planted;
                if (L.sinceContact < 0.2f) q.y -= L.press * Mathf.Sin(L.sinceContact / 0.2f * Mathf.PI);
                return q;
            }
            float t = Mathf.Clamp01(L.t);
            float dragEnd = L.drag;
            Vector3 p;
            if (dragEnd >= 0.999f)
            {   // todo el paso arrastrando
                p = Vector3.Lerp(L.from, L.to, Mathf.SmoothStep(0f, 1f, t)); p.y += L.lift * Mathf.Sin(t * Mathf.PI);
                return p;
            }
            // de un apoyo al otro sin tirones: sale y llega con velocidad cero, también al dejar de arrastrar
            p = Vector3.Lerp(L.from, L.to, Mathf.SmoothStep(0f, 1f, t));
            float w = Mathf.Clamp01((t - dragEnd) / (1f - dragEnd));
            p.y += (w < 0.45f ? Mathf.SmoothStep(0f, 1f, w / 0.45f) : Mathf.SmoothStep(1f, 0f, (w - 0.45f) / 0.55f)) * L.lift + 0.003f;
            return p;
        }

        // ------------------------------------------------------------ pose (después de mover)
        void LateUpdate()
        {
            if (!Ready) return;
            float dt = Mathf.Min(Time.deltaTime, 0.2f);
            foreach (var kv in bindRot) kv.Key.localRotation = kv.Value;
            pelvis.localPosition = pelvisBindLocal;

            float t = Time.time;
            float speed01 = Mathf.Clamp01(Velocity.magnitude / huntSpeed);
            float idle01 = Mathf.Clamp01((idleT - 0.5f) / 1.5f);
            Vector3 up = transform.up, right = transform.right, fwd = transform.forward;

            // ---- pelvis: apoyos, peso sobre la pierna corta, golpe al apoyar, agachado y tropiezo
            float feetY = 0f; int nf = 0;
            foreach (var L in limbs) if (L != arm) { feetY += LimbPos(L).y; nf++; }
            feetY = nf > 0 ? feetY / nf : groundY;
            float dip = Stumbling ? Mathf.Sin(Mathf.Clamp01(1f - stumbleT / 0.55f) * Mathf.PI) : 0f;
            // en el aire: la pierna buena levantada → todo el peso sobre la corta (cae y se ladea hacia ella)
            float onWeak = legL != null && legL.stepping ? Mathf.Sin(Mathf.Clamp01(legL.t) * Mathf.PI) : 0f;
            float onStrong = legR != null && legR.stepping ? Mathf.Sin(Mathf.Clamp01(legR.t) * Mathf.PI) : 0f;
            float swingRise = (onWeak + onStrong) * 0.012f;
            // el peso va hacia el pie que pisa; la cadera acompaña al pie que va delante
            if (legL != null && legR != null)
            {
                legL.load = Mathf.MoveTowards(legL.load, legL.stepping ? 0f : 1f, dt * 6f); legR.load = Mathf.MoveTowards(legR.load, legR.stepping ? 0f : 1f, dt * 6f);
                float sideL = Mathf.Sign(legL.restLocal.x);
                hipSide = Mathf.Lerp(hipSide, (legL.load - legR.load) * sideL * 0.045f, 1f - Mathf.Exp(-dt * 9f));
                hipYaw = Mathf.Lerp(hipYaw, gaitW * Mathf.Clamp(Vector3.Dot(LimbPos(legL) - LimbPos(legR), fwd) * -sideL * 15f, -11f, 11f), 1f - Mathf.Exp(-dt * 14f));
            }
            float shift = Mathf.Sin(t * 0.45f) * 0.018f * idle01;                       // en reposo pasa el peso de un pie a otro
            float lower = (feetY - groundY) * 0.6f + swingRise - onWeak * 0.035f + joltPos * 0.06f
                          - Crouch01 * 0.42f - dip * 0.16f - listenB * 0.03f - fall01 * 0.62f;
            // caído: la pelvis se va hacia delante (cae de bruces) y se retuerce en el suelo
            float writhe = fallT > FallRise && fallLen - fallT > FallDrop ? Mathf.Sin(t * 5.3f) * 0.5f + (Mathf.PerlinNoise(t * 3f, 4.4f) - 0.5f) : 0f;
            pelvis.position += up * lower + right * (shift + hipSide + fall01 * 0.12f * fallSide) + fwd * fall01 * 0.28f;
            float roll = -3f - 4f * speed01 - onWeak * 9f + onStrong * 3f - dip * 12f * stumbleSide + shift * 120f
                         + fall01 * (22f + writhe * 8f) * fallSide;
            float twist = hipYaw;
            pelvis.rotation = Quaternion.AngleAxis(twist, up) * Quaternion.AngleAxis(roll, fwd) * pelvis.rotation;
            // baja lo justo para que la pierna que pisa llegue al suelo (si no, el pie flotaría o resbalaría)
            {
                float over = 0f;
                foreach (var L in limbs)
                {
                    if (L == arm || (L.stepping && L.t < 0.75f)) continue;
                    Vector3 hip = L.a.position, foot = LimbPos(L) + Vector3.up * L.tipLift;
                    float reach = (L.la + L.lb) * 0.985f, h = Vector3.Distance(Flat(hip), Flat(foot));
                    over = Mathf.Max(over, hip.y - foot.y - Mathf.Sqrt(Mathf.Max(0f, reach * reach - h * h)));
                }
                hipDrop = Mathf.SmoothDamp(hipDrop, Mathf.Clamp(over, 0f, 0.16f), ref hipDropVel, over > hipDrop ? 0.03f : 0.12f, 6f, dt);
                pelvis.position -= up * hipDrop;
            }

            // ---- columna: lumbar_01, lumbar_02, spine_01..04 (de abajo arriba)
            var chain = new List<Transform>(6);
            foreach (var l in lumbar) if (l != null) chain.Add(l);
            foreach (var s in spine) if (s != null) chain.Add(s);
            int n = chain.Count;
            float yaw = 0f, lean = 0f;
            if (peekAmt > 0.01f)
            {
                float side = Vector3.SignedAngle(fwd, peekDir, Vector3.up);
                yaw = Mathf.Clamp(side, -75f, 75f) * peekAmt;
                lean = -Mathf.Sign(side) * 24f * peekAmt;
            }
            float breathAmp = Mathf.Lerp(Mathf.Lerp(2.4f, 1.1f, listenB), 4.2f, huntB);
            float bendTotal = Crouch01 * 62f + dip * 18f + speed01 * 8f + huntB * 6f + listenB * 7f + inertia
                              + fall01 * (72f + writhe * 6f);
            // asomarse: además de girar, adelanta el pecho hacia la esquina
            bendTotal += peekAmt * 10f;
            for (int i = 0; i < n; i++)
            {
                var b = chain[i];
                bool isLumbar = HasLumbar && i < 2;
                // los lumbares cargan más con el agachado (la cintura se dobla primero)
                float share = HasLumbar ? (isLumbar ? 0.22f : 0.14f) : 0.25f;
                float wave = Mathf.Sin(breathPhase - i * 0.55f) * breathAmp / n;                  // onda de respiración
                float counterRoll = -roll * 0.75f / n;                                              // mantiene la radio nivelada
                float counterTwist = -twist * 0.9f / n;
                float micro = (Mathf.PerlinNoise(t * 0.35f, i * 1.7f) - 0.5f) * 4f * (0.2f + idle01);   // se recoloca
                float sideMicro = (Mathf.PerlinNoise(i * 2.3f, t * 0.3f) - 0.5f) * 3f * (0.2f + idle01);
                var q = Quaternion.AngleAxis(bendTotal * share + wave + micro, right)
                        * Quaternion.AngleAxis(yaw / n + counterTwist, Vector3.up)
                        * Quaternion.AngleAxis(lean / n + counterRoll + sideMicro, fwd);
                b.rotation = q * b.rotation;
            }
            // espasmo: un tirón también en el pecho
            if (spasmT > 0f && spine[3] != null) spine[3].rotation = Quaternion.Slerp(Quaternion.identity, spasmQ, 0.3f) * spine[3].rotation;

            // ---- cabeza: sigue con retraso (muelle); un ruido la gira de golpe; inclina y olfatea al escuchar
            Vector3 neutral = head.rotation * headFwdLocal;
            neutral = (neutral + Vector3.down * 0.12f).normalized;
            Vector3 aim = neutral;
            Vector3? tgt = lookTarget ?? (alertLookT > 0f ? lastLook : (Vector3?)null);
            if (tgt == null && peekAmt > 0.05f) tgt = head.position + peekDir * 3f + Vector3.down * 0.3f;
            float tw = lookTarget != null ? lookWs : alertLookT > 0f ? lookWs : peekAmt;
            if (tgt != null) aim = Vector3.Slerp(neutral, (tgt.Value - head.position).normalized, Mathf.Clamp01(Mathf.Max(tw, lookWs)));
            if (alertT > 0.35f) aim = alertDir;      // giro brusco hacia el ruido
            if (fall01 > 0.01f)   // en el suelo la radio mira al suelo de delante, ladeada
                aim = Vector3.Slerp(aim, (fwd * 0.5f + Vector3.down + right * 0.3f * fallSide).normalized, fall01 * 0.8f);
            float k = alertT > 0f ? 220f : Mathf.Lerp(38f, 70f, huntB), c = alertT > 0f ? 15f : 10f;
            {   // muelle con subpasos fijos (con dt grande el paso único se disparaba → NaN)
                int ns = Mathf.Clamp(Mathf.CeilToInt(dt / 0.006f), 1, 50); float hs = dt / ns;
                for (int s = 0; s < ns; s++)
                {
                    headDirVel += ((aim - headDir) * k - headDirVel * c) * hs;
                    Vector3 nd = headDir + headDirVel * hs;
                    headDir = nd.sqrMagnitude > 1e-8f ? nd.normalized : neutral;
                }
                if (!Finite(headDir) || !Finite(headDirVel)) { headDir = neutral; headDirVel = Vector3.zero; }
            }
            if (!Finite(slowDir)) slowDir = headDir;
            slowDir = Vector3.Slerp(slowDir, headDir, 1f - Mathf.Exp(-dt * (alertT > 0f ? 6f : 2.2f)));
            MaxHeadLag = Mathf.Max(MaxHeadLag, Vector3.Angle(aim, headDir));
            AimPart(spine[3], slowDir, 0.25f);
            AimPart(neck, slowDir, 0.4f);
            AimPart(head, headDir, 1f);
            // inclinación curiosa al escuchar (la radio se ladea) y olfateo: cabeceos cortos
            Vector3 hf = head.rotation * headFwdLocal;
            float tilt = listenB * 14f * Mathf.Sin(t * 0.6f + 1f) + (Mathf.PerlinNoise(t * 0.8f, 7.7f) - 0.5f) * 6f;
            head.rotation = Quaternion.AngleAxis(tilt, hf) * head.rotation;
            if (sniffT > 0f)
            {
                float s = Mathf.Sin((0.55f - sniffT) * 34f);   // 3 cabeceos
                Vector3 hr = Vector3.Cross(Vector3.up, hf).normalized;
                if (hr.sqrMagnitude > 0.01f) head.rotation = Quaternion.AngleAxis(Mathf.Max(0f, s) * 7f, hr) * head.rotation;
            }
            // tics de la radio que sintoniza + espasmo
            float tic = Mathf.PerlinNoise(t * 0.7f, 3.1f);
            if (tic > 0.75f && gaitW < 0.1f) head.rotation = Quaternion.AngleAxis((tic - 0.75f) * 90f * Mathf.Sin(t * 37f), hf) * head.rotation;
            head.rotation = spasmQ * head.rotation;
            // cabeceo al cargar el peso (la radio pesa: cae un poco y rebota); el cuello compensa la mitad
            {
                Vector3 hr = Vector3.Cross(Vector3.up, hf); hr.y = 0f;
                if (hr.sqrMagnitude > 0.01f)
                {
                    hr.Normalize();
                    head.rotation = Quaternion.AngleAxis(nod * 9f, hr) * head.rotation;
                    if (neck != null) neck.rotation = Quaternion.AngleAxis(-nod * 3f, hr) * neck.rotation;
                }
            }

            // ---- brazo corto: tiembla, se agita al cazar, sacudidas en los espasmos; tantea hacia lo que oye
            PoseShortArm(t, speed01);
            // ---- tercer brazo (mini) y cóccix
            PoseMiniArm(t, speed01, dt);
            PoseTail(t, speed01, dt);

            // ---- en el suelo la radio no se hunde: si baja de 0,3 m sobre el suelo, la pelvis sube lo que falte
            if (fall01 > 0.01f)
            {
                float over = head.position.y - groundY;
                if (over < 0.3f) pelvis.position += Vector3.up * (0.3f - over);
                if (Time.timeSinceLevelLoad > 3f) MinHeadOverFloor = Mathf.Min(MinHeadOverFloor, head.position.y - groundY);
            }

            // ---- nada atraviesa los muros: si la radio, un brazo o la cola quedan al otro lado, se aparta el cuerpo
            PushPartsOutOfWalls(true);

            // ---- extremidades: IK
            if (legL != null) { SolveLeg(legL, LimbPos(legL)); FootRoll(legL); }
            if (legR != null) { SolveLeg(legR, LimbPos(legR)); FootRoll(legR); }
            if (arm != null)
            {
                Vector3 at = LimbPos(arm);
                // péndulo: al dar el paso el brazo cuelga y oscila hacia fuera y adelante, más al cazar
                if (arm.stepping)
                {
                    float s = Mathf.Sin(Mathf.Clamp01(arm.t) * Mathf.PI);
                    float side = Mathf.Sign(arm.restLocal.x == 0f ? 1f : arm.restLocal.x);
                    at += (right * side * 0.16f + fwd * 0.1f) * s * (0.5f + speed01 + huntB * 0.5f);
                }
                if (reachW > 0.001f) at = Vector3.Lerp(at, reachP - Vector3.up * arm.tipLift, Mathf.SmoothStep(0f, 1f, reachW));
                // red de seguridad: la mano nunca queda al otro lado de un muro visto desde el hombro
                {
                    Vector3 sh = arm.chain[0].position, tip = at + Vector3.up * arm.tipLift;
                    if (gripW < 0.5f && WallCast(sh, tip, out RaycastHit wh)) at = wh.point + wh.normal * 0.08f - Vector3.up * arm.tipLift;
                }
                // agarrado al canto de la esquina (la IK suma tipLift: se resta aquí)
                if (gripW > 0.001f) at = Vector3.Lerp(at, gripPoint - Vector3.up * arm.tipLift, Mathf.SmoothStep(0f, 1f, gripW));
                SolveArm(arm, at);
                ArmWallFix();
            }
            if (MeasurePen && Time.timeSinceLevelLoad > 3f) MaxWallPen = Mathf.Max(MaxWallPen, PushPartsOutOfWalls(false));

            // ---- cables con física (al final: cuelgan de la pose ya hecha)
            SimCables(dt);
        }

        void AimPart(Transform p, Vector3 wantDir, float share)
        {
            if (p == null) return;
            Vector3 cur = head.rotation * headFwdLocal;
            var delta = Quaternion.FromToRotation(cur, wantDir);
            delta.ToAngleAxis(out float ang, out Vector3 axis);
            if (ang > 180f) ang -= 360f;
            if (axis.sqrMagnitude < 1e-6f || float.IsNaN(axis.x)) return;
            ang = Mathf.Clamp(ang, -80f, 80f) * share;
            p.rotation = Quaternion.AngleAxis(ang, axis) * p.rotation;
        }

        void PoseShortArm(float t, float speed01)
        {
            if (shortArm[0] == null) return;
            Vector3 right = transform.right, fwd = transform.forward;
            float flail = Mathf.Max(huntB, speed01 * 0.6f);
            float swing = 0f;
            for (int i = 0; i < 3; i++)
            {
                var b = shortArm[i]; if (b == null) continue;
                float f = 9f + i * 2.3f;   // temblor rápido (Perlin)
                float tremor = (Mathf.PerlinNoise(t * f, 11f + i) - 0.5f) * (3f + i * 1.5f) * (1f + listenB);
                float tremor2 = (Mathf.PerlinNoise(13f + i, t * f) - 0.5f) * (3f + i * 1.5f);
                // agitarse: vaivén con el paso, cada segmento con retraso (latigazo)
                float fl = Mathf.Sin(t * (5f + 3f * huntB) - i * 0.9f) * 28f * flail * (i == 0 ? 0.6f : 1f);
                float fl2 = Mathf.Sin(t * 3.7f - i * 1.3f) * 14f * flail;
                float a = tremor + fl, c = tremor2 + fl2;
                swing = Mathf.Max(swing, Mathf.Abs(a) + Mathf.Abs(c));
                var q = Quaternion.AngleAxis(a, right) * Quaternion.AngleAxis(c, fwd);
                if (i > 0) q = Quaternion.Slerp(Quaternion.identity, spasmArmQ, 0.8f) * q;
                b.rotation = q * b.rotation;
            }
            MaxShortArmSwing = Mathf.Max(MaxShortArmSwing, swing);
            // tantea hacia lo que escucha: el hombro se gira poco a poco hacia el ruido
            if (shortArm[1] != null)
            {
                Vector3? tg = lookTarget ?? (alertLookT > 0f ? lastLook : (Vector3?)null);
                float w = tg != null ? Mathf.Max(listenB, alertLookT > 0f ? 0.5f : 0f) * 0.45f : 0f;
                Vector3 want = tg != null ? (tg.Value - shortArm[0].position).normalized : Vector3.zero;
                shortArmAim = Vector3.Lerp(shortArmAim, want * w, 1f - Mathf.Exp(-Time.deltaTime * 2.5f));
                float aw = shortArmAim.magnitude;
                if (aw > 0.01f && Finite(shortArmAim))
                {
                    Vector3 cur = (shortArm[1].position - shortArm[0].position).normalized;
                    var q = Quaternion.FromToRotation(cur, shortArmAim / aw);
                    shortArm[0].rotation = Quaternion.Slerp(Quaternion.identity, q, Mathf.Clamp01(aw)) * shortArm[0].rotation;
                }
            }
        }

        /// <summary>Tercer brazo: pegado al pecho y temblando; cada pocos segundos se estira hacia delante y agarra el
        /// aire (los dedos van en el último hueso: se cierra de golpe). En los espasmos, sacudidas.</summary>
        void PoseMiniArm(float t, float speed01, float dt)
        {
            if (miniArm[0] == null) return;
            Vector3 right = transform.right, fwd = transform.forward;
            reachNext -= dt * (1f + 1.5f * Mathf.Max(listenB, huntB));
            if (reachT <= 0f && reachNext <= 0f)
            {
                reachT = 1f; Reaches++;
                reachSide = UnityEngine.Random.Range(-1f, 1f);
                reachNext = UnityEngine.Random.Range(3f, 7f);
            }
            float rp = 0f, grab = 0f;
            if (reachT > 0f)
            {
                reachT -= dt / 1.1f;
                float u = 1f - Mathf.Clamp01(reachT);            // 0..1
                rp = u < 0.35f ? Mathf.SmoothStep(0f, 1f, u / 0.35f) : u < 0.6f ? 1f : Mathf.SmoothStep(1f, 0f, (u - 0.6f) / 0.4f);
                grab = u > 0.38f && u < 0.75f ? 1f : 0f;          // se cierra al final del estirón
            }
            float swing = 0f;
            for (int i = 0; i < 3; i++)
            {
                var b = miniArm[i]; if (b == null) continue;
                float f = 11f + i * 3f;
                float tr = (Mathf.PerlinNoise(t * f, 31f + i) - 0.5f) * (5f + i * 2f) * (1f + listenB + huntB);
                float tr2 = (Mathf.PerlinNoise(37f + i, t * f) - 0.5f) * (4f + i * 2f);
                // reposo: recogido contra el pecho (el codo y la mano doblados hacia dentro)
                float fold = i == 0 ? 12f : 22f;
                // estirón: el hombro sube hacia delante, el codo se abre y la mano se cierra (agarra)
                float reach = i == 0 ? -55f * rp : i == 1 ? -fold * rp - 25f * rp : (grab > 0f ? 55f : -20f * rp);
                float side = reachSide * 18f * rp * (i == 0 ? 1f : 0.4f);
                // al andar o cazar, se agita con el paso
                float wob = Mathf.Sin(t * (6f + 4f * huntB) - i * 1.1f) * 10f * Mathf.Max(huntB, speed01 * 0.5f);
                float a = fold * (1f - rp) + reach + tr + wob, c = tr2 + side;
                swing = Mathf.Max(swing, Mathf.Abs(a - fold) + Mathf.Abs(c));
                var q = Quaternion.AngleAxis(a, right) * Quaternion.AngleAxis(c, fwd);
                if (spasmT > 0f) q = Quaternion.Slerp(Quaternion.identity, spasmArmQ, 0.6f + 0.2f * i) * q;
                b.rotation = q * b.rotation;
            }
            MaxMiniArmSwing = Mathf.Max(MaxMiniArmSwing, swing);
        }

        /// <summary>Cóccix: cola corta con muelle. Se balancea contra la cadera al andar, se retrasa en los giros, se
        /// encoge al agacharse o escuchar, se levanta al cazar, tiembla quieto y da latigazos en los espasmos.</summary>
        void PoseTail(float t, float speed01, float dt)
        {
            if (tail[0] == null) return;
            Vector3 up = transform.up, right = transform.right;
            float idle01 = Mathf.Clamp01((idleT - 0.5f) / 1.5f);
            float stepSway = 0f;
            if (legL != null && legL.stepping) stepSway -= Mathf.Sin(Mathf.Clamp01(legL.t) * Mathf.PI);
            if (legR != null && legR.stepping) stepSway += Mathf.Sin(Mathf.Clamp01(legR.t) * Mathf.PI);
            float yawT = stepSway * 14f * (0.4f + speed01) - yawRate * 0.12f + Mathf.Sin(t * 0.9f) * 5f * idle01;
            yawT = Mathf.Clamp(yawT, -40f, 40f);
            // positivo = hacia delante (se mete entre las piernas)
            float pitchT = Crouch01 * 30f + listenB * 14f - huntB * 22f - speed01 * 8f + joltPos * 60f;
            if (UnityEngine.Random.value < dt * 0.35f) tailYawVel += UnityEngine.Random.Range(-90f, 90f);   // un respingo
            Spring(ref tailYaw, ref tailYawVel, yawT, 38f, 4.5f, dt);
            Spring(ref tailPitch, ref tailPitchVel, pitchT, 30f, 5f, dt);
            if (spasmT > 0f) { tailYawVel += UnityEngine.Random.Range(-1f, 1f) * 600f * dt; tailPitchVel += UnityEngine.Random.Range(-1f, 1f) * 400f * dt; }
            MaxTailSwing = Mathf.Max(MaxTailSwing, Mathf.Abs(tailYaw) + Mathf.Abs(tailPitch - pitchT));
            for (int i = 0; i < 3; i++)
            {
                var b = tail[i]; if (b == null) continue;
                float share = 0.25f + 0.2f * i;                                  // la punta se mueve más
                float wave = Mathf.Sin(t * 2.3f - i * 0.9f) * (2f + 3f * listenB);  // ondula sola
                var q = Quaternion.AngleAxis(tailYaw * share + wave, up) * Quaternion.AngleAxis(tailPitch * share, right);
                b.rotation = q * b.rotation;
            }
        }

        /// <summary>Balanceo del pie: despega de punta (se dobla hacia abajo) y apoya de talón (la punta sube un poco).</summary>
        void FootRoll(Limb L)
        {
            if (L == null || L.c == null) return;
            float roll = 0f;
            if (L.stepping)
            {
                float u = Mathf.Clamp01(L.t);
                roll = u < 0.5f ? -26f * Mathf.Sin(u / 0.5f * Mathf.PI) : 9f * Mathf.Sin((u - 0.5f) / 0.5f * Mathf.PI);
                if (L.drag > 0f && u < L.drag) roll = -12f;   // la punta que arrastra va doblada
            }
            else if (L.sinceContact < 0.25f) roll = 6f * (1f - L.sinceContact / 0.25f);   // se aplana al cargar
            L.roll = Mathf.Lerp(L.roll, roll, 1f - Mathf.Exp(-Time.deltaTime * 22f)); roll = L.roll;
            if (Mathf.Abs(roll) > 0.01f) L.c.rotation = Quaternion.AngleAxis(roll, transform.right) * L.c.rotation;
        }

        void SimCables(float dt)
        {
            if (cables.Count == 0 || dt <= 0f) return;
            const int sub = 3;
            float h = dt / sub;
            Vector3 g = Vector3.down * 9.81f;
            foreach (var C in cables)
            {
                int n = C.bones.Length;
                // si la raíz salta (teletransporte o reaparición), el cable vuelve a colgar recto
                if ((C.bones[0].position - C.p[0]).sqrMagnitude > 0.5f * 0.5f) ResetCable(C);
                for (int s = 0; s < sub; s++)
                {
                    C.p[0] = C.bones[0].position;   // la raíz va pegada al cuerpo
                    for (int i = 1; i <= n; i++)
                    {
                        Vector3 v = (C.p[i] - C.prev[i]) * 0.985f;   // amortiguación (aire)
                        C.prev[i] = C.p[i];
                        C.p[i] += v + g * h * h;
                    }
                    for (int it = 0; it < 3; it++)
                        for (int i = 0; i < n; i++)
                        {
                            Vector3 d = C.p[i + 1] - C.p[i]; float L = d.magnitude;
                            if (L < 1e-5f) continue;
                            Vector3 corr = d * ((L - C.len[i]) / L);
                            if (i == 0) C.p[i + 1] -= corr;
                            else { C.p[i] += corr * 0.5f; C.p[i + 1] -= corr * 0.5f; }
                        }
                    // un cable no sube por encima de la horizontal (choca con el cuerpo): limita el ángulo de cada eslabón
                    for (int i = 0; i < n; i++)
                    {
                        Vector3 d = C.p[i + 1] - C.p[i];
                        if (Vector3.Angle(d, Vector3.down) > 95f)
                        {
                            Vector3 hz = Vector3.ProjectOnPlane(d, Vector3.up);
                            if (hz.sqrMagnitude < 1e-6f) hz = transform.forward;
                            Vector3 lim = Quaternion.AngleAxis(95f, Vector3.Cross(Vector3.down, hz.normalized)) * Vector3.down;
                            C.p[i + 1] = C.p[i] + lim.normalized * C.len[i];
                            C.prev[i + 1] = Vector3.Lerp(C.prev[i + 1], C.p[i + 1], 0.5f);   // pierde velocidad al chocar
                        }
                    }
                }
                CablesOffWalls(C);
                // los huesos apuntan a las partículas
                float maxA = 0f;
                for (int i = 0; i < n; i++)
                {
                    var b = C.bones[i];
                    Vector3 cur = b.rotation * C.restDirLocal[i];
                    Vector3 want = C.p[i + 1] - b.position;
                    if (want.sqrMagnitude < 1e-8f) continue;
                    b.rotation = Quaternion.FromToRotation(cur, want.normalized) * b.rotation;
                    maxA = Mathf.Max(maxA, Vector3.Angle(want, Vector3.down));
                }
                // la medida de balanceo ignora los primeros segundos (se asienta)
                if (Time.timeSinceLevelLoad > 3f) MaxCableSwing = Mathf.Max(MaxCableSwing, maxA);
            }
        }

        void SolveLeg(Limb L, Vector3 footGround)
        {
            Vector3 target = footGround + Vector3.up * L.tipLift;
            if (!Finite(target)) return;
            Vector3 A = L.a.position;
            Vector3 at = target - A;
            float d = Mathf.Clamp(at.magnitude, 0.05f, L.la + L.lb - 0.002f);
            Vector3 dir = at.normalized;
            Vector3 pole = transform.TransformPoint(L.poleLocal) - A;
            Vector3 bendDir = Vector3.ProjectOnPlane(pole, dir).normalized;
            if (bendDir.sqrMagnitude < 1e-4f) bendDir = transform.forward;
            float cosA = Mathf.Clamp((L.la * L.la + d * d - L.lb * L.lb) / (2f * L.la * d), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 knee = A + dir * (L.la * cosA) + bendDir * (L.la * sinA);
            L.a.rotation = Quaternion.FromToRotation(L.b.position - A, knee - A) * L.a.rotation;
            Vector3 end = A + dir * d;
            L.b.rotation = Quaternion.FromToRotation(L.c.position - L.b.position, end - L.b.position) * L.b.rotation;
            float err = Vector3.Distance(L.c.position, target);
            LastIkError = L == legL ? err : Mathf.Max(LastIkError, err);
        }

        void SolveArm(Limb L, Vector3 tipGround)
        {
            Vector3 target = tipGround + Vector3.up * L.tipLift;
            var last = L.chain[L.chain.Length - 1];
            for (int it = 0; it < 8; it++)
            {
                for (int i = L.chain.Length - 1; i >= 0; i--)
                {
                    Vector3 tip = last.TransformPoint(L.tipLocal);
                    Vector3 j = L.chain[i].position;
                    var q = Quaternion.FromToRotation(tip - j, target - j);
                    // reparte: los huesos de arriba giran menos (mantiene el arco del brazo)
                    L.chain[i].rotation = Quaternion.Slerp(Quaternion.identity, q, i == 0 ? 0.35f : 0.7f) * L.chain[i].rotation;
                }
                if ((last.TransformPoint(L.tipLocal) - target).sqrMagnitude < 0.0004f) break;
            }
        }

        /// <summary>Coloca el cuerpo en un punto sin pasos (al reaparecer).</summary>
        public void Teleport(Vector3 p, Quaternion r)
        {
            transform.SetPositionAndRotation(p, r);
            groundY = p.y; Velocity = Vector3.zero; desiredVel = Vector3.zero;
            fallT = 0f; fall01 = 0f; gripW = 0f; gripFound = false; gripSearched = false; stumbleT = 0f;
            foreach (var L in limbs) { L.stepping = false; L.gait = false; L.planted = Ground(transform.TransformPoint(L.restLocal)); }
            gaiting = false; gaitW = 0f; yawVel = 0f; hipDrop = 0f; hipDropVel = 0f;
            headDir = slowDir = transform.forward; headDirVel = Vector3.zero;
            foreach (var C in cables) ResetCable(C);
        }

        static void ResetCable(Cable C)
        {
            Vector3 o = C.bones[0].position; float acc = 0f;
            for (int i = 0; i < C.p.Length; i++) { C.p[i] = C.prev[i] = o + Vector3.down * acc; if (i < C.len.Length) acc += C.len[i]; }
        }
    }
}

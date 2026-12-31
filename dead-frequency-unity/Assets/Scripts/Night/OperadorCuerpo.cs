// Cuerpo del Operador (modelo de fran, Meshy; lo prepara herramientas/operador_meshy.py). Todo el movimiento es por código:
//  · Pies: cada pie se queda clavado donde pisa y da pasos de verdad, así que no patina ni al andar de lado ni al girarse. La
//    pierna derecha arrastra: pasos más bajos y lentos, y el cuerpo cae hacia ese lado.
//  · La cámara de su cara va siempre recta aunque el cuerpo se tambalee. Los carretes y la manivela no paran, el ojo busca y la
//    mano izquierda ajusta el foco en el aire, delante del objetivo.
//  · Al encontrarte se queda quieto, gira despacio solo la cabeza, la ladea y el piloto rojo parpadea.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadFrequency
{
    public class OperadorCuerpo : MonoBehaviour
    {
        const string Ruta = "Props/Operador/operador";
        const float Velocidad = 0.785f;           // m/s
        // 31-12 (fran: «los pasos son muy rápidos»): a la vista da pasos más lentos y más largos (uno cada 0,56-0,75 s; antes, cada
        // 0,35-0,45) y tarda lo mismo en llegar. Donde nadie lo ve sigue con el paso de antes.
        float Umbral => mirable ? 0.2f : 0.12f;                      // cuánto se queda atrás un pie antes de levantarse
        float Adelanto => mirable ? 0.4f : 0.2f;                     // cuánto por delante apoya (s)
        float Dura(bool cojea) => mirable ? (cojea ? 0.72f : 0.55f) : (cojea ? 0.42f : 0.32f);
        const float DeLado = 38f;                 // cuánto se vuelve el cuerpo respecto a hacia dónde anda
        const float Agachado = 0.045f;            // baja la cadera para que las piernas tengan juego

        public Action<bool> Paso;                 // cada pisada (¿la de la pierna que arrastra?)
        public Func<Vector3, bool> Visible;       // ¿ese punto lo enseña alguna cámara?
        bool mirable = true;
        public Func<Vector3, float, float> Suelo; // altura del suelo en un punto
        public bool Andando { get; private set; }
        /// <summary>Pruebas: lo más que se ha movido un pie apoyado y el salto más largo del cuerpo en un fotograma.</summary>
        public float Patinazo { get; private set; }
        public float Salto { get; private set; }
        public string PeorPie { get; private set; }
        public int Pasos { get; private set; }

        class Pierna
        {
            public Transform muslo, tibia, pie; public Vector3 casa; public Quaternion pieRel; public float alto;   // reposo, respecto al cuerpo
            public Vector3 a, b, pos; public float ya, yb, yaw, t = 1f, dura; public bool cojea, sono;
        }
        readonly Pierna[] P = { new Pierna(), new Pierna { cojea = true } };

        Transform modelo, cadera, columna, pecho, cuello, cabeza, hombroI, brazoI, anteI, manoI, brazoD, anteD, manoD, carreteA, carreteB, manivela, ojo;
        Transform[] huesos, dedos; Quaternion[] reposo, dedosR;
        Quaternion cabezaRel, manoRel;            // en reposo, respecto al cuerpo (ahí la cámara mira al frente y recta)
        Vector3 ejeManivela;                      // en el espacio de la mano
        Vector3 caderaPos;                        // cadera en reposo, dentro del modelo
        readonly List<Vector3> camino = new List<Vector3>(); readonly List<float> largo = new List<float>();
        Vector3 camara, vel, antes, peso, pesoV;
        float hecho, v, rumbo, rumboV, objetivo, giro = 1f, ang, angMan, miraK, ladeo, parpadeoT, parpadeoF, alturaV, altura, caida, caidaV;
        bool mira, parpadea, colocado; int turno;
        float yaw, yawV, pit, pitV;               // hacia dónde apunta la cámara de su cara
        float panT, panA; Vector2 ojoA, ojoB; float ojoT;
        Material piloto; Light luz, halo; float brillo, luzBase;
        const float Halo = 0.9f;

        public Vector3 Lente => cabeza.position + Dir * new Vector3(0f, 0.05f, 0.4f);
        Quaternion Dir => cabeza.rotation * Quaternion.Inverse(cabezaRel);
        /// <summary>Hacia dónde apunta el objetivo.</summary>
        public Vector3 LenteDir => Dir * Vector3.forward;
        public float Piloto => brillo;
        /// <summary>¿Lo están mirando por una cámara? Entonces lleva una luz tenue: sin ella, en las salas oscuras solo se ve el piloto.</summary>
        public void Vista(bool si) { if (halo != null && halo.enabled != si) halo.enabled = si; }

        public static OperadorCuerpo Crear(Transform padre)
        {
            var pre = Resources.Load<GameObject>(Ruta);
            if (pre == null) { Debug.LogError("[Operador] falta Resources/" + Ruta); return null; }
            var g = new GameObject("Operador_cuerpo"); g.transform.SetParent(padre, false);
            var m = Instantiate(pre, g.transform, false); m.name = "operador";
            foreach (var c in m.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            var b = g.AddComponent<OperadorCuerpo>(); b.Preparar(m.transform); g.SetActive(false); return b;
        }

        void Preparar(Transform m)
        {
            modelo = m;
            Transform F(string n) { var t = StationFind.FindDeep(m, n); if (t == null) Debug.LogError("[Operador] falta el hueso " + n); return t != null ? t : m; }
            cadera = F("Hips"); columna = F("Spine"); pecho = F("Chest"); cuello = F("Neck"); cabeza = F("Head"); hombroI = F("LeftShoulder");
            brazoI = F("LeftUpperArm"); anteI = F("LeftLowerArm"); manoI = F("LeftHand"); brazoD = F("RightUpperArm"); anteD = F("RightLowerArm"); manoD = F("RightHand");
            carreteA = F("carrete_a"); carreteB = F("carrete_b"); manivela = F("manivela"); ojo = F("ojo");
            for (int i = 0; i < 2; i++) { string s = i == 0 ? "Left" : "Right"; P[i].muslo = F(s + "UpperLeg"); P[i].tibia = F(s + "LowerLeg"); P[i].pie = F(s + "Foot"); }
            huesos = new[] { cadera, columna, pecho, cuello, cabeza, hombroI, brazoI, anteI, manoI, brazoD, anteD, manoD, carreteA, carreteB, manivela, ojo,
                             P[0].muslo, P[1].muslo, P[0].tibia, P[1].tibia, P[0].pie, P[1].pie };
            reposo = Array.ConvertAll(huesos, t => t.localRotation);
            var d = new List<Transform>(); foreach (var t in manoI.GetComponentsInChildren<Transform>(true)) if (t != manoI && t.childCount > 0) d.Add(t);
            dedos = d.ToArray(); dedosR = Array.ConvertAll(dedos, t => t.localRotation);
            Quaternion inv = Quaternion.Inverse(transform.rotation);
            cabezaRel = inv * cabeza.rotation; manoRel = inv * manoI.rotation; caderaPos = modelo.InverseTransformPoint(cadera.position);
            foreach (var p in P)
            {
                Vector3 c = inv * (p.pie.position - transform.position); p.alto = c.y; p.casa = new Vector3(c.x * 0.86f, 0f, c.z); p.pieRel = inv * p.pie.rotation;
            }
            // eje del puño de la manivela, medido en Blender: (-0,882 · -0,455 · 0,125) → Unity (x→-x, -y→z, z→y)
            ejeManivela = Quaternion.Inverse(manivela.parent.rotation) * (transform.rotation * new Vector3(0.882f, 0.125f, 0.455f).normalized);
            foreach (var r in m.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                r.updateWhenOffscreen = true; var ms = r.materials;
                foreach (var x in ms) if (x.name.ToLowerInvariant().Contains("piloto")) piloto = x;
                r.materials = ms;
            }
            if (piloto == null) Debug.LogError("[Operador] falta el material del piloto");
            var l = new GameObject("piloto_luz"); l.transform.SetParent(F("piloto"), false);
            luz = DFLight.Add(l, LightType.Point, 1.6f); luz.color = new Color(1f, 0.06f, 0.03f); luz.range = 2.2f; luz.shadows = LightShadows.None; luzBase = luz.intensity;
            var f = new GameObject("operador_luz"); f.transform.SetParent(transform, false);
            halo = DFLight.Add(f, LightType.Point, Halo * 1.35f); halo.color = new Color(1f, 0.86f, 0.68f); halo.range = 3.4f; halo.shadows = LightShadows.None; halo.enabled = false;
        }

        static float Rumbo(Vector3 d, float def) { d.y = 0f; return d.sqrMagnitude < 1e-4f ? def : Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        static float S(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        // ------------------------------------------------------------------ Órdenes
        /// <summary>Lo pone en un punto sin andar (solo la primera vez, donde no lo ve ninguna cámara, y en las pruebas).</summary>
        public void Poner(Vector3 at)
        {
            gameObject.SetActive(true); transform.position = antes = at; altura = at.y; Andando = false; v = 0f; vel = Vector3.zero; colocado = false; mira = parpadea = false; miraK = 0f;
        }

        /// <summary>Anda por un camino ya calculado. cam = la cámara de la sala a la que va.</summary>
        public void Ir(List<Vector3> c, Vector3 cam)
        {
            camara = cam; mira = parpadea = false; camino.Clear(); largo.Clear(); hecho = 0f;
            if (c == null || c.Count < 2) { Andando = false; return; }
            float s = 0f; for (int i = 0; i < c.Count; i++) { if (i > 0) s += StationFind.Flat(c[i] - c[i - 1]).magnitude; camino.Add(c[i]); largo.Add(s); }
            Andando = s > 0.05f;
        }
        public Vector3 Destino => camino.Count > 0 ? camino[camino.Count - 1] : transform.position;
        public float Falta => Andando ? largo[largo.Count - 1] - hecho : 0f;
        public void Ocultar() { Andando = false; gameObject.SetActive(false); }

        /// <summary>Filma la sala: el cuerpo de tres cuartos y la cámara a otro lado, no a ti.</summary>
        public void Filmar()
        {
            mira = parpadea = false;
            objetivo = Rumbo(camara - transform.position, rumbo) + (Mathf.DeltaAngle(Rumbo(camara - transform.position, rumbo), rumbo) < 0f ? -1f : 1f) * UnityEngine.Random.Range(42f, 62f);
        }

        /// <summary>Gira solo la cabeza hacia la cámara de la sala; parpadeo = el piloto avisa de que va a caer.</summary>
        public void Mirar(bool parpadeo) { if (!mira) ladeo = UnityEngine.Random.value < 0.5f ? -1f : 1f; mira = true; parpadea = parpadeo; parpadeoT = 0f; }

        Vector3 En(float s, out Vector3 dir)
        {
            int i = 1; while (i < largo.Count - 1 && largo[i] < s) i++;
            float l = largo[i] - largo[i - 1]; dir = StationFind.Flat(camino[i] - camino[i - 1]).normalized;
            return Vector3.Lerp(camino[i - 1], camino[i], l > 1e-4f ? (s - largo[i - 1]) / l : 1f);
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return;
            // a tirones (o en las pruebas rápidas) se reparte en trozos cortos: los pasos salen igual
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / 0.034f), 1, 8); dt = Mathf.Min(dt / n, 0.05f);
            for (int i = 0; i < n; i++) Mover(dt);
            Postura(dt * n);
        }

        // ------------------------------------------------------------------ Por dónde va y dónde pisa
        void Mover(float dt)
        {
            Vector3 dir = Vector3.zero, pos = transform.position;
            if (Andando)
            {
                float total = largo[largo.Count - 1], falta = total - hecho;
                En(Mathf.Min(hecho + 0.45f, total), out Vector3 luego);
                float curva = Vector3.Angle(Quaternion.Euler(0f, rumbo, 0f) * Vector3.forward, luego), want = Velocidad * Mathf.Clamp(falta / 0.5f, 0.25f, 1f) * Mathf.Clamp(1.5f - curva / 120f, 0.3f, 1f);
                if (!mirable) want *= 3f;                                                          // nadie puede verlo: por ahí pasa deprisa
                float estira = 0f; foreach (var p in P) if (p.t >= 1f) estira = Mathf.Max(estira, StationFind.Flat(p.pos - transform.position - transform.rotation * p.casa).magnitude);
                want *= Mathf.Clamp(1.9f - estira / 0.24f, 0.12f, 1f);                             // no deja atrás el pie que apoya
                if (P[1].t < 1f) want *= 0.72f;                                                    // cojea: se frena mientras arrastra la derecha
                v = Mathf.MoveTowards(v, want, dt * (want < v ? 5f : mirable ? 1.6f : 5f)); hecho += v * dt;
                pos = En(Mathf.Min(hecho, total), out dir);
                // el cuerpo, algo de lado hacia el centro de lo que filma; por las puertas pasa casi de frente
                float d = Rumbo(luego, rumbo), lado = Mathf.DeltaAngle(d, Rumbo(camara - pos, d));
                objetivo = d + Mathf.Clamp(lado, -DeLado, DeLado) * S(1.2f - curva / 90f) * S((falta < 6f ? 1f : 0.45f));
                if (hecho >= total - 0.003f) { Andando = false; }
            }
            else v = Mathf.MoveTowards(v, 0f, dt * 2f);
            mirable = Visible == null || Visible(pos);
            float suelo = Suelo != null ? Suelo(pos, altura) : pos.y;
            altura = colocado ? Mathf.SmoothDamp(altura, suelo, ref alturaV, 0.12f, 5f, dt) : suelo;
            pos.y = altura;
            if (colocado) Salto = Mathf.Max(Salto, StationFind.Flat(pos - antes).magnitude);
            vel = Vector3.Lerp(vel, colocado ? StationFind.Flat(pos - antes) / dt : Vector3.zero, 1f - Mathf.Exp(-12f * dt)); antes = pos;
            if (!colocado && Andando) rumbo = objetivo;
            rumbo = Mathf.SmoothDampAngle(rumbo, mira ? rumbo : objetivo, ref rumboV, 0.42f, 130f, dt);
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, rumbo, 0f));

            if (!colocado) { foreach (var p in P) { p.pos = p.a = p.b = Pisar(p, 0f); p.yaw = p.yb = rumbo; p.t = 1f; } colocado = true; peso = Vector3.zero; }
            float peor = 0f; int cual = -1; bool alguno = false;
            for (int i = 0; i < 2; i++)
            {
                var p = P[i];
                if (p.t < 1f)
                {
                    p.t = Mathf.Min(1f, p.t + dt / p.dura); alguno = true;
                    if (!p.sono && (1f - p.t) * p.dura <= (p.cojea ? 0.17f : 0f)) { p.sono = true; Paso?.Invoke(p.cojea); }   // la que arrastra roza 0,17 s antes de apoyar
                    if (p.t < 0.75f) { p.b = Pisar(p, (1f - p.t) * p.dura + Adelanto); p.yb = rumbo; }      // corrige el sitio mientras está en el aire
                    float k = S(p.cojea ? Mathf.Pow(p.t, 0.8f) : p.t);
                    p.pos = Vector3.Lerp(p.a, p.b, k) + Vector3.up * Mathf.Sin(Mathf.PI * p.t) * (p.cojea ? 0.028f : 0.085f) * Mathf.Clamp01(0.35f + StationFind.Flat(p.b - p.a).magnitude * 1.8f);
                    p.yaw = Mathf.LerpAngle(p.ya, p.yb, k);
                    if (p.t >= 1f) { p.pos = p.b; Pasos++; caidaV -= p.cojea ? 0.34f : 0.2f; }
                    continue;
                }
                float e = StationFind.Flat(Pisar(p, 0f) - p.pos).magnitude / (v > 0.12f ? Umbral : 0.075f) + Mathf.Abs(Mathf.DeltaAngle(p.yaw, rumbo)) / (v > 0.12f ? 45f : 24f);
                if (i == turno) e *= 1.25f;                                                        // alterna
                if (e > peor) { peor = e; cual = i; }
            }
            if (!alguno && cual >= 0 && peor > 1f)
            {
                var p = P[cual]; p.a = p.pos; p.ya = p.yaw; p.t = 0f; p.sono = false; p.dura = Dura(p.cojea) * (v > 0.12f || mirable ? 1f : 1.3f) * Mathf.Clamp(Velocidad / Mathf.Max(v, 0.01f), 0.5f, 1f); p.b = Pisar(p, p.dura + Adelanto); p.yb = rumbo; turno = 1 - cual;
            }
            // el peso va al pie que apoya
            Vector3 apoyo = alguno ? (P[0].t < 1f ? P[1].pos : P[0].pos) : (P[0].pos + P[1].pos) / 2f;
            Vector3 w = Quaternion.Inverse(transform.rotation) * StationFind.Flat(apoyo - transform.position); w = new Vector3(Mathf.Clamp(w.x, -0.2f, 0.2f) * 0.42f, 0f, Mathf.Clamp(w.z, -0.2f, 0.2f) * 0.12f);
            peso = Vector3.SmoothDamp(peso, w, ref pesoV, 0.16f, 2f, dt);
            caidaV += (-caida * 170f - caidaV * 17f) * dt; caida += caidaV * dt;                      // la cadera cede un poco al pisar
        }

        Vector3 Pisar(Pierna p, float adelanto)
        {
            Vector3 q = transform.position + transform.rotation * p.casa + Vector3.ClampMagnitude(vel * adelanto, 0.34f); q.y = Suelo != null ? Suelo(q, altura) : altura; return q;
        }

        // ------------------------------------------------------------------ Postura
        void Postura(float dt)
        {
            for (int i = 0; i < huesos.Length; i++) huesos[i].localRotation = reposo[i];
            for (int i = 0; i < dedos.Length; i++) dedos[i].localRotation = dedosR[i];
            float t = Time.time, quieto = Mathf.Lerp(1f, 0.1f, miraK), anda = Mathf.Clamp01(v / Velocidad);
            Vector3 der = transform.right, fre = transform.forward;
            float resp = Mathf.Sin(t * 1.35f) * quieto;

            modelo.localPosition = peso + new Vector3(Mathf.Sin(t * 0.55f) * 0.012f * quieto * (1f - anda), -Agachado + caida + resp * 0.004f, 0f);
            // cadera y tronco: la cadera cae al lado de la pierna que va por el aire y el tronco lo compensa a medias
            float ladoAire = P[0].t < 1f ? -Mathf.Sin(Mathf.PI * P[0].t) : P[1].t < 1f ? Mathf.Sin(Mathf.PI * P[1].t) * 1.5f : 0f;
            Girar(cadera, -ladoAire * 3.2f, fre); Girar(cadera, (P[1].t < 1f ? 1f : -1f) * Mathf.Sin(Mathf.PI * Mathf.Min(P[0].t, P[1].t)) * 5f * anda, Vector3.up);
            Girar(columna, ladoAire * 5.5f - peso.x * 42f + Mathf.Sin(t * 0.55f) * 1.4f * quieto, fre);
            Girar(columna, 5f * anda + caida * -60f, der); Girar(pecho, 3f + resp * 1.5f, der);
            Girar(pecho, (P[1].t < 1f ? -1f : 1f) * Mathf.Sin(Mathf.PI * Mathf.Min(P[0].t, P[1].t)) * 6f * anda, Vector3.up);

            // si una pierna no llega a su pie, baja la cadera
            float baja0 = 0f;
            foreach (var p in P)
            {
                Vector3 h = p.muslo.position, o = p.pos + Vector3.up * p.alto; float L = (Vector3.Distance(p.muslo.position, p.tibia.position) + Vector3.Distance(p.tibia.position, p.pie.position)) * 0.995f;
                float pl = StationFind.Flat(h - o).magnitude, alt = Mathf.Sqrt(Mathf.Max(0f, L * L - pl * pl)); baja0 = Mathf.Max(baja0, h.y - o.y - alt);
            }
            cede = Mathf.Lerp(cede, Mathf.Clamp(baja0, 0f, 0.2f), 1f - Mathf.Exp(-22f * dt)); if (baja0 > cede) cede = Mathf.Min(baja0, 0.2f);
            modelo.position += Vector3.down * cede;
            // piernas
            foreach (var p in P)
            {
                float k = p.t < 1f ? Mathf.Sin(Mathf.PI * p.t) : 0f; Quaternion y = Quaternion.Euler(0f, p.yaw, 0f);
                Vector3 obj = p.pos + Vector3.up * p.alto;
                IK(p.muslo, p.tibia, p.pie, obj, y * new Vector3(p.casa.x > 0f ? 0.16f : -0.16f, 0f, 1f));
                p.pie.rotation = Quaternion.AngleAxis(p.cojea ? 14f * k : 20f * k * (p.t < 0.5f ? 1f : -0.35f), y * Vector3.right) * y * p.pieRel;
                float mal = (p.pie.position - obj).magnitude;
                if (p.t >= 1f && mirable && dt < 0.12f && mal > Patinazo) { Patinazo = mal; PeorPie = $"v={v:F2} cojea={p.cojea} pie-casa={StationFind.Flat(p.pos - transform.position - transform.rotation * p.casa).magnitude:F2} cede={cede:F2} caida={caida:F2} alturas pie={p.pos.y:F2} cuerpo={transform.position.y:F2} giro={Mathf.DeltaAngle(p.yaw, rumbo):F0} dt={dt:F3}"; }
            }

            // cámara de su cara: siempre recta; barre la sala a trozos o, si te encuentra, va despacio hasta tu cámara
            miraK = Mathf.MoveTowards(miraK, mira ? 1f : 0f, dt / 0.8f);
            if (t > panT) { panT = t + UnityEngine.Random.Range(1.6f, 3.8f); panA = UnityEngine.Random.Range(-34f, 34f); }
            Vector3 aCam = camara - cabeza.position; float relCam = Mathf.Clamp(Mathf.DeltaAngle(rumbo, Rumbo(aCam, rumbo)), -86f, 86f);
            float qy = mira ? relCam : panA * (Andando ? 0.55f : 1f), qp = mira ? Mathf.Clamp(-Mathf.Atan2(aCam.y, StationFind.Flat(aCam).magnitude) * Mathf.Rad2Deg, -48f, 35f) : Mathf.Sin(t * 0.37f) * 5f;
            yaw = Mathf.SmoothDamp(yaw, qy, ref yawV, mira ? 0.3f : 0.5f, 150f, dt); pit = Mathf.SmoothDamp(pit, qp, ref pitV, mira ? 0.34f : 0.6f, 90f, dt);
            Quaternion q = Quaternion.Euler(pit, rumbo + yaw, 0f) * Quaternion.Euler(0f, 0f, ladeo * 11f * S(miraK * 1.6f - 0.6f));
            cuello.rotation = transform.rotation * Quaternion.Euler(pit * 0.45f, yaw * 0.36f, 0f) * Quaternion.Inverse(transform.rotation) * cuello.rotation;
            cabeza.rotation = q * cabezaRel;
            Vector3 ejeC = q * Vector3.right;

            // mano izquierda: en el aire, junto al objetivo, girando un aro de foco que no existe; al andar baja y se balancea
            float foco = (Mathf.PerlinNoise(t * 0.7f, 3f) - 0.5f) * 2f * quieto, alza = mira ? 0f : Mathf.Lerp(1f, 0.25f, anda);   // al mirarte suelta el foco: el brazo no puede taparle el objetivo
            Vector3 cerca = Lente + q * new Vector3(-0.16f, -0.13f + foco * 0.02f, -0.16f);
            Vector3 baja = manoI.position + fre * (0.1f + (P[0].t < 1f ? -1f : 1f) * 0.07f * anda * Mathf.Sin(Mathf.PI * Mathf.Min(P[0].t, P[1].t)));
            alzaK = Mathf.MoveTowards(alzaK, alza, dt * (mira ? 1.5f : 0.9f));
            Quaternion manoR = Quaternion.Slerp(manoI.rotation, q * Quaternion.Euler(-70f, 0f, 24f * foco) * manoRel, S(alzaK));
            IK(brazoI, anteI, manoI, Vector3.Lerp(baja, cerca, S(alzaK)), -transform.right * 0.8f - Vector3.up - fre * 0.3f);
            manoI.rotation = manoR;
            for (int i = 0; i < dedos.Length; i++) dedos[i].localRotation = dedosR[i] * Quaternion.Euler((8f + 9f * Mathf.PerlinNoise(t * 1.3f, i * 0.7f)) * S(alzaK), 0f, 0f);
            // brazo derecho: la caja de la manivela a la altura de la cintura, y el esfuerzo de darle vueltas
            float mr = angMan * Mathf.Deg2Rad; Girar(brazoD, -9f + Mathf.Sin(mr) * 2.2f, der); Girar(anteD, -20f + Mathf.Cos(mr) * 3f, der);

            // mecanismos: carretes y manivela van a tirones pequeños y no paran; al mirarte se frenan casi del todo
            giro = Mathf.MoveTowards(giro, mira ? 0.18f : 1f, dt * 1.1f);
            float vm = giro * (0.8f + 0.4f * Mathf.Max(0f, Mathf.Sin(mr)));
            ang = Mathf.Repeat(ang + 95f * vm * dt, 360f); angMan = Mathf.Repeat(angMan + 230f * vm * dt, 360f);
            Girar(carreteA, ang, ejeC); Girar(carreteB, ang, ejeC); Girar(manivela, angMan, manivela.parent.rotation * ejeManivela);
            // ojo: saltos cortos; al mirarte se clava en el centro
            if (t > ojoT) { ojoT = t + UnityEngine.Random.Range(0.3f, 1.6f); ojoB = UnityEngine.Random.insideUnitCircle * 16f; }
            ojoA = Vector2.Lerp(ojoA, mira ? Vector2.zero : ojoB, 1f - Mathf.Exp(-14f * dt));
            Girar(ojo, ojoA.x, q * Vector3.up); Girar(ojo, ojoA.y, ejeC);

            if (halo.enabled) halo.transform.position = transform.position + StationFind.Flat(camara - transform.position).normalized * 0.95f + Vector3.up * 1.75f;
            // piloto: fijo y tenue; antes de tirar la cámara parpadea cada vez más deprisa
            float b = 0.35f;
            if (mira && parpadea) { parpadeoT += dt; parpadeoF += Mathf.Lerp(1.5f, 7f, parpadeoT / Operador.MiraTime) * dt; b = Mathf.Repeat(parpadeoF, 1f) < 0.5f ? 1f : 0.02f; }
            brillo = b;
            if (piloto != null) piloto.SetColor("_EmissiveColor", new Color(1f, 0.03f, 0.015f) * DFLight.EmissionNits(40f * b));
            luz.intensity = luzBase * b;
        }
        float alzaK, cede;

        static void Girar(Transform t, float g, Vector3 eje) { t.rotation = Quaternion.AngleAxis(g, eje) * t.rotation; }

        /// <summary>Dobla dos huesos (a-b-c) para que c llegue a 'fin', con la rodilla o el codo hacia 'polo'.</summary>
        static void IK(Transform a, Transform b, Transform c, Vector3 fin, Vector3 polo)
        {
            float l1 = Vector3.Distance(a.position, b.position), l2 = Vector3.Distance(b.position, c.position); Vector3 d = fin - a.position;
            float l = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.999f); if (d.sqrMagnitude < 1e-6f) return; d.Normalize();
            Vector3 p = Vector3.ProjectOnPlane(polo, d).normalized; float cos = Mathf.Clamp((l1 * l1 + l * l - l2 * l2) / (2f * l1 * l), -1f, 1f);
            Vector3 medio = a.position + (d * cos + p * Mathf.Sqrt(1f - cos * cos)) * l1;
            a.rotation = Quaternion.FromToRotation(b.position - a.position, medio - a.position) * a.rotation;
            b.rotation = Quaternion.FromToRotation(c.position - b.position, a.position + d * l - b.position) * b.rotation;
        }
    }
}

// Cómo se mueve Kila (31-12-2026, fran: «haz una animación más natural para Kila»). La usa Marcha, que decide por dónde y a qué
// velocidad va; aquí solo se decide la postura. Es un disfraz pesado con patas de 20 cm, así que:
//  · Anda como un oso de peluche: el cuerpo se vence sobre la pata que pisa y eso levanta la otra. La cadera acompaña a la zancada y
//    pecho y cabeza van llegando después, cada uno con su retraso.
//  · Al arrancar se echa adelante y al frenar se le va el cuerpo; al parar cierra el paso que llevaba, no se corta. Con prisa va
//    pasando sola del paso al trote (Marcha solo le dice la velocidad).
//  · Si gira en el sitio da pasitos, no rota como una peonza. A saltos se agacha, se estira en el aire y se aplasta al caer.
//  · Quieta respira, cambia el peso de pata y mira: fija la vista un rato, la mueve de golpe, a veces ladea la cabeza. Con Fija no
//    mueve nada y mira al frente (la noche 8, cuando se vuelve hacia Mikel).
// Los brazos y la radio son de una pieza con la barriga y no se mueven sueltos: si no, el modelo se deforma (herramientas/pesos_locutor_kila.py).
using UnityEngine;

namespace DeadFrequency
{
    class KilaAnim
    {
        readonly Transform holder, model, spine, head; readonly Transform[] thigh, foot;
        readonly Transform[] bones; readonly Quaternion[] rest;
        readonly Vector3 basePos, baseScale; readonly Quaternion baseRot; readonly float restFoot, leg;
        readonly float seed = Random.value * 100f;
        const float Cadera = 0.15f;                        // de la mitad del cuerpo a cada pata

        float ph, W, Vw, R, H;                             // fase del paso · cuánto anda · cuánto avanza · corre · salta (0..1)
        float vel, lean, leanV, aplasta, aplastaV, prevYaw, om, hopX = -1f, pata; bool fresh = true;
        float peso, pesoT, pesoV, pesoAt, mY, mP, mT, mYt, mPt, mTt, mYv, mPv, mTv, miraAt, reloj;
        int paso; Vector3 alto;                            // alto: qué eje del modelo mira hacia arriba
        public bool Fija;
        public Vector2 Cabeza;                              // giro de más de la cabeza (cabeceo, guiñada), para mirar a Mikel colgada del techo
        public System.Action<int, bool> Pisa;              // cada pisada (número, corriendo)

        public KilaAnim(Transform holder, Transform model, System.Func<string, Transform> F)
        {
            this.holder = holder; this.model = model;
            basePos = model.localPosition; baseRot = model.localRotation; baseScale = model.localScale;
            spine = F("spine"); head = F("head");
            thigh = new[] { F("thigh.L"), F("thigh.R") }; foot = new[] { F("foot.L"), F("foot.R") };
            bones = System.Array.FindAll(new[] { spine, head, thigh[0], thigh[1], foot[0], foot[1] }, t => t != null);
            rest = System.Array.ConvertAll(bones, t => t.localRotation);
            Vector3 u = Quaternion.Inverse(model.rotation) * holder.up;
            alto = new Vector3(Mathf.Round(Mathf.Abs(u.x)), Mathf.Round(Mathf.Abs(u.y)), Mathf.Round(Mathf.Abs(u.z)));
            restFoot = Suelo(holder.position, holder.up); leg = Mathf.Max(0.12f, thigh[0].position.y - foot[0].position.y);
        }

        public static bool Vale(System.Func<string, Transform> F) => F("spine") != null && F("head") != null && F("thigh.L") != null && F("thigh.R") != null && F("foot.L") != null && F("foot.R") != null;

        float Suelo(Vector3 p, Vector3 up) => Mathf.Min(Vector3.Dot(foot[0].position - p, up), Vector3.Dot(foot[1].position - p, up));

        /// <summary>De golpe, a la postura de reposo (sustos, reinicios, al ocultarse).</summary>
        public void Reposo()
        {
            W = Vw = R = H = vel = lean = leanV = aplasta = aplastaV = om = pata = 0f; hopX = -1f; peso = pesoT = pesoV = 0f; mY = mP = mT = mYt = mPt = mTt = 0f;
            fresh = true;
            if (model == null) return;
            model.localPosition = basePos; model.localRotation = baseRot; model.localScale = baseScale;
            for (int i = 0; i < bones.Length; i++) if (bones[i] != null) bones[i].localRotation = rest[i];
        }

        /// <summary>Aparece ya en marcha (viene de detrás de una pared).</summary>
        public void YaAndando(float v) { fresh = true; W = Vw = 1f; vel = v; }

        static void Muelle(ref float x, ref float v, float target, float w, float z, float dt)
        {
            // a pasos cortos: estable aunque el ordenador dé un tirón
            for (int n = Mathf.Max(1, Mathf.CeilToInt(dt / 0.008f)), i = 0; i < n; i++) { float h = dt / n; v += (w * w * (target - x) - 2f * z * w * v) * h; x += v * h; }
        }

        /// <summary>Un fotograma. pos y rot, dónde está de verdad; v, a cuánto va; ds, lo que ha avanzado; hop, por dónde va el salto
        /// (−1 = no salta; 0..1 en el aire; 2 = agachada, a punto de saltar o recién caída).</summary>
        public void Mueve(Vector3 pos, Quaternion rot, float v, float ds, bool run, float hop, float dt)
        {
            if (dt > 0f) Tiempo(rot, v, ds, run, hop, dt);
            Postura(pos, rot);
        }

        void Tiempo(Quaternion rot, float v, float ds, bool run, float hop, float dt)
        {
            Vector3 f = rot * Vector3.forward; float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, dy = fresh ? 0f : Mathf.DeltaAngle(prevYaw, yaw);
            if (Mathf.Abs(dy) > 60f) dy = 0f;              // la han cambiado de sitio, no ha girado
            prevYaw = yaw; bool nueva = fresh; fresh = false;
            if ((rot * Vector3.up).y < 0f) dy = -dy;       // boca abajo, girar a la derecha del mundo es girar a su izquierda
            om = Mathf.Lerp(om, dy / dt, 1f - Mathf.Exp(-dt * 25f));
            bool salta = hop >= 0f;

            R = Mathf.MoveTowards(R, salta ? 0f : run ? 1f : Mathf.InverseLerp(0.95f, 2.3f, v), dt * 5f);
            H = Mathf.MoveTowards(H, salta ? 1f : 0f, dt * 8f);
            float quiere = salta ? 0f : Mathf.Clamp01(Mathf.Max(v / 0.5f, Mathf.Abs(om) / 80f));
            W = Mathf.MoveTowards(W, quiere, dt * (quiere > W ? 8f : 4.5f));
            Vw = Mathf.MoveTowards(Vw, salta ? 0f : Mathf.Clamp01(v / 0.7f), dt * 6f);

            // Lo que avanza cada paso sale de la zancada, no al revés: así la pata que pisa no patina.
            float irregular = 0.92f + 0.16f * Mathf.PerlinNoise(reloj * 0.8f, seed);
            float arco = Mathf.Abs(dy) * Mathf.Deg2Rad * Cadera;
            if (!salta) ph += Mathf.PI * (ds / (Zancada() * irregular) + Mathf.Max(0f, arco - ds) / 0.22f);
            if (quiere < 0.05f && W > 0f) ph = Mathf.MoveTowards(ph, Mathf.Round(ph / Mathf.PI) * Mathf.PI, dt * 8f);   // cierra el paso
            int st = Mathf.FloorToInt(ph / Mathf.PI - 0.5f);   // apoya cuando la pata está más adelantada
            if (st != paso) { paso = st; if (W > 0.25f) { aplastaV += Mathf.Lerp(0.16f, 0.4f, R) * W; if (Vw > 0.3f) Pisa?.Invoke(st, R > 0.6f); } }

            // Inercia: al arrancar se echa adelante, al frenar se le va el cuerpo.
            float a = nueva ? 0f : (v - vel) / dt; vel = Mathf.MoveTowards(vel, v, dt * 14f); if (nueva) vel = v;
            float empuje = salta ? (hop > 1f ? 9f : Mathf.Lerp(7f, -7f, hop)) : Mathf.Lerp(2.5f, 12f, R) * Vw + Mathf.Clamp(a * 0.9f, -8f, 6f);
            Muelle(ref lean, ref leanV, empuje, 13f, 0.55f, dt); lean = Mathf.Clamp(lean, -14f, 17f);

            if (hopX >= 0f && hopX <= 1f && (hop < 0f || hop > 1f)) aplastaV += 1.1f;          // cae
            hopX = hop;
            pata = Mathf.Lerp(pata, !salta ? 0f : hop > 1f ? 6f : Mathf.Lerp(20f, -26f, Mathf.SmoothStep(0f, 1f, hop)), 1f - Mathf.Exp(-dt * 16f));
            Muelle(ref aplasta, ref aplastaV, salta ? (hop > 1f ? 0.07f : -0.025f) : 0f, 20f, 0.4f, dt);
            aplasta = Mathf.Clamp(aplasta, -0.05f, 0.1f);

            if (Fija) { mYt = mPt = mTt = 0f; pesoT = peso; miraAt = reloj; pesoAt = reloj; }
            else
            {
                reloj += dt;
                if (reloj > pesoAt) { pesoAt = reloj + Random.Range(2.8f, 6.5f); pesoT = Random.value < 0.25f ? 0f : (pesoT > 0f ? -1f : 1f) * Random.Range(0.5f, 1f); }
                if (reloj > miraAt)
                {
                    miraAt = reloj + Random.Range(1.3f, 4.5f); bool alFrente = Random.value < 0.45f;
                    mYt = alFrente ? 0f : Random.Range(-11f, 11f); mPt = Random.Range(-3f, 4f); mTt = Random.value < 0.3f ? Mathf.Sign(Random.value - 0.5f) * Random.Range(5f, 9f) : 0f;
                }
            }
            peso = Mathf.SmoothDamp(peso, pesoT, ref pesoV, 0.45f, 9f, dt);
            mY = Mathf.SmoothDamp(mY, mYt, ref mYv, 0.13f, 200f, dt); mP = Mathf.SmoothDamp(mP, mPt, ref mPv, 0.16f, 200f, dt); mT = Mathf.SmoothDamp(mT, mTt, ref mTv, 0.3f, 200f, dt);
        }

        float Abre => Mathf.Lerp(28f, 29f, R);             // grados de cada pata
        float Gira => Mathf.Lerp(13f, 9f, R);              // y de la cadera
        float Zancada() => Mathf.Lerp((2f * leg * Mathf.Sin(Abre * Mathf.Deg2Rad) + 2f * Cadera * Mathf.Sin(Gira * Mathf.Deg2Rad)) * 1.15f, 1.05f, R);

        void Postura(Vector3 pos, Quaternion rot)
        {
            float s = Mathf.Sin(ph), c = Mathf.Cos(ph), quieta = 1f - Mathf.Max(W, H);
            Vector3 up = rot * Vector3.up, right = rot * Vector3.right, fwd = rot * Vector3.forward;
            float vence = Mathf.Lerp(6.5f, 4f, R) * W * (0.88f + 0.24f * Mathf.PerlinNoise(seed, reloj * 0.9f));   // en ph = π pisa la izquierda: se vence a la izquierda
            float cadera = Gira * s * Vw, aire = R > 0f || Vw > 0f ? Mathf.Lerp(0.015f, 0.1f, R) * Vw * s * s : 0f;
            float respira = Mathf.Sin(reloj * 1.55f + seed), carga1 = peso * quieta;
            float lado = 0.035f * c * W + 0.026f * carga1;

            for (int i = 0; i < bones.Length; i++) bones[i].localRotation = rest[i];
            float e = aplasta - respira * 0.003f * quieta;
            model.localScale = Vector3.Scale(baseScale, Vector3.one * (1f + e * 0.45f) - alto * (e * 1.45f));
            Quaternion q = rot * Quaternion.Euler(lean * 0.75f, cadera, -vence * c);
            Vector3 p = pos + right * lado;
            Coloca(p, q);

            // Patas
            float pesoAng = Mathf.Asin(Mathf.Clamp(0.026f * carga1 / leg, -0.5f, 0.5f)) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                float si = i == 0 ? s : -s, zancada = si * Abre * Vw;
                float t = Mathf.Clamp(-zancada - lean * 0.3f + pata, -28f, 28f);   // más abierta, la ingle se estira
                Marcha.Turn(thigh[i], t, right); Marcha.Turn(thigh[i], -pesoAng, fwd);
                Marcha.Turn(foot[i], Mathf.Clamp(-t * 0.5f - lean * 0.75f, -18f, 18f), right); Marcha.Turn(foot[i], pesoAng + vence * c * 0.8f, fwd);
            }
            float baja = restFoot - Suelo(pos, up);        // la más baja, siempre en el suelo
            Coloca(p + up * (baja + aire), q);

            // Pecho y cabeza: cada uno llega un poco más tarde que el de abajo
            float sp = ph - 0.5f, hp = ph - 0.95f;
            Marcha.Turn(spine, Mathf.Clamp(lean * 0.3f + 1.8f * W * Mathf.Cos(2f * ph - 0.7f) + respira * 1.1f * quieta + aplasta * 60f, -9f, 9f), right);   // más doblada, la barriga se estira
            Marcha.Turn(spine, 0.5f * vence * Mathf.Cos(sp) - 2.2f * carga1, fwd);
            float giroP = -1.45f * Gira * Mathf.Sin(sp) * Vw;
            Marcha.Turn(spine, giroP, up);
            Marcha.Turn(head, Mathf.Clamp(-lean * 0.55f + 2.4f * W * Mathf.Cos(2f * ph - 1.7f) + mP, -6f, 9f), right);   // más atrás, el cuello se estira
            Marcha.Turn(head, 0.4f * vence * Mathf.Cos(hp) + 1.4f * carga1 + mT * (1f - 0.6f * W), fwd);
            Marcha.Turn(head, -(cadera + giroP) * 0.8f + mY * (1f - 0.6f * W) + Mathf.Clamp(om * 0.035f, -9f, 9f) + Cabeza.y, up); Marcha.Turn(head, Cabeza.x, right);   // al girar, la cabeza va por delante
        }

        void Coloca(Vector3 p, Quaternion r) => model.SetPositionAndRotation(p + r * Vector3.Scale(basePos, holder.lossyScale), r * baseRot);
    }
}

// Brazos del jugador en primera persona (Resources/Props/brazos.fbx, hechos con brazos_v1.py), colgados de la cámara.
// Cada mano va a un objetivo en el mundo con un IK sencillo (CCD de brazo y antebrazo) y puede cerrar el puño.
using UnityEngine;

namespace DeadFrequency
{
    [DefaultExecutionOrder(50)]
    public class PlayerArms : MonoBehaviour
    {
        /// <summary>0 = mano izquierda (en pantalla), 1 = derecha.</summary>
        public readonly Vector3[] target = new Vector3[2];
        public readonly float[] weight = new float[2];   // 0 = brazo caído (fuera de la vista), 1 = en el objetivo
        public readonly float[] grip = new float[2];     // 0 = mano abierta, 1 = puño
        public float tremble;                             // temblor de los brazos (forcejeo, miedo)

        Transform[] upper, fore, hand, fingers;
        Quaternion[] restU, restF, restH, restD;

        public static PlayerArms Create(Camera cam, Material litBase)
        {
            GameObject prefab = Resources.Load<GameObject>("Props/brazos");
            if (prefab == null || cam == null) return null;
            GameObject go = Instantiate(prefab, cam.transform, false);
            go.name = "BrazosJugador";
            go.transform.localPosition = Vector3.zero;
            foreach (Collider c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.allowOcclusionWhenDynamic = false;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                if (litBase == null) continue;
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == null) continue;
                    string n = mats[i].name.Replace(" (Instance)", "");
                    Color c = n.Contains("chaqueta") ? new Color(0.045f, 0.04f, 0.035f) : n.Contains("camisa") ? new Color(0.3f, 0.31f, 0.33f)
                            : n.Contains("una") ? new Color(0.62f, 0.48f, 0.42f) : n.Contains("correa") ? new Color(0.03f, 0.02f, 0.015f)
                            : n.Contains("reloj") ? new Color(0.5f, 0.42f, 0.25f) : new Color(0.56f, 0.38f, 0.29f);
                    var m = new Material(litBase) { name = n + "_df" };
                    foreach (var tex in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap", "_EmissiveColorMap", "_DetailMap" })
                        if (m.HasProperty(tex)) m.SetTexture(tex, null);
                    m.SetColor("_BaseColor", c.gamma);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", n.Contains("reloj") ? 1f : 0f);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", n.Contains("piel") ? 0.45f : 0.15f);
                    if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", Color.black);
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
            return go.AddComponent<PlayerArms>();
        }

        void Awake()
        {
            upper = new Transform[2]; fore = new Transform[2]; hand = new Transform[2]; fingers = new Transform[2];
            restU = new Quaternion[2]; restF = new Quaternion[2]; restH = new Quaternion[2]; restD = new Quaternion[2];
            foreach (string side in new[] { "L", "R" })
            {
                Transform u = StationFind.FindDeep(transform, "upper." + side);
                if (u == null) continue;
                // En pantalla: el brazo que queda a la izquierda de la cámara es el 0.
                Transform cam = transform.parent != null ? transform.parent : transform;
                int i = cam.InverseTransformPoint(u.position).x < 0f ? 0 : 1;
                upper[i] = u;
                fore[i] = StationFind.FindDeep(transform, "fore." + side);
                hand[i] = StationFind.FindDeep(transform, "hand." + side);
                fingers[i] = StationFind.FindDeep(transform, "fingers." + side);
                restU[i] = u.localRotation;
                restF[i] = fore[i].localRotation;
                restH[i] = hand[i].localRotation;
                restD[i] = fingers[i].localRotation;
            }
        }

        readonly Vector3[] sm = new Vector3[2], smVel = new Vector3[2];
        readonly bool[] smInit = new bool[2];
        readonly float[] wSm = new float[2], wVel = new float[2];

        public Vector3 HandPos(int i) => hand[i] != null ? hand[i].position : transform.position;

        void LateUpdate()
        {
            Transform cam = transform.parent != null ? transform.parent : transform;
            for (int i = 0; i < 2; i++)
            {
                if (upper[i] == null) continue;
                upper[i].localRotation = restU[i]; fore[i].localRotation = restF[i];
                hand[i].localRotation = restH[i]; fingers[i].localRotation = restD[i];
                // Peso y objetivo suavizados (muelle crítico): nada de saltos de un fotograma a otro.
                wSm[i] = Mathf.SmoothDamp(wSm[i], weight[i], ref wVel[i], 0.07f);
                if (wSm[i] <= 0.001f) { smInit[i] = false; continue; }
                Vector3 raw = target[i];
                if (!smInit[i]) { sm[i] = raw; smVel[i] = Vector3.zero; smInit[i] = true; }
                sm[i] = Vector3.SmoothDamp(sm[i], raw, ref smVel[i], 0.045f);
                Vector3 tgt = sm[i];
                // Respiración (siempre) y temblor (miedo, forcejeo).
                tgt += cam.up * Mathf.Sin(Time.time * 1.9f + i) * 0.006f;
                if (tremble > 0f)
                    tgt += cam.TransformVector(new Vector3(Mathf.PerlinNoise(Time.time * 9f, i * 7f) - 0.5f, Mathf.PerlinNoise(i * 3f, Time.time * 9f) - 0.5f, 0f)) * 0.03f * tremble;
                float wgt = wSm[i];
                // IK: varias pasadas de antebrazo y brazo hasta que la mano llega al objetivo.
                for (int it = 0; it < 6; it++)
                    foreach (Transform b in new[] { fore[i], upper[i] })
                    {
                        Vector3 from = hand[i].position - b.position, to = tgt - b.position;
                        if (from.sqrMagnitude < 1e-6f || to.sqrMagnitude < 1e-6f) continue;
                        b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(from, to), wgt) * b.rotation;
                    }
                // Codo hacia abajo y hacia fuera, como al cubrirse de verdad (el IK solo no lo garantiza).
                CoroPoser.AimElbow(upper[i], fore[i], hand[i], -cam.up + cam.right * (i == 0 ? -0.7f : 0.7f) - cam.forward * 0.2f, wgt);
                // Muñeca: los nudillos miran un poco más hacia delante que el antebrazo (puño firme, no caído).
                if (fingers[i] != null)
                {
                    Vector3 cur = fingers[i].position - hand[i].position;
                    Vector3 foreDir = (hand[i].position - fore[i].position).normalized;
                    Vector3 want = Vector3.Slerp(foreDir, cam.forward, 0.35f);
                    if (cur.sqrMagnitude > 1e-6f)
                        hand[i].rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(cur, want), 0.7f * wgt) * hand[i].rotation;
                }
                // Puño: los dedos se doblan hacia la palma (hacia abajo respecto a la cámara).
                // Las manos ya están modeladas en puño (brazos_v1.py): grip se conserva por compatibilidad.
            }
        }
    }
}

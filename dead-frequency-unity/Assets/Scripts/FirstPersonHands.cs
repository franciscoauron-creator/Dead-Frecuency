// Brazos de Mikel en primera persona con la linterna (Resources/Props/mikel_brazos.fbx, de herramientas/mikel_brazos.py,
// sacados de su modelo de Meshy). Van colgados de la cámara del paseo y se mueven con peso: se quedan un poco atrás al
// girar, se mecen con los pasos y respiran estando quieto. La luz de la linterna sale de la punta y apunta adonde miras.
using UnityEngine;

namespace DeadFrequency
{
    [DefaultExecutionOrder(60)]
    public class FirstPersonHands : MonoBehaviour
    {
        FirstPersonWalker walker;
        Transform cam, root, model, lightT;
        Light beam, spill;
        Renderer[] rends;
        Transform[,] fingers;
        Transform palm, palmN;
        readonly System.Collections.Generic.Dictionary<Transform, Quaternion> rest = new System.Collections.Generic.Dictionary<Transform, Quaternion>();
        // La pose de agarre ya viene cerrada desde Blender (mikel_brazos.py, por contacto con la linterna): aquí solo un
        // apretón que respira (º por falange: índice, corazón, anular, meñique y pulgar).
        static readonly float[,] Grip = { { 3f, 3f, 2f }, { 3f, 3f, 2f }, { 3f, 3f, 2f }, { 3f, 3f, 2f }, { 1f, 1f, 1f } };
        Material lens;
        Quaternion lagged;
        Vector3 posVel;
        // Mano y linterna en una capa propia que la cámara no dibuja: las pinta un pase aparte encima de todo el mapa
        // (con su propia profundidad para que los dedos se tapen bien entre sí). Así nunca atraviesan paredes ni objetos.
        public const int HandsLayer = 28;

        public static void Attach(FirstPersonWalker w)
        {
            if (w == null || w.Cam == null) return;
            GameObject prefab = Resources.Load<GameObject>("Props/mikel_brazos");
            if (prefab == null) return;
            var h = w.gameObject.AddComponent<FirstPersonHands>();
            h.Build(w, prefab);
            FirstPersonBody.Attach(w);
        }

        void Build(FirstPersonWalker w, GameObject prefab)
        {
            walker = w;
            cam = w.Cam.transform;
            root = new GameObject("ManosJugador").transform;
            root.SetParent(cam, false);
            model = Instantiate(prefab, root, false).transform;
            model.name = "mikel_brazos";

            // Girar el modelo para que sus marcas «cam_frente» y «cam_arriba» coincidan con la cámara (+Z delante, +Y arriba).
            Transform fr = StationFind.FindDeep(model, "cam_frente"), up = StationFind.FindDeep(model, "cam_arriba");
            if (fr != null && up != null)
            {
                Vector3 f = root.InverseTransformPoint(fr.position) - root.InverseTransformPoint(model.position);
                Vector3 u = root.InverseTransformPoint(up.position) - root.InverseTransformPoint(model.position);
                model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(f, u)) * model.localRotation;
            }

            rends = model.GetComponentsInChildren<Renderer>(true);
            Material skin = null;
            foreach (var r in rends)
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.allowOcclusionWhenDynamic = false;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
                if (skin == null) skin = r.sharedMaterial;
            }

            // Dedos (3 falanges cada uno, de mikel_brazos.py) y normal de la palma: hacia ahí se cierran.
            string[] names = { "indice", "corazon", "anular", "menique", "pulgar" };
            fingers = new Transform[5, 3];
            for (int f = 0; f < 5; f++)
                for (int q = 0; q < 3; q++)
                {
                    var b = StationFind.FindDeep(model, names[f] + (q + 1) + ".R");
                    fingers[f, q] = b;
                    if (b != null) rest[b] = b.localRotation;
                }
            palm = StationFind.FindDeep(model, "palma.R");
            palmN = StationFind.FindDeep(model, "palma_n.R");

            // Linterna: cuerpo de goma, cabezal metálico y cristal, a lo largo de agarre → punta.
            Transform grip = StationFind.FindDeep(model, "agarre"), tip = StationFind.FindDeep(model, "agarre_punta");
            if (grip != null && tip != null && skin != null)
            {
                Vector3 g = root.InverseTransformPoint(grip.position);
                Vector3 dir = (root.InverseTransformPoint(tip.position) - g).normalized;
                var lt = new GameObject("Linterna").transform;
                lt.SetParent(root, false);
                lt.localPosition = g;
                lt.localRotation = Quaternion.LookRotation(dir, Vector3.up);
                Part(lt, skin, new Vector3(0, 0, 0.04f), new Vector3(0.036f, 0.11f, 0.036f), new Color(0.10f, 0.10f, 0.11f), 0f, 0.45f);   // cuerpo
                Part(lt, skin, new Vector3(0, 0, 0.165f), new Vector3(0.05f, 0.025f, 0.05f), new Color(0.30f, 0.29f, 0.28f), 0.3f, 0.6f);  // cabezal
                var l = Part(lt, skin, new Vector3(0, 0, 0.191f), new Vector3(0.042f, 0.002f, 0.042f), new Color(1f, 0.95f, 0.85f), 0f, 0.95f);
                lens = l.material;
                lightT = new GameObject("Punta").transform;
                lightT.SetParent(lt, false);
                lightT.localPosition = new Vector3(0, 0, 0.2f);
                // Lo que rebota de la linterna en la propia mano: si no, en los pasillos oscuros la mano es una sombra negra.
                var sp = new GameObject("ReboteMano");
                sp.transform.SetParent(lt, false);
                sp.transform.localPosition = new Vector3(-0.10f, 0.17f, -0.02f);      // por encima y hacia la cámara: pegada a los dedos los quemaba por un lado y dejaba el resto negro (01-01-2027)
                spill = DFLight.Add(sp, LightType.Point, 0.2f);
                spill.range = 0.7f;
                spill.shadows = LightShadows.None;
                spill.color = new Color(1f, 0.9f, 0.78f);
            }
            beam = w.Flashlight;
            lagged = cam.rotation;

            // Encima de todo: capa propia fuera de la cámara y un pase de HDRP que la dibuja antes del postproceso
            // (misma exposición y luces), con profundidad propia limpia: la mano no la tapa nada del mapa.
            foreach (var t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = HandsLayer;
            // (la cámara la sigue dibujando: si se quita de su máscara, HDRP la descarta y el pase no tiene nada que pintar)
            var vol = w.Cam.gameObject.AddComponent<UnityEngine.Rendering.HighDefinition.CustomPassVolume>();
            vol.isGlobal = true;
            vol.targetCamera = w.Cam;
            vol.injectionPoint = UnityEngine.Rendering.HighDefinition.CustomPassInjectionPoint.BeforePostProcess;
            var pass = (UnityEngine.Rendering.HighDefinition.DrawRenderersCustomPass)vol.AddPassOfType(typeof(UnityEngine.Rendering.HighDefinition.DrawRenderersCustomPass));
            pass.name = "ManoEncima";
            pass.layerMask = 1 << HandsLayer;
            pass.renderQueueType = UnityEngine.Rendering.HighDefinition.CustomPass.RenderQueueType.All;
            pass.targetColorBuffer = UnityEngine.Rendering.HighDefinition.CustomPass.TargetBuffer.Camera;
            pass.targetDepthBuffer = UnityEngine.Rendering.HighDefinition.CustomPass.TargetBuffer.Custom;
            pass.clearFlags = UnityEngine.Rendering.ClearFlag.Depth;
        }

        static Renderer Part(Transform parent, Material baseMat, Vector3 pos, Vector3 scale, Color c, float metal, float smooth)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // el cilindro de Unity va a lo largo de su Y
            go.transform.localScale = scale;
            var r = go.GetComponent<Renderer>();
            var m = new Material(baseMat) { name = "linterna" };
            foreach (var t in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap", "_EmissiveColorMap" })
                if (m.HasProperty(t)) m.SetTexture(t, null);
            foreach (var k in new[] { "_MASKMAP", "_NORMALMAP", "_NORMALMAP_TANGENT_SPACE", "_EMISSIVE_COLOR_MAP" }) m.DisableKeyword(k);      // sin textura, «_MASKMAP» la volvía toda de metal: negra
            m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            r.material = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return r;
        }

        /// <summary>Cierra cada dedo hacia la palma alrededor de la linterna, de la base a la punta (cada falange gira
        /// sobre lo que ya giró la anterior), con un apretón que respira un poco.</summary>
        void CloseFingers()
        {
            if (fingers == null || palm == null || palmN == null) return;
            Vector3 n = (palmN.position - palm.position).normalized;
            float squeeze = 0.5f + 0.5f * Mathf.Sin(Time.time * 1.3f);
            for (int f = 0; f < 5; f++)
                for (int q = 0; q < 3; q++)
                {
                    Transform b = fingers[f, q];
                    if (b == null) continue;
                    b.localRotation = rest[b];
                    Transform next = q < 2 ? fingers[f, q + 1] : null;
                    Vector3 dir = next != null ? next.position - b.position : (q > 0 && fingers[f, q - 1] != null ? b.position - fingers[f, q - 1].position : b.forward);
                    Vector3 axis = Vector3.Cross(dir, n);
                    if (axis.sqrMagnitude < 1e-8f) continue;
                    b.rotation = Quaternion.AngleAxis(Grip[f, q] * squeeze, axis.normalized) * b.rotation;
                }
        }

        Vector3 steady;
        float raise = 1f;          // 0 = bajada (fuera de la pantalla), 1 = en alto
        bool wantUp = true;
        Renderer[] flashParts;
        AudioSource clickSrc;

        /// <summary>Todavía no tiene linterna: la mano no sale.</summary>
        public void Remove()
        {
            wantUp = false; raise = 0f;
            if (beam != null) beam.enabled = false;
            if (spill != null) spill.enabled = false;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        }

        /// <summary>F: apagar (clic y bajar la mano) o encender (subirla; la luz se enciende al llegar arriba).</summary>
        public void Toggle()
        {
            wantUp = !wantUp;
            if (!wantUp && beam != null && beam.enabled) { beam.enabled = false; Click(); }
        }

        /// <summary>La saca si la llevaba guardada.</summary>
        public void Encender() { if (!wantUp) Toggle(); }

        void Click()
        {
            if (clickSrc == null) { clickSrc = gameObject.AddComponent<AudioSource>(); clickSrc.playOnAwake = false; clickSrc.spatialBlend = 0f; }
            if (clickSrc != null || clickSrc == null) return;   // (03-12-2026) sin clic de linterna: el único clic de tecla es el de abrir cámaras
            AudioClip c = StationFind.RandomClip("sfx/click", 5);
            if (c != null) { clickSrc.pitch = Random.Range(1.15f, 1.3f); clickSrc.PlayOneShot(c, 0.5f); }
        }

        void LateUpdate()
        {
            if (root == null) return;
            if (flashParts == null) flashParts = System.Array.FindAll(root.GetComponentsInChildren<Renderer>(true), r => System.Array.IndexOf(rends, r) < 0);
            bool show = walker != null && walker.enabled && walker.isActiveAndEnabled;
            if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
            if (!show) return;
            float dt = Time.deltaTime;

            // Se quedan un poco atrás al girar (como el peso del brazo) y vuelven.
            lagged = Quaternion.Slerp(lagged, cam.rotation, 1f - Mathf.Exp(-dt * 24f));
            Quaternion rel = Quaternion.Inverse(cam.rotation) * lagged;
            rel.ToAngleAxis(out float ang, out Vector3 axis);
            if (ang > 180f) ang -= 360f;
            rel = Quaternion.AngleAxis(Mathf.Clamp(ang, -2.5f, 2.5f), axis);   // poco: el brazo se movía demasiado

            // Mano estable (pegaba muchos botes): sin vaivén propio; además compensa casi todo el cabeceo de la cámara,
            // así que al andar la mano apenas se mueve. Solo una respiración muy leve. Las paredes ya no la tapan: se
            // dibuja encima de todo (pase propio, ver Build), así que no hace falta retirarla.
            Vector3 want = -walker.HeadBob * 0.8f + new Vector3(0f, Mathf.Sin(Time.time * 1.6f) * 0.001f, 0f);
            steady = Vector3.SmoothDamp(steady, want, ref posVel, 0.05f);

            // Subir / bajar la linterna (F): al apagar, clic y la mano baja hasta salir de la pantalla; al encender,
            // sube y la luz se enciende al llegar arriba.
            raise = Mathf.MoveTowards(raise, wantUp ? 1f : 0f, dt / (wantUp ? 0.38f : 0.32f));
            float e = raise * raise * (3f - 2f * raise);
            if (wantUp && beam != null && !beam.enabled && raise > 0.85f) { beam.enabled = true; Click(); }
            bool visible = raise > 0.001f;
            foreach (var r in rends) if (r != null && r.enabled != visible) r.enabled = visible;
            if (flashParts != null) foreach (var r in flashParts) if (r.enabled != visible) r.enabled = visible;
            root.localPosition = steady + new Vector3(0.06f, -0.38f, -0.08f) * (1f - e);
            root.localRotation = rel * Quaternion.Euler(35f * (1f - e), 10f * (1f - e), -8f * (1f - e));
            CloseFingers();

            // La luz sale de la punta y apunta a lo que miras (a unos metros, por el centro de la vista).
            if (beam != null && lightT != null)
            {
                beam.transform.position = lightT.position;
                Vector3 aim = cam.position + cam.forward * 6f;
                beam.transform.rotation = Quaternion.Slerp(Quaternion.LookRotation(aim - lightT.position), lightT.rotation, 0.25f);
                if (lens != null)
                    lens.SetColor("_EmissiveColor", beam.enabled ? new Color(1f, 0.93f, 0.8f) * DFLight.EmissionNits(0.35f * walker.Fallo) : Color.black);
                if (spill != null) spill.enabled = beam.enabled && walker.Fallo > 0.02f;
            }
        }
    }
}

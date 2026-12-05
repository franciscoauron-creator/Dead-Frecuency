// Susto final: el animatrónico aparece delante de la cámara, se abalanza, la vista tiembla y suena el grito.
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace DeadFrequency
{
    [DisallowMultipleComponent]
    public partial class Jumpscare : MonoBehaviour
    {
        public float duration = 1.2f;
        [Tooltip("Distancia inicial y final de la cara respecto a la cámara (m).")]
        public float startDistance = 1.5f;
        public float endDistance = 0.42f;
        public float lungeTime = 0.22f;
        public float shakeDegrees = 3.5f;
        [Range(0f, 1f)] public float screamVolume = 1f;
        [Tooltip("Altura de la cara como fracción de la altura del modelo (origen en los pies).")]
        [Range(0.5f, 1f)] public float faceHeight = 0.80f;   // Locutor v2: ojos a 1,505 m de 1,88 m

        public bool Playing { get; private set; }

        Action pending;
        AudioSource scream;
        Transform rig;
        float flash;

        void Awake()
        {
            scream = StationFind.MakeSource(gameObject, 0f, false);
            scream.priority = 0;
        }

        public void Play(CharId c, Action done)
        {
            pending += done;
            if (Playing) return;
            StartCoroutine(Run(c));
        }

        /// <summary>Quita el modelo del susto y devuelve el control (para reintentar la noche sin recargar escena).</summary>
        public void Clear()
        {
            StopAllCoroutines();
            if (rig != null) Destroy(rig.gameObject);
            rig = null;
            Playing = false;
            flash = 0f;
            Cinematic = false;
            RestoreBackdrop();
            var office = GetComponent<OfficeController>();
            if (office != null)
            {
                office.Locked = false;
                office.ShakeEuler = Vector3.zero;
                office.ScriptedView = false;
            }
            var presenter = GetComponent<AnimatronicPresenter>();
            if (presenter != null)
                foreach (CharId id in new[] { CharId.Locutor, CharId.Mascota, CharId.Coro }) presenter.SetSuppressed(id, false);
        }

        IEnumerator Run(CharId c)
        {
            Playing = true;
            var office = GetComponent<OfficeController>();
            var presenter = GetComponent<AnimatronicPresenter>();
            if (office != null)
            {
                office.ForceCloseTablet();
                office.Locked = true;
            }
            Camera cam = office != null && office.ViewCamera != null ? office.ViewCamera : Camera.main;

            if (presenter != null) presenter.SetSuppressed(c, true);

            Cinematic = true;   // sin HUD durante el susto
            float eyeH = 1.5f;
            // Encuadre por personaje. Coro: tres caras altas en un halo ancho, algo más lejos para que entren las tres.
            // Kila: el halo sube su altura total y su cabeza de oso es grande, con el hocico por delante.
            float faceFrac = c == CharId.Coro ? 0.85f : c == CharId.Mascota ? 0.72f : faceHeight;
            float endDist = c == CharId.Coro ? 0.55f : c == CharId.Mascota ? 0.6f : endDistance;
            Transform pivot = null;
            Light faceLight = null;
            if (cam != null)
            {
                if (rig != null) Destroy(rig.gameObject);
                rig = new GameObject("JumpscareRig").transform;
                rig.SetParent(cam.transform, false);
                pivot = new GameObject("Pivot").transform;
                pivot.SetParent(rig, false);
                float yawOff = presenter != null ? presenter.YawOffset(c) : 0f;
                // Girado 180°: el modelo (que mira a su +Z) queda de cara a la cámara.
                pivot.localRotation = Quaternion.Euler(0f, 180f + yawOff, 0f);

                GameObject prefab = presenter != null ? presenter.ModelFor(c) : null;
                GameObject model;
                if (prefab != null)
                {
                    // Se mide en el origen del mundo antes de colgarlo de la cámara.
                    model = Instantiate(prefab, Vector3.zero, prefab.transform.rotation);
                    float top = MeasureTop(model);
                    if (top > 0.3f) eyeH = top * faceFrac;
                    model.transform.SetParent(pivot, false);
                    model.transform.localPosition = prefab.transform.localPosition;
                    model.transform.localRotation = prefab.transform.localRotation;
                }
                else
                {
                    // Sin modelo: una silueta oscura para que el susto siga funcionando.
                    model = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    var col = model.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    model.transform.SetParent(pivot, false);
                    model.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                    model.transform.localScale = new Vector3(0.6f, 0.85f, 0.6f);
                    var r = model.GetComponent<Renderer>();
                    if (r != null) r.material.color = new Color(0.05f, 0.04f, 0.04f);
                    eyeH = 1.5f;
                }
                foreach (Collider col in model.GetComponentsInChildren<Collider>(true)) col.enabled = false;

                // Luz dura entre la cara y la cámara para que se vea aunque la oficina esté a oscuras.
                var lg = new GameObject("FaceLight");
                lg.transform.SetParent(pivot, false);
                lg.transform.localPosition = new Vector3(0f, eyeH + 0.15f, 0.55f);
                faceLight = DFLight.Add(lg, LightType.Point, 0.6f);
                faceLight.range = 3f;
                DFLight.SetLegacy(faceLight, 0.6f);   // los modelos de Meshy son claros: con más se queman
                faceLight.color = new Color(1f, 0.85f, 0.75f);
                faceLight.shadows = LightShadows.None;
                pivot.localPosition = new Vector3(0f, -eyeH, startDistance);
                BlackBackdrop(cam, rig.gameObject);
            }

            // Golpe sonoro propio de cada uno (herramientas/stingers.py); si falta, el grito de siempre.
            string sting = "sfx/stinger_" + (c == CharId.Mascota ? "mascota" : c == CharId.Coro ? "coro" : "locutor");
            if (Night.Clip(sting) == null) sting = "sfx/scream";
            PlaySfx(sting, screamVolume);
            flash = 1f;

            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / Mathf.Max(0.01f, lungeTime));
                float ease = 1f - Mathf.Pow(1f - k, 3f);
                float dist = Mathf.Lerp(startDistance, endDist, ease);
                if (pivot != null)
                {
                    float bob = Mathf.Sin(t * 38f) * 0.018f;
                    pivot.localPosition = new Vector3(UnityEngine.Random.Range(-0.012f, 0.012f), -eyeH + bob, dist);
                }
                float s = shakeDegrees * (1f - 0.5f * t / duration);
                if (office != null)
                    office.ShakeEuler = new Vector3(UnityEngine.Random.Range(-s, s), UnityEngine.Random.Range(-s, s), UnityEngine.Random.Range(-s, s) * 0.6f);
                if (faceLight != null) DFLight.SetLegacy(faceLight, UnityEngine.Random.value > 0.15f ? 0.6f : 0.12f);
                flash = Mathf.Max(0f, flash - Time.deltaTime * 6f);
                yield return null;
            }

            if (office != null) office.ShakeEuler = Vector3.zero;
            Cinematic = false;
            flash = 0f;
            Playing = false;
            // El modelo se queda congelado delante de la cámara hasta Clear() (pantalla de fin de noche encima).
            Action cb = pending;
            pending = null;
            if (cb != null) cb();
        }

        // Fondo negro (todos los sustos): la cámara solo dibuja el rig del susto; la oficina no se ve. Clear() lo devuelve.
        const int BackdropLayer = 30;   // capa libre (no la usa nada más)
        Camera backdropCam;
        int backdropMask;
        HDAdditionalCameraData.ClearColorMode backdropMode;
        Color backdropColor;

        void BlackBackdrop(Camera cam, GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = BackdropLayer;
            backdropCam = cam;
            backdropMask = cam.cullingMask;
            cam.cullingMask = 1 << BackdropLayer;
            var hd = cam.GetComponent<HDAdditionalCameraData>();
            if (hd == null) return;
            backdropMode = hd.clearColorMode;
            backdropColor = hd.backgroundColorHDR;
            hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            hd.backgroundColorHDR = Color.black;
        }

        void RestoreBackdrop()
        {
            if (backdropCam == null) return;
            backdropCam.cullingMask = backdropMask;
            var hd = backdropCam.GetComponent<HDAdditionalCameraData>();
            if (hd != null) { hd.clearColorMode = backdropMode; hd.backgroundColorHDR = backdropColor; }
            backdropCam = null;
        }

        static float MeasureTop(GameObject go)
        {
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return 0f;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            return b.max.y;
        }

        /// <summary>Mientras dura el susto el HUD no se dibuja.</summary>
        public static bool Cinematic;

        /// <summary>Se avisa de cada sonido del susto (lo usa AutoShot para montar el audio de los vídeos).</summary>
        public static Action<string, float> SfxPlayed;

        void PlaySfx(string path, float vol)
        {
            SfxPlayed?.Invoke(path, vol);
            AudioClip clip = Night.Clip(path);
            if (clip != null && scream != null) scream.PlayOneShot(clip, vol);
        }

        void OnGUI()
        {
            if (flash <= 0f) return;
            GUI.depth = -20;
            GUI.color = new Color(1f, 0.92f, 0.9f, flash * 0.6f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}

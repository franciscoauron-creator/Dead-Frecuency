// Ajustes gráficos del jugador (página «Gráficos» de la pausa): escalado DLSS/STP, límite de fps, calidad de efectos
// y sincronía vertical. Se guardan aparte de la partida (deadfrequency.graphics.v1) y se aplican en vivo a cada cámara
// al renderizarla, así valen también para las cámaras creadas en tiempo de juego (paseo, cintas...).
using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DeadFrequency
{
    public static class DFGraphics
    {
        const string Key = "deadfrequency.graphics.v1";

        public static readonly string[] UpscaleNames = { "Nativo (sin escalar)", "Calidad", "Equilibrado", "Rendimiento", "Ultra rendimiento" };
        // UnityEngine.NVIDIA.DLSSQuality: 0 MaximumPerformance · 1 Balanced · 2 MaximumQuality · 3 UltraPerformance
        static readonly uint[] DlssQuality = { 2, 2, 1, 0, 3 };
        static readonly float[] StpPercent = { 100f, 67f, 58f, 50f, 33f };   // sin NVIDIA: STP a este % de resolución
        public static readonly int[] FpsValues = { 30, 60, 120, 144, 200, 240, -1 };
        public static readonly string[] EffectNames = { "Bajo", "Medio", "Alto" };

        [Serializable] class Raw { public int upscale = 3, fps = 5, effects = 2, vsync; }
        static Raw cur;
        static int version = 1;

        public static int Upscale { get => R.upscale; set { R.upscale = Mathf.Clamp(value, 0, UpscaleNames.Length - 1); Save(); } }
        public static int FpsIndex { get => R.fps; set { R.fps = Mathf.Clamp(value, 0, FpsValues.Length - 1); Save(); } }
        public static int Effects { get => R.effects; set { R.effects = Mathf.Clamp(value, 0, EffectNames.Length - 1); Save(); } }
        public static bool VSync { get => R.vsync != 0; set { R.vsync = value ? 1 : 0; Save(); } }

        static Raw R
        {
            get
            {
                if (cur != null) return cur;
                try { cur = JsonUtility.FromJson<Raw>(PlayerPrefs.GetString(Key, "")); } catch { }
                return cur ??= new Raw();
            }
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(R));
            PlayerPrefs.Save();
            Apply();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Init()
        {
            RenderPipelineManager.beginCameraRendering += (ctx, cam) => ApplyTo(cam);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += (s, m) => CacheStaticShadows();
            CacheStaticShadows();
            // Sin NVIDIA el escalado es STP: su % lo da esta función (con DLSS manda el modo de DLSS).
            DynamicResolutionHandler.SetDynamicResScaler(() => StpPercent[R.upscale], DynamicResScalePolicyType.ReturnsPercentage);
            Apply();
        }

        /// <summary>Las sombras de lo que no se mueve (lo horneado en lightmaps) se dibujan una vez y se guardan; cada
        /// fotograma solo se dibujan las de lo que se mueve (animatrónicos, puertas, linterna). Las ~65 luces mixtas
        /// redibujaban todas sus sombras en cada fotograma (~3 ms de GPU que DLSS no reduce).</summary>
        static void CacheStaticShadows()
        {
            // (05-12, búsqueda de tirones) -dfnoshadowcache: sin sombras guardadas, como antes (para comparar)
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-dfnoshadowcache") >= 0) return;
            foreach (var r in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.lightmapIndex >= 0 && r.lightmapIndex < 0xFFFE) r.staticShadowCaster = true;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.shadows == LightShadows.None || l.bakingOutput.lightmapBakeType != LightmapBakeType.Mixed) continue;
                var hd = l.GetComponent<HDAdditionalLightData>();
                if (hd == null) continue;
                hd.shadowUpdateMode = ShadowUpdateMode.OnDemand;
                hd.alwaysDrawDynamicShadows = true;
                hd.RequestShadowMapRendering();
            }
        }

        static void Apply()
        {
            version++;
            bool test = Array.IndexOf(Environment.GetCommandLineArgs(), "-dfshot") >= 0;
            QualitySettings.vSyncCount = VSync && !test ? 1 : 0;
            Application.targetFrameRate = test ? -1 : FpsValues[R.fps];
        }

        static readonly System.Collections.Generic.Dictionary<Camera, int> applied = new();

        static void ApplyTo(Camera cam)
        {
            if (cam == null || cam.cameraType != CameraType.Game) return;
            if (applied.TryGetValue(cam, out int v) && v == version) return;
            applied[cam] = version;
            var d = cam.GetComponent<HDAdditionalCameraData>();
            if (d == null) return;

            // Escalado solo en las cámaras que pintan en pantalla (la CCTV va a una textura pequeña).
            if (cam.targetTexture == null)
            {
                bool up = R.upscale > 0 && Array.IndexOf(Environment.GetCommandLineArgs(), "-dfnodlss") < 0;   // -dfnodlss: comparar sin DLSS
                d.allowDynamicResolution = up;
                d.allowDeepLearningSuperSampling = up;
                d.deepLearningSuperSamplingUseCustomQualitySettings = true;
                d.deepLearningSuperSamplingQuality = DlssQuality[R.upscale];
                d.deepLearningSuperSamplingUseOptimalSettings = true;
            }

            // Efectos: Medio quita reflejos SSR y sombras de contacto; Bajo además niebla volumétrica y SSAO.
            d.customRenderingSettings = true;
            Set(d, FrameSettingsField.SSR, R.effects >= 2);
            Set(d, FrameSettingsField.ContactShadows, R.effects >= 2);
            Set(d, FrameSettingsField.Volumetrics, R.effects >= 1);
            Set(d, FrameSettingsField.SSAO, R.effects >= 1);
        }

        static void Set(HDAdditionalCameraData d, FrameSettingsField f, bool on)
        {
            d.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)f] = true;
            d.renderingPathCustomFrameSettings.SetEnabled(f, on);
        }
    }
}

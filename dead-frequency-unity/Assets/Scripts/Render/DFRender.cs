// Utilidades de render de HDRP para Dead Frequency:
//  - DFLight: conversión de las intensidades heredadas del Built-in a unidades físicas (candelas / nits) y alta de luces HDRP.
//  - DFRender: ajuste de cámaras (oficina, CCTV, paseo, interfaz) y capas de volumen.
//  - DFBrightness: el brillo del jugador (GameSettings.BrightnessFactor) en vivo como post-exposure en todas las escenas.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DeadFrequency
{
    public static class DFLight
    {
        /// <summary>Exposición fija de la noche (EV100). La usan los perfiles de volumen y las conversiones de abajo.</summary>
        public const float NightEV100 = 3f;

        /// <summary>Inverso del multiplicador de exposición de HDRP a NightEV100 (1,2·2^EV): un píxel de valor v necesita v·esto nits.</summary>
        public static float ExposureScale => 1.2f * Mathf.Pow(2f, NightEV100);

        /// <summary>El Built-in atenuaba 1/(1+25·d²/r²) y HDRP es físico (1/d²): a ~2 m del foco hace falta ×1,8 para igualar.</summary>
        const float FalloffMatch = 1.8f;

        /// <summary>Intensidad del Built-in (en gamma: GraphicsSettings.lightsUseLinearIntensity estaba a false) → candelas.</summary>
        public static float Candela(float legacy) =>
            Mathf.GammaToLinearSpace(Mathf.Max(0f, legacy)) * Mathf.PI * ExposureScale * FalloffMatch;

        /// <summary>Intensidad del Built-in de una luz de área → nits (luminancia).</summary>
        public static float Nits(float legacy) => Mathf.GammaToLinearSpace(Mathf.Max(0f, legacy)) * ExposureScale;

        /// <summary>Emisión lineal "de pantalla" (la que se veía en Built-in) → nits para el material de HDRP.</summary>
        public static float EmissionNits(float linear) => Mathf.Max(0f, linear) * ExposureScale;

        /// <summary>Convierte una intensidad heredada según el tipo de luz.</summary>
        public static float FromLegacy(Light l, float legacy) =>
            l.type == LightType.Rectangle || l.type == LightType.Disc ? Nits(legacy) : Candela(legacy);

        /// <summary>Asegura los datos de HDRP de una luz existente (p. ej. importada del FBX) sin perder tipo, color ni alcance.</summary>
        public static HDAdditionalLightData Ensure(Light l)
        {
            var hd = l.GetComponent<HDAdditionalLightData>();
            if (hd != null) return hd;
            var type = l.type; var col = l.color; float range = l.range, ang = l.spotAngle, inner = l.innerSpotAngle;
            Vector2 area = l.areaSize; var shadows = l.shadows; bool en = l.enabled;
#if UNITY_EDITOR
            var bake = l.lightmapBakeType;   // solo existe en el editor
#endif
            hd = l.gameObject.AddComponent<HDAdditionalLightData>();
            HDAdditionalLightData.InitDefaultHDAdditionalLightData(hd);
            l.type = type; l.color = col; l.range = range; l.spotAngle = ang; l.innerSpotAngle = inner;
            l.areaSize = area; l.shadows = shadows; l.enabled = en;
#if UNITY_EDITOR
            l.lightmapBakeType = bake;
#endif
            l.enableSpotReflector = false;
            l.lightUnit = type == LightType.Rectangle || type == LightType.Disc ? LightUnit.Nits
                        : type == LightType.Directional ? LightUnit.Lux : LightUnit.Candela;
            return hd;
        }

        /// <summary>Crea una luz de HDRP en tiempo de ejecución con una intensidad heredada del Built-in.</summary>
        public static Light Add(GameObject go, LightType type, float legacyIntensity)
        {
            var hd = go.AddHDLight(type);
            var l = hd.GetComponent<Light>();
            l.lightUnit = type == LightType.Rectangle || type == LightType.Disc ? LightUnit.Nits : LightUnit.Candela;
            l.intensity = FromLegacy(l, legacyIntensity);
            return l;
        }

        /// <summary>Pone una intensidad heredada (Built-in) en una luz de HDRP.</summary>
        public static void SetLegacy(Light l, float legacyIntensity)
        {
            if (l != null) l.intensity = FromLegacy(l, legacyIntensity);
        }
    }

    public static class DFRender
    {
        /// <summary>Capa del volumen exclusivo de la CCTV (definida en TagManager por DFHdrpSetup).</summary>
        public const int CctvVolumeLayer = 29;
        public const string CctvVolumeLayerName = "DFCctvLook";

        static HDAdditionalCameraData Data(Camera cam)
        {
            var d = cam.GetComponent<HDAdditionalCameraData>();
            if (d == null) d = cam.gameObject.AddComponent<HDAdditionalCameraData>();
            return d;
        }

        /// <summary>Cámara del jugador (oficina / paseo): fondo negro, TAA, volúmenes de la capa por defecto.</summary>
        public static void SetupPlayerCamera(Camera cam)
        {
            if (cam == null) return;
            var d = Data(cam);
            d.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            d.backgroundColorHDR = Color.black;
            d.volumeLayerMask = 1;   // Default
            d.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            d.TAAQuality = HDAdditionalCameraData.TAAQualityLevel.High;
            d.allowDynamicResolution = true;          // DLSS / STP (ajustes en el asset de HDRP)
            d.allowDeepLearningSuperSampling = true;
            d.dithering = true;
            d.stopNaNs = true;
            cam.allowHDR = true;
            cam.allowMSAA = false;
        }

        /// <summary>Cámara de seguridad: renderiza a RenderTexture con su propio volumen (vídeo viejo) además del de la noche.</summary>
        public static void SetupCctvCamera(Camera cam)
        {
            if (cam == null) return;
            var d = Data(cam);
            d.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            d.backgroundColorHDR = Color.black;
            d.volumeLayerMask = 1 | (1 << CctvVolumeLayer);
            // SMAA: la cámara salta de sala en sala y el TAA dejaría estelas al cambiar.
            d.antialiasing = HDAdditionalCameraData.AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            d.dithering = true;
            d.stopNaNs = true;
            d.hasPersistentHistory = false;
            cam.allowHDR = true;
            cam.allowMSAA = false;
        }

        /// <summary>Cámaras que solo limpian a negro (todo es OnGUI).</summary>
        public static void SetupUiCamera(Camera cam)
        {
            if (cam == null) return;
            var d = Data(cam);
            d.clearColorMode = HDAdditionalCameraData.ClearColorMode.Color;
            d.backgroundColorHDR = Color.black;
            d.antialiasing = HDAdditionalCameraData.AntialiasingMode.None;
            d.volumeLayerMask = 1;
        }
    }

    /// <summary>
    /// Brillo del jugador en vivo: un volumen global (prioridad máxima, sin destruir entre escenas) con solo
    /// Color Adjustments → Post Exposure = log2(BrightnessFactor). 0 → −1 EV, 0,5 → 0 EV, 1 → +1 EV (igual que antes ×0,5..×2).
    /// </summary>
    public class DFBrightness : MonoBehaviour
    {
        static DFBrightness instance;
        ColorAdjustments adj, cctvAdj;
        IndirectLightingController ind, cctvInd;
        VolumeProfile profile, cctvProfile;
        float last = float.NaN;
        /// <summary>EV extra que pide una escena encima de NightEV (p. ej. la noche 3 oscurece más el archivo); 0 = nada.</summary>
        public static float ExtraEV;
        /// <summary>0..1: sin el fusible de la luz, todo el edificio a oscuras (OfficeDark). Anula la luz horneada; los pilotos, el
        /// monitor y las luces en tiempo real conservan su brillo.</summary>
        public static float Blackout;
        /// <summary>Lo que queda de la luz horneada a oscuras: en la oficina, casi nada; en las cámaras, lo justo para intuir la sala.</summary>
        const float BlackoutOffice = 0.012f, BlackoutCctv = 0.13f;

        // Noche más oscura (pedido el 02-12-2026: todo más oscuro, parecido al archivo de la noche 3). Se aplica en la
        // oficina y en el paseo. El brillo del menú sigue siendo relativo a esto: 0,5 deja justo este valor.
        /// <summary>EV de base de la noche (oficina y paseo).</summary>
        public const float NightEV = -1.0f;
        /// <summary>Luz indirecta (rebote, ambiente y reflejos) de la noche: menos relleno, sombras más hondas.</summary>
        public const float NightIndirect = 0.45f;
        /// <summary>Las cámaras de seguridad se oscurecen menos, para que se siga leyendo lo que enseñan.</summary>
        public const float CctvEV = -0.3f;

        static bool NightScene
        {
            get
            {
                string n = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                return n == Flow.NightScene || n == Flow.WalkScene || n == Flow.CellarScene;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (instance != null) return;
            var go = new GameObject("DF_Brillo");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<DFBrightness>();
        }

        void Awake()
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "DF_Brillo";
            adj = profile.Add<ColorAdjustments>(false);
            adj.postExposure.overrideState = true;
            ind = AddIndirect(profile);
            var v = gameObject.AddComponent<Volume>();
            v.isGlobal = true;
            v.priority = 1000f;
            v.sharedProfile = profile;
            // Las cámaras de seguridad: un volumen propio en su capa (solo lo ven ellas) con prioridad mayor.
            cctvProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            cctvProfile.name = "DF_Brillo_CCTV";
            cctvAdj = cctvProfile.Add<ColorAdjustments>(false);
            cctvAdj.postExposure.overrideState = true;
            cctvInd = AddIndirect(cctvProfile);
            var cg = new GameObject("DF_Brillo_CCTV") { layer = DFRender.CctvVolumeLayer };
            cg.transform.SetParent(transform, false);
            var cv = cg.AddComponent<Volume>();
            cv.isGlobal = true;
            cv.priority = 1001f;
            cv.sharedProfile = cctvProfile;
            Apply();
        }

        static IndirectLightingController AddIndirect(VolumeProfile p)
        {
            var c = p.Add<IndirectLightingController>(false);
            c.indirectDiffuseLightingMultiplier.overrideState = true;
            c.reflectionLightingMultiplier.overrideState = true;
            return c;
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            float f = GameSettings.BrightnessFactor;
            bool night = NightScene;
            float key = f + ExtraEV * 10f + Blackout * 100f + (night ? 1000f : 0f);
            if (Mathf.Approximately(key, last)) return;
            last = key;
            float user = Mathf.Log(Mathf.Max(0.05f, f), 2f);
            adj.postExposure.value = user + (night ? NightEV : 0f) + ExtraEV;
            float inside = Mathf.Lerp(night ? NightIndirect : 1f, BlackoutOffice, Blackout), feed = Mathf.Lerp(1f, BlackoutCctv, Blackout);
            ind.indirectDiffuseLightingMultiplier.value = inside;
            ind.reflectionLightingMultiplier.value = inside;
            cctvAdj.postExposure.value = user + (night ? CctvEV : 0f) + ExtraEV;
            cctvInd.indirectDiffuseLightingMultiplier.value = feed;
            cctvInd.reflectionLightingMultiplier.value = feed;
        }

        void OnDestroy()
        {
            if (cctvProfile != null) Destroy(cctvProfile);
            if (profile != null) Destroy(profile);
            if (instance == this) instance = null;
        }
    }
}

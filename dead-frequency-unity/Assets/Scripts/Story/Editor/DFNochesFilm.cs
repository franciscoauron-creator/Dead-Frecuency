// Planos de los vídeos entre noches que se graban en la propia escena del juego, para que sean el mapa y los personajes actuales.
// Unity -batchmode -quit -projectPath . -executeMethod DFNochesFilm.Grabar -dffilm <carpeta> -dfplano kila|puerta [-dfcuadros 145-300 | 150,200]
// No guarda la escena. kila = noche 2, fotogramas 145-300 (segundos 6 a 12,5) · puerta = noche 5, fotogramas 1-120 (segundos 0 a 5).
using System.IO;
using System.Linq;
using System.Reflection;
using DeadFrequency;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFNochesFilm
{
    public static void Grabar()
    {
        var a = System.Environment.GetCommandLineArgs();
        string Arg(string n, string d) { int i = System.Array.IndexOf(a, n); return i >= 0 ? a[i + 1] : d; }
        float Num(string n, float d) => float.Parse(Arg(n, d.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        string dir = Arg("-dffilm", "Pruebas_historia/noches"); Directory.CreateDirectory(dir);
        bool kila = Arg("-dfplano", "kila") == "kila"; int ini = kila ? 145 : 1, fin = kila ? 300 : 120;
        string q = Arg("-dfcuadros", ini + "-" + fin); bool seguido = q.Contains("-");
        var quiere = seguido ? Enumerable.Range(int.Parse(q.Split('-')[0]), int.Parse(q.Split('-')[1]) - int.Parse(q.Split('-')[0]) + 1).ToArray() : q.Split(',').Select(int.Parse).ToArray();

        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var jug = GameObject.Find("Jugador"); if (jug != null) jug.SetActive(false);
        var go = new GameObject("FilmCam"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        cam.fieldOfView = 2f * Mathf.Atan(20.25f / 2f / (kila ? 28f : 26f)) * Mathf.Rad2Deg; DFRender.SetupPlayerCamera(cam);
        // linterna de Mikel
        var lg = new GameObject("film_linterna"); lg.transform.SetParent(go.transform, false); lg.transform.localPosition = new Vector3(0.18f, -0.22f, 0.05f);
        var li = DFLight.Add(lg, LightType.Spot, Num("-dfluz", kila ? 2.5f : 2.0f)); li.color = new Color(1f, 0.88f, 0.70f); li.range = 18f; li.spotAngle = kila ? 54f : 74f; li.innerSpotAngle = kila ? 12f : 14f; float liI = li.intensity;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; cam.aspect = 1280f / 720f;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        // ---- Kila: el escondite inglés. Se acerca cuando falla la luz y se queda quieto cuando vuelve. Anda con la misma marcha que en el juego.
        Transform k = null; Marcha marcha = null; MethodInfo go_ = null, aplica = null; Light[] cerca = new Light[0]; float[] cercaI = new float[0];
        const BindingFlags P = BindingFlags.NonPublic | BindingFlags.Instance;
        Vector3 k0 = new Vector3(-8.6f, 0f, 7.0f), k1 = new Vector3(-8.5f, 0f, 9.1f), k2 = new Vector3(-8.65f, 0f, 11.0f);
        if (kila)
        {
            k = new GameObject("film_mascota").transform; k.SetPositionAndRotation(k0, Quaternion.identity);
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Characters/mascota.fbx"), k, false).name = "mascota";
            marcha = k.gameObject.AddComponent<Marcha>(); var T = typeof(Marcha); T.GetMethod("Init", P).Invoke(marcha, null);
            go_ = T.GetMethod("Go", P); aplica = T.GetMethod("Apply", P);
            cerca = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l != li && Vector3.Distance(l.transform.position, k1) < 9f).ToArray(); cercaI = cerca.Select(l => l.intensity).ToArray();
        }
        // ---- la puerta: tiembla en el marco con cada golpe, pero no abre
        var puerta = kila ? null : GameObject.Find("PuertaCine_sl_terciopelo").transform.parent; Vector3 p0 = kila ? Vector3.zero : puerta.position; Quaternion r0 = kila ? Quaternion.identity : puerta.rotation;
        float[] golpes = { 0.7f, 2.2f, 2.8f, 3.5f }; float[] fuerza = { 0.6f, 0.9f, 0.9f, 1.25f };
        object llega = null; if (kila) llega = System.Enum.Parse(typeof(Marcha).GetNestedType("State", BindingFlags.NonPublic), "Llega");

        int hechos = 0;
        for (int n = ini; n <= quiere.Max(); n++)      // siempre desde el principio: la marcha se acumula
        {
            float t = (n - ini) / 24f; Vector3 pos, mira; float luz;
            Vector3 pulso = new Vector3(Mathf.Sin(t * 1.1f), Mathf.Sin(t * 1.4f + 1f), Mathf.Sin(t * 0.8f)) * 0.005f;
            if (kila)
            {
                if (n == ini + 45) { k.position = k1; go_.Invoke(marcha, new object[] { llega, k0, k1, 0f, 1f }); }
                if (n == ini + 106) { k.position = k2; go_.Invoke(marcha, new object[] { llega, k1, k2, 0f, 1f }); }
                if (n > ini + 45) { if (marcha.enabled && !Quieto(marcha)) aplica.Invoke(marcha, new object[] { 1f / 24f }); }
                float Falla(float t0, float t1) => Mathf.Clamp01(Mathf.Min((t - t0) / 0.10f, (t1 - t) / 0.06f));
                float ap = Mathf.Max(Falla(1.70f, 3.05f), Falla(4.25f, 5.55f)); luz = Mathf.Lerp(1f, 0.05f + 0.06f * Mathf.PerlinNoise(t * 16f, 2.2f), ap);
                for (int i = 0; i < cerca.Length; i++) cerca[i].intensity = cercaI[i] * Mathf.Lerp(1f, 0.10f, ap);
                pos = new Vector3(-8.60f, 1.52f, 14.3f - 0.10f * t) + pulso; mira = new Vector3(-8.58f, 1.12f, 8f);
            }
            else
            {
                float e = 0f, ti = 0f;
                for (int i = 0; i < golpes.Length; i++) { float d = t - golpes[i]; if (d > -0.16f && d < 0f) e = Mathf.Max(e, fuerza[i] * Suave((d + 0.16f) / 0.16f)); else if (d >= 0f) { e = Mathf.Max(e, fuerza[i] * Mathf.Exp(-d * 7f)); ti += fuerza[i] * Mathf.Exp(-d * 9f) * Mathf.Sin(d * 75f); } }
                puerta.SetPositionAndRotation(p0 + new Vector3(-0.004f * Mathf.Abs(ti), 0f, 0.002f * ti), r0 * Quaternion.Euler(0f, 0.18f * ti, 0f));
                pos = new Vector3(-19.14f + 2.05f - 0.22f * e, 1.56f - 0.02f * e, 19.80f) + pulso + new Vector3(0f, 0.008f, 0.006f) * ti; mira = new Vector3(-19.14f, 1.34f, 19.77f); luz = 1f;
            }
            if (!quiere.Contains(n)) continue;
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(mira - pos) * Quaternion.Euler(0f, 0f, kila ? 0f : 0.6f * Mathf.Sin(t * 1.7f)));
            lg.transform.localRotation = Quaternion.Euler(-4f + 0.8f * Mathf.Sin(t * 1.9f), -1.5f + 0.9f * Mathf.Sin(t * 1.3f + 1f), 0f); li.intensity = liI * luz;
            int pases = hechos == 0 || !seguido ? 14 : 3; for (int f = 0; f < pases; f++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes($"{dir}/c_{n:0000}.png", tex.EncodeToPNG()); hechos++;
        }
        RenderTexture.active = null; Debug.Log($"[DF] Noches: {hechos} fotogramas en {dir}");
    }

    static bool Quieto(Marcha m) => typeof(Marcha).GetField("state", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(m).ToString() == "Quieto";
    static float Suave(float x) => x * x * (3f - 2f * x);
}

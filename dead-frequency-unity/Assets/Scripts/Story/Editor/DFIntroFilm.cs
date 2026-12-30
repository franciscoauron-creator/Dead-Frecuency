// Plano J de la intro (entrada al vestíbulo), grabado en la propia escena del juego para que sea el mapa actual.
// Unity -batchmode -quit -projectPath . -executeMethod DFIntroFilm.Grabar -dffilm <carpeta> [-dfcuadros 1873-2160 | 1880,1950] [-dfev 0.9]
// La exposición y la luz indirecta son las del juego (DFBrightness) con el ExtraEV de la llegada, y las luces de película se van apagando antes del final: el
// último fotograma tiene la luz con la que se empieza a andar. Si cambia el ExtraEV de LlegadaOficina.cs, hay que volver a grabar.
// No guarda la escena. Los fotogramas siguen la numeración de la película: J empieza en el 1873 (segundo 78).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DeadFrequency;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFIntroFilm
{
    const int Ini = 1873;
    const float DoorX = -19.14f, Cz = 19.77f;

    public static void Grabar()
    {
        var a = System.Environment.GetCommandLineArgs();
        string Arg(string n, string d) { int i = System.Array.IndexOf(a, n); return i >= 0 ? a[i + 1] : d; }
        string dir = Arg("-dffilm", "Pruebas_historia/film"); Directory.CreateDirectory(dir);
        string q = Arg("-dfcuadros", "1873-2160");
        var cuadros = q.Contains("-") ? Enumerable.Range(int.Parse(q.Split('-')[0]), int.Parse(q.Split('-')[1]) - int.Parse(q.Split('-')[0]) + 1).ToList() : q.Split(',').Select(int.Parse).ToList();

        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var jug = GameObject.Find("Jugador"); if (jug != null) jug.SetActive(false);
        var (h1, h2) = Hojas();
        // La puerta del juego está pegada a la pared: fuera la pared del hueco y lo que quede detrás (la cámara nunca la mira por dentro).
        foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude))
        {
            var b = r.bounds; if (r.transform.IsChildOf(h1) || r.transform.IsChildOf(h2) || r.name.StartsWith("PuertaCine")) continue;
            if (b.min.z < Cz + 1.1f && b.max.z > Cz - 1.1f && b.max.y > 0.3f && b.min.y < 2.4f && b.size.x < 1f && b.max.x < DoorX + 0.12f && b.max.x > DoorX - 3f)
            { Debug.Log($"[DF] Film: fuera {r.name} {b.min} {b.max}"); r.enabled = false; }
        }
        var negro = new Material(Shader.Find("HDRP/Unlit")); negro.SetColor("_UnlitColor", new Color(0.004f, 0.004f, 0.006f));
        foreach (var (c, s) in new[] { (new Vector3(DoorX - 0.1f, 2f, Cz + 3.36f), new Vector3(0.1f, 6f, 4f)), (new Vector3(DoorX - 0.1f, 2f, Cz - 3.36f), new Vector3(0.1f, 6f, 4f)), (new Vector3(DoorX - 0.1f, 4.75f, Cz), new Vector3(0.1f, 4f, 3f)) })
        { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = "film_negro"; g.transform.position = c; g.transform.localScale = s; g.GetComponent<Renderer>().sharedMaterial = negro; }

        var go = new GameObject("FilmCam"); var cam = go.AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
        cam.fieldOfView = 2f * Mathf.Atan(20.25f / 2f / 24f) * Mathf.Rad2Deg;   // 24 mm sobre 36 × 20,25, como el resto de la película
        DFRender.SetupPlayerCamera(cam);
        float ev = float.Parse(Arg("-dfev", LlegadaOficina.EntradaEV.ToString(System.Globalization.CultureInfo.InvariantCulture)), System.Globalization.CultureInfo.InvariantCulture);
        var vol = new GameObject("film_brillo").AddComponent<UnityEngine.Rendering.Volume>(); vol.isGlobal = true; vol.priority = 1000f; var perfil = ScriptableObject.CreateInstance<UnityEngine.Rendering.VolumeProfile>(); vol.sharedProfile = perfil;
        var aj = perfil.Add<UnityEngine.Rendering.HighDefinition.ColorAdjustments>(false); aj.postExposure.overrideState = true; aj.postExposure.value = DFBrightness.NightEV + ev;
        var indi = perfil.Add<UnityEngine.Rendering.HighDefinition.IndirectLightingController>(false); indi.indirectDiffuseLightingMultiplier.overrideState = indi.reflectionLightingMultiplier.overrideState = true;
        indi.indirectDiffuseLightingMultiplier.value = indi.reflectionLightingMultiplier.value = DFBrightness.NightIndirect;
        Light Luz(string n, Vector3 p, float i, Color c, float rango, Transform padre = null)
        { var g = new GameObject(n); if (padre != null) g.transform.SetParent(padre, false); g.transform.localPosition = p; var l = DFLight.Add(g, LightType.Point, i); l.color = c; l.range = rango; return l; }
        var calle = Luz("film_calle", new Vector3(DoorX - 1.5f, 2.9f, Cz), 0.7f, new Color(1f, 0.62f, 0.55f), 6f);
        var ojos = Luz("film_ojos", new Vector3(0.35f, 0.45f, -0.2f), 1.6f, new Color(1f, 0.93f, 0.84f), 16f, go.transform);
        var letrero = Luz("film_letrero", new Vector3(-13.14f, 3.2f, 15.2f), 0.9f, new Color(1f, 0.78f, 0.5f), 6f); float calleI = calle.intensity, ojosI = ojos.intensity, letreroI = letrero.intensity;
        var globo = GameObject.Find("vestibulo_parpadeo"); var gl = globo != null ? globo.GetComponentInChildren<Light>() : null; float gi = gl != null ? gl.intensity : 0f;
        var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); cam.targetTexture = rt; cam.aspect = 1280f / 720f;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);

        (float, Vector3)[] pos = { (0f, new Vector3(-20.75f, 1.62f, Cz)), (1.6f, new Vector3(-20.55f, 1.62f, Cz)), (4.0f, new Vector3(-18.1f, 1.62f, Cz + 0.25f)), (7.5f, new Vector3(-13.9f, 1.62f, Cz + 0.75f)), (12f, new Vector3(-13.3f, 1.62f, Cz + 0.65f)) };
        (float, Vector3)[] mira = { (0f, new Vector3(-15f, 1.6f, Cz)), (4.5f, new Vector3(-9f, 1.55f, Cz)), (6f, new Vector3(-9f, 1.6f, Cz - 1.5f)), (9.5f, new Vector3(-13.14f, 1.75f, 13.27f)), (12f, new Vector3(-13.14f, 1.75f, 13.27f)) };
        bool seguido = q.Contains("-"); int hechos = 0;
        foreach (int n in cuadros)
        {
            float t = (n - Ini) / 24f, ab = Suave(Mathf.Clamp01((t - 0.5f) / 2.4f)) * 84f;
            h1.localRotation = Quaternion.Euler(0f, ab, 0f); h2.localRotation = Quaternion.Euler(0f, -ab, 0f);
            float anda = Mathf.Clamp01(Mathf.Min((t - 1.6f) * 2f, (7f - t) * 2f)), s = Mathf.Sin(t * 5.4f);
            Vector3 p = Curva(pos, t) + new Vector3(0f, 0.009f * Mathf.Abs(s), 0.006f * s) * anda + new Vector3(Mathf.Sin(t * 1.1f), Mathf.Sin(t * 1.4f + 1f), Mathf.Sin(t * 0.8f)) * 0.004f;
            go.transform.SetPositionAndRotation(p, Quaternion.LookRotation(Curva(mira, t) - p));
            float queda = 1f - Suave(Mathf.Clamp01((t - 6.5f) / 5f)); letrero.intensity = letreroI * queda;   // al final, la luz del juego y nada más
            ojos.intensity = queda * ojosI * Mathf.Lerp(0.08f, 1f, Suave(Mathf.Clamp01((t - 1.6f) / 2.2f)));   // de cerca quemaba la puerta
            calle.intensity = calleI * (1f - Suave(Mathf.Clamp01((t - 2.5f) / 3f)));   // la farola se queda fuera
            if (gl != null) gl.intensity = gi * (0.75f + 0.25f * Mathf.PerlinNoise(t * 3f, 0.3f)) * (Mathf.PerlinNoise(t * 9f, 7.7f) > 0.68f ? 0.35f : 1f);   // el globo que falla
            int pases = hechos == 0 || !seguido ? 12 : 3; for (int f = 0; f < pases; f++) cam.Render();
            RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            File.WriteAllBytes($"{dir}/c_{n:0000}.png", tex.EncodeToPNG()); hechos++;
        }
        RenderTexture.active = null; Debug.Log($"[DF] Film: {hechos} fotogramas en {dir}");
    }

    static float Suave(float x) => x * x * (3f - 2f * x);

    /// <summary>Curva suave que pasa por los puntos sin pararse en ellos (Hermite con tangentes de Catmull-Rom).</summary>
    static Vector3 Curva((float t, Vector3 v)[] k, float t)
    {
        if (t <= k[0].t) return k[0].v; int i = 0; while (i < k.Length - 1 && t > k[i + 1].t) i++;
        if (i >= k.Length - 1) return k[k.Length - 1].v;
        Vector3 Tan(int j) => j <= 0 || j >= k.Length - 1 ? Vector3.zero : (k[j + 1].v - k[j - 1].v) / (k[j + 1].t - k[j - 1].t);
        float h = k[i + 1].t - k[i].t, u = (t - k[i].t) / h, u2 = u * u, u3 = u2 * u;
        return (2 * u3 - 3 * u2 + 1) * k[i].v + (u3 - 2 * u2 + u) * h * Tan(i) + (-2 * u3 + 3 * u2) * k[i + 1].v + (u3 - u2) * h * Tan(i + 1);
    }

    /// <summary>Parte la puerta de cine en dos hojas con bisagra; por fuera, la misma puerta reflejada.</summary>
    static (Transform, Transform) Hojas()
    {
        var raiz = GameObject.Find("PuertaCine_sl_terciopelo").transform.parent; float ancho = 0f;
        var mfs = raiz.GetComponentsInChildren<MeshFilter>().Where(m => !m.name.EndsWith("pe_madera")).ToList();
        foreach (var m in mfs) if (m.name.EndsWith("terciopelo")) ancho = m.sharedMesh.bounds.extents.x;
        var hs = new Transform[2];
        for (int k = 0; k < 2; k++)
        {
            float s = k == 0 ? -1f : 1f; var h = new GameObject("film_hoja" + k).transform; h.SetParent(raiz, false); h.localPosition = new Vector3(s * ancho, 0f, 0f); hs[k] = h;
            foreach (var m in mfs)
            {
                var o = m.sharedMesh; var v = o.vertices; var tr = o.triangles; var tri = new List<int>(); var barra = new List<int>();   // la barra de empuje solo está por dentro
                for (int i = 0; i < tr.Length; i += 3) { float x = (v[tr[i]].x + v[tr[i + 1]].x + v[tr[i + 2]].x) / 3f; if (x * s > 0f) (Mathf.Max(v[tr[i]].z, v[tr[i + 1]].z, v[tr[i + 2]].z) > 0.066f ? barra : tri).AddRange(new[] { tr[i], tr[i + 1], tr[i + 2] }); }
                foreach (float cara in new[] { 1f, -1f })
                {
                    var c = Object.Instantiate(o); c.triangles = (cara > 0f ? tri.Concat(barra) : tri).ToArray(); c.vertices = v.Select(p => p - new Vector3(s * ancho, 0f, 0f)).ToArray(); c.RecalculateBounds();
                    var g = new GameObject(m.name); g.transform.SetParent(h, false); g.transform.localScale = new Vector3(1f, 1f, cara); g.AddComponent<MeshFilter>().sharedMesh = c; g.AddComponent<MeshRenderer>().sharedMaterial = m.GetComponent<Renderer>().sharedMaterial;
                }
            }
            // por fuera: tirador vertical y, en la hoja de la derecha, la cerradura del plano de la llave
            var laton = mfs.First(m => m.name.EndsWith("pe_laton")).GetComponent<Renderer>().sharedMaterial;
            void Pieza(PrimitiveType t, Vector3 p, Vector3 e, Quaternion q) { var g = GameObject.CreatePrimitive(t); g.name = "film_laton"; g.transform.SetParent(h, false); g.transform.localPosition = p - new Vector3(s * ancho, 0f, 0f); g.transform.localRotation = q; g.transform.localScale = e; g.GetComponent<Renderer>().sharedMaterial = laton; }
            Pieza(PrimitiveType.Cylinder, new Vector3(s * 0.24f, 1.1f, -0.1f), new Vector3(0.026f, 0.25f, 0.026f), Quaternion.identity);
            foreach (float y in new[] { 0.9f, 1.3f }) Pieza(PrimitiveType.Cylinder, new Vector3(s * 0.24f, y, -0.07f), new Vector3(0.018f, 0.03f, 0.018f), Quaternion.Euler(90f, 0f, 0f));
            if (raiz.TransformPoint(new Vector3(s, 0f, 0f)).z < Cz) Pieza(PrimitiveType.Cube, new Vector3(s * 0.075f, 1.08f, -0.052f), new Vector3(0.07f, 0.22f, 0.02f), Quaternion.identity);
        }
        foreach (var m in mfs) m.GetComponent<Renderer>().enabled = false;
        return (hs[0], hs[1]);
    }
}

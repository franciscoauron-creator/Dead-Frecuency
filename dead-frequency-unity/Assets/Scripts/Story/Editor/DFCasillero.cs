using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>El casillero de la recepción traía un lateral de 3 m, fuera de su sitio, que atravesaba el techo y tapaba la última «O» del letrero (02-01-2027).
/// Crea la malla corregida; las escenas Paseo y Noche apuntan a ella. Unity -batchmode -quit -executeMethod DFCasillero.Crear</summary>
public static class DFCasillero
{
    const string Ruta = "Assets/Station/casillero_recepcion.asset";

    public static void Crear()
    {
        var o = AssetDatabase.LoadAllAssetsAtPath("Assets/Station/estacion.fbx").OfType<Mesh>().First(x => x.name == "v2_pigeonholes");
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var t = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include).First(x => x.name == "v2_pigeonholes").transform;
        var m = Object.Instantiate(o); m.name = "casillero_recepcion"; int n = 0;
        m.vertices = o.vertices.Select(p =>
        {
            var w = t.TransformPoint(p); if (w.x > -14.6f) return p;
            n++; w.x += 0.19f; if (w.y > 2.9f) w.y = 2.9f; return t.InverseTransformPoint(w);
        }).ToArray();
        m.RecalculateBounds(); AssetDatabase.CreateAsset(m, Ruta); AssetDatabase.SaveAssets();
        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(o, out string ga, out long ia); AssetDatabase.TryGetGUIDAndLocalFileIdentifier(m, out string gn, out long idn);
        Debug.Log($"[CASILLERO] vertices {n} viejo {ia} {ga} nuevo {idn} {gn}");
    }
}

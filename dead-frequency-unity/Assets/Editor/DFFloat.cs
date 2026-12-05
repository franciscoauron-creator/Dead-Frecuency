using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Busca piezas sueltas en el aire en la escena del paseo: objetos cuya caja no toca ningún otro colisionador
/// (ni suelo, ni pared, ni mueble). Escribe Capturas/flotantes.txt.
///   Unity -batchmode -quit -projectPath . -executeMethod DFFloat.Run
/// </summary>
public static class DFFloat
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        Physics.SyncTransforms();
        var station = GameObject.Find("Estacion");
        var rows = new List<string>();
        foreach (var r in station.GetComponentsInChildren<MeshRenderer>(false))
        {
            if (!r.enabled) continue;
            var own = r.GetComponent<Collider>();
            var b = r.bounds;
            if (b.size.magnitude > 8f) continue;
            var ext = b.extents + Vector3.one * 0.03f;
            var hits = Physics.OverlapBox(b.center, ext, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)
                .Where(c => c != own && !c.transform.IsChildOf(r.transform)).ToArray();
            if (hits.Length > 0) continue;
            float below = Physics.Raycast(new Vector3(b.center.x, b.min.y - 0.01f, b.center.z), Vector3.down, out var h, 20f) ? h.distance : -1f;
            rows.Add($"{Path(r.transform)}\tcentro={b.center:F2}\ttam={b.size:F2}\taltura_sobre_algo={below:F2}");
        }
        Directory.CreateDirectory("Capturas");
        File.WriteAllLines("Capturas/flotantes.txt", rows);
        Debug.Log($"[DF] flotantes: {rows.Count} (Capturas/flotantes.txt)");
    }

    static string Path(Transform t)
    {
        var s = t.name;
        while (t.parent != null && t.parent.name != "Estacion") { t = t.parent; s = t.name + "/" + s; }
        return s;
    }
}

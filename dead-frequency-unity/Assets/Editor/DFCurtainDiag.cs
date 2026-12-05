using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Medidas del telón del archivo (pivotes Curtain_archivo_*) para ajustar su apertura. Capturas/telon.txt</summary>
public static class DFCurtainDiag
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Noche.unity");
        var lines = new System.Collections.Generic.List<string>();
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => t.name.StartsWith("Curtain_") || t.name.StartsWith("Anchor_archivo")))
        {
            var rs = t.GetComponentsInChildren<Renderer>(true);
            Bounds b = rs.Length > 0 ? rs[0].bounds : new Bounds(t.position, Vector3.zero);
            foreach (var r in rs) b.Encapsulate(r.bounds);
            lines.Add($"{t.name} pos={t.position:F2} rot={t.rotation.eulerAngles:F0} lscale={t.localScale:F2} right={t.right:F2} hijos={rs.Length} bounds min={b.min:F2} max={b.max:F2}");
        }
        Directory.CreateDirectory("Capturas");
        File.WriteAllLines("Capturas/telon.txt", lines);
    }
}

using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Limpieza: lista los archivos de Assets que el juego no usa (ni las escenas del build ni Resources dependen
/// de ellos), sin contar scripts ni editor. Escribe dfunused.txt (ruta y tamaño) para revisarlo antes de borrar nada.</summary>
public static class DFCleanup
{
    public static void ListUnused()
    {
        var roots = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToList();
        roots.AddRange(AssetDatabase.GetAllAssetPaths().Where(p => p.Contains("/Resources/") && !AssetDatabase.IsValidFolder(p)));
        // Lo que cargan las herramientas de montaje por ruta (materiales DF, FBX de la estación...) ya está en las escenas.
        var used = new System.Collections.Generic.HashSet<string>(AssetDatabase.GetDependencies(roots.ToArray(), true));
        var sb = new StringBuilder();
        long total = 0;
        foreach (var p in AssetDatabase.GetAllAssetPaths().Where(p => p.StartsWith("Assets/") && !AssetDatabase.IsValidFolder(p)).OrderBy(p => p))
        {
            if (used.Contains(p)) continue;
            string ext = Path.GetExtension(p).ToLowerInvariant();
            if (ext == ".cs" || ext == ".asmdef" || ext == ".shader" || ext == ".hlsl" || ext == ".cginc" || p.Contains("/Editor/")) continue;
            if (p.StartsWith("Assets/Settings/") || p.StartsWith("Assets/HDRPDefaultResources/")) continue;   // configuración del proyecto
            long len = File.Exists(p) ? new FileInfo(p).Length : 0;
            total += len;
            sb.AppendLine($"{len / 1024,10} KB  {p}");
        }
        sb.Insert(0, $"TOTAL sin usar: {total / (1024 * 1024)} MB\n");
        File.WriteAllText("dfunused.txt", sb.ToString());
        Debug.Log("[DF] Limpieza: " + (total / (1024 * 1024)) + " MB sin usar → dfunused.txt");
    }
}

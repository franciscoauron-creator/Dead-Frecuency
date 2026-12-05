using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// HDRP (ModelPostprocessor, orden 0) añade HDAdditionalLightData a las luces de los FBX y las deja con su intensidad
/// por defecto (600 lm), perdiendo la de Blender. Aquí se apuntan los valores del FBX antes (orden −100) y se
/// restauran después (orden +100), para que DeadFrequencyBuild/DeadFrequencyLook sigan partiendo de los de Blender.
/// </summary>
class DFLightImportRecord : AssetPostprocessor
{
    internal struct Saved { public float intensity, range, spot, inner; public Color color; public LightType type; public Vector2 area; }
    internal static readonly Dictionary<string, Saved> Lights = new Dictionary<string, Saved>();

    public override int GetPostprocessOrder() => -100;
    public override uint GetVersion() => 1;

    internal static string Key(string asset, Transform t)
    {
        var s = t.name;
        for (var p = t.parent; p != null; p = p.parent) s = p.name + "/" + s;
        return asset + "|" + s;
    }

    void OnPostprocessModel(GameObject go)
    {
        foreach (var l in go.GetComponentsInChildren<Light>(true))
            Lights[Key(assetPath, l.transform)] = new Saved
            {
                intensity = l.intensity, range = l.range, spot = l.spotAngle, inner = l.innerSpotAngle,
                color = l.color, type = l.type, area = l.areaSize,
            };
    }
}

class DFLightImportRestore : AssetPostprocessor
{
    public override int GetPostprocessOrder() => 100;
    public override uint GetVersion() => 1;

    void OnPostprocessModel(GameObject go)
    {
        int n = 0;
        foreach (var l in go.GetComponentsInChildren<Light>(true))
        {
            var key = DFLightImportRecord.Key(assetPath, l.transform);
            if (!DFLightImportRecord.Lights.TryGetValue(key, out var s)) continue;
            l.type = s.type;
            l.intensity = s.intensity;
            l.range = s.range;
            l.spotAngle = s.spot;
            l.innerSpotAngle = s.inner;
            l.color = s.color;
            l.areaSize = s.area;
            DFLightImportRecord.Lights.Remove(key);
            n++;
        }
        if (n > 0) Debug.Log($"[DF] {assetPath}: {n} luces con la intensidad de Blender (tras el ModelPostprocessor de HDRP)");
    }
}

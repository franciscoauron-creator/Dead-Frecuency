using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>
/// Icono propio del ejecutable y sin el splash de Unity (02-12-2026).
///   Unity -batchmode -quit -projectPath . -executeMethod DFBranding.Apply
/// Usa Assets/Art/Icono/icono_*.png (16..256, del logo de Arte/nuevo). No cambia productName ni companyName: en Windows
/// las PlayerPrefs (la partida guardada de fran) van ligadas a esos nombres y cambiarlos la dejaría inaccesible.
/// </summary>
public static class DFBranding
{
    const string Dir = "Assets/Art/Icono/";

    public static void Apply()
    {
        AssetDatabase.Refresh();
        foreach (var f in System.IO.Directory.GetFiles(Dir, "*.png"))
        {
            var imp = (TextureImporter)AssetImporter.GetAtPath(f.Replace('\\', '/'));
            if (imp == null) continue;
            imp.textureType = TextureImporterType.Default;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.isReadable = true;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();
        }
        Texture2D Load(int s) => AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "icono_" + s + ".png");
        var big = Load(256);
        // Icono por defecto (el que usan todas las plataformas si no hay uno propio).
        PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { big }, IconKind.Any);
        // Standalone: cada hueco con el tamaño más cercano disponible.
        int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any);
        int[] have = { 16, 24, 32, 48, 64, 128, 256 };
        var icons = sizes.Select(s => Load(have.OrderBy(h => Mathf.Abs(h - s)).First())).ToArray();
        PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Any);
        // Sin el splash de Unity (la licencia actual lo permite en Unity 6).
        PlayerSettings.SplashScreen.show = false;
        PlayerSettings.SplashScreen.showUnityLogo = false;
        AssetDatabase.SaveAssets();
        Debug.Log($"[DF] Icono: {icons.Length} tamaños de Standalone ({string.Join(",", sizes)}); splash={PlayerSettings.SplashScreen.show}, logo de Unity={PlayerSettings.SplashScreen.showUnityLogo}");
    }
}

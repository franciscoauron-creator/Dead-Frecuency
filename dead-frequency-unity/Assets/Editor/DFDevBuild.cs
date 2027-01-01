// Versión de DESARROLLO para buscar tirones (05-12-2026): igual que DeadFrequencyBuild.BuildWindows pero con
// BuildOptions.Development y en Build/WindowsDev (no pisa el ejecutable normal). La usa DFGpuProbe (-dfgpuprobe).
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class DFDevBuild
{
    public static void BuildWindowsDev()
    {
        var f = typeof(DeadFrequencyBuild).GetField("AllScenes", BindingFlags.NonPublic | BindingFlags.Static);
        var scenes = ((string[])f.GetValue(null)).Where(File.Exists).ToArray();
        PlayerSettings.enableFrameTimingStats = true;
        var opts = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = "Build/WindowsDev/DeadFrequencyUnity.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.Development,
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("[DF] Build dev: " + report.summary.result + " " + report.summary.totalSize / (1024 * 1024) + " MB → " + opts.locationPathName);
    }
}

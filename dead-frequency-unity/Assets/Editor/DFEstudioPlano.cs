// Plano del Estudio A para la noche 8 (31-12-2026): piezas de la sala, por dónde cabe el jugador y puertas. Solo lee la escena.
// Salida: Capturas/estudio_plano.txt. Uso: u.ps1 -Methods DFEstudioPlano.Run
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DFEstudioPlano
{
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Paseo.unity");
        var player = GameObject.Find("Jugador"); if (player != null) player.SetActive(false);
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        var box = new Bounds(); box.SetMinMax(new Vector3(-9f, -0.5f, 18f), new Vector3(8f, 6f, 35f));
        for (float z = 34f; z >= 18f; z -= 0.25f)
        {
            sb.Append(z.ToString("00.00") + " ");
            for (float x = -9f; x <= 8f; x += 0.25f)
            {
                var hits = Physics.RaycastAll(new Vector3(x, 2.0f, z), Vector3.down, 3f);
                float fy = hits.Length > 0 ? hits.Min(h => h.point.y) : 9f;
                var b = new Vector3(x, 0.32f, z);
                sb.Append(fy > 0.3f ? ' ' : Physics.CheckCapsule(b, b + Vector3.up * 1.05f, 0.22f, ~0, QueryTriggerInteraction.Ignore) ? '#' : '.');
            }
            sb.AppendLine();
        }
        foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(t => box.Contains(t.position) || (t.GetComponent<Renderer>() != null && box.Contains(t.GetComponent<Renderer>().bounds.center))).OrderBy(t => t.name))
        {
            var r = t.GetComponent<Renderer>(); var l = t.GetComponent<Light>();
            sb.AppendLine($"{t.name} < {(t.parent ? t.parent.name : "")} | p {t.position:F2} f {t.forward:F1}" + (r != null ? $" | c {r.bounds.center:F2} s {r.bounds.size:F2}" : "") + (t.GetComponent<Collider>() != null ? " col" : "") + (l != null ? $" luz {l.type} {l.intensity:F1} on={l.enabled}" : "") + (t.gameObject.activeInHierarchy ? "" : " OFF"));
        }
        File.WriteAllText("Capturas/estudio_plano.txt", sb.ToString());
        Debug.Log("[DF] plano del estudio escrito");
    }
}

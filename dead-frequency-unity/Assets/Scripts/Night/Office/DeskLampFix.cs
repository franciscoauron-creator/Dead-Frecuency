// La lámpara de la oficina: de pie y vieja (31-12-2026, fran: conservar la de la mesa, pero «más vieja» y «de pata»). Se esconde el flexo
// de la mesa y en su lugar se pone la de herramientas/lampara_pie.py, con el pie en el suelo; el foco (lamp_spot) y su rebote se
// mueven a la bombilla nueva y siguen alumbrando el mismo sitio de la mesa.
// Va en tiempo de ejecución para no reexportar la estación de Blender ni rehacer el horneado (el flexo no se hornea).
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadFrequency
{
    public static class DeskLampFix
    {
        const float Reach = 1.2f;   // radio alrededor de la pinza en el que se buscan las piezas del flexo

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Apply();
        }

        static void OnSceneLoaded(Scene s, LoadSceneMode m) => Apply();

        const string RootName = "lampara_de_pie";
        static readonly Vector3 Foot = new Vector3(0.36f, -0.75f, 0.02f);         // del pie del flexo al pie de la nueva
        static readonly Vector3 BulbAt = new Vector3(-0.345f, 1.339f, 0f);        // bombilla en el modelo (lo escribe lampara_pie.py)
        static readonly Vector3 BulbLook = new Vector3(-0.400f, -0.917f, 0f);     // hacia dónde mira la pantalla

        static void Apply()
        {
            Transform spotT = StationFind.Find("lamp_spot");
            if (spotT == null || spotT.GetComponent<Light>() == null) return;
            var parts = new List<Renderer>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (r.name.StartsWith("desk_lamp") && Vector3.Distance(r.bounds.center, spotT.position) < Reach) parts.Add(r);
            if (parts.Count == 0) return;

            // Pinza: el punto más bajo del flexo (apoyado en la mesa).
            Renderer low = parts[0];
            foreach (var r in parts) if (r.bounds.min.y < low.bounds.min.y) low = r;
            Vector3 pivot = new Vector3(low.bounds.center.x, low.bounds.min.y, low.bounds.center.z);

            // Dónde alumbra el foco: su rayo cortado con el plano de la mesa.
            Vector3 fwd = spotT.forward;
            if (fwd.y > -0.05f) return;
            Vector3 target = spotT.position + fwd * ((pivot.y - spotT.position.y) / fwd.y);

            if (GameObject.Find(RootName) != null) return;
            var pre = Resources.Load<GameObject>("Props/Lampara/lampara");
            var mat = Resources.Load<Material>("Props/Lampara/lampara_mat");
            if (pre == null || mat == null) { Debug.LogError("[DF] falta el modelo de la lámpara de pie (Resources/Props/Lampara)"); return; }

            // De pie en el suelo, a la izquierda de la mesa y con el brazo hacia lo que alumbra.
            Vector3 foot = pivot + Foot;
            Vector3 dir = StationFind.Flat(target - foot).normalized;
            var root = new GameObject(RootName).transform;
            root.SetPositionAndRotation(foot, Quaternion.FromToRotation(Vector3.left, dir));   // en el FBX el brazo sale hacia -X
            Transform model = Object.Instantiate(pre, root, false).transform;
            model.localPosition = Vector3.zero; model.localRotation = Quaternion.identity;
            foreach (var c in model.GetComponentsInChildren<Collider>(true)) Object.Destroy(c);
            // La bombilla lleva su propio material encendido. Los nombres empiezan por «desk_lamp»: así OfficeDark la apaga con lo demás.
            var bulb = new Material(mat) { name = "lampara_bombilla" };
            foreach (string s in new[] { "_BaseColorMap", "_NormalMap", "_MaskMap" }) if (bulb.HasProperty(s)) bulb.SetTexture(s, null);
            bulb.SetColor("_BaseColor", new Color(0.9f, 0.75f, 0.5f));
            bulb.SetColor("_EmissiveColor", new Color(1f, 0.66f, 0.34f) * DFLight.EmissionNits(3f));
            foreach (var r in model.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = r.name.EndsWith("bombilla") ? bulb : mat;
            foreach (var r in parts) r.enabled = false;

            // El foco sale de la boca de la pantalla y sigue alumbrando el mismo sitio de la mesa.
            Vector3 mouth = root.TransformPoint(BulbAt + BulbLook * 0.065f);
            spotT.SetPositionAndRotation(mouth, Quaternion.LookRotation(target - mouth, Vector3.up));
            Transform bounce = StationFind.Find("lamp_bounce");
            if (bounce != null) bounce.position = mouth + root.TransformDirection(BulbLook) * 0.07f;
            Debug.Log("[DF] lámpara de pie en " + foot.ToString("F2") + ", bombilla en " + root.TransformPoint(BulbAt).ToString("F2"));
        }
    }
}

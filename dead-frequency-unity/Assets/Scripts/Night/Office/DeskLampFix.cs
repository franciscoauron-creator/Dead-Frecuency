// El flexo de la oficina estaba mal puesto (aviso de fran, 02-12-2026): la pantalla miraba de frente a la silla, con la
// bombilla a la vista, mientras su foco (lamp_spot) alumbraba la mesa por otro lado. Se gira el flexo entero sobre su
// pinza hasta que la cabeza queda encima de la zona que alumbra, y el foco y su rebote se mueven con la bombilla.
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

        /// <summary>Último giro aplicado (grados), para las pruebas y el log.</summary>
        public static float Turned { get; private set; }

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

            Vector3 head = StationFind.Flat(spotT.position - pivot), want = StationFind.Flat(target - pivot);
            if (head.sqrMagnitude < 1e-4f || want.sqrMagnitude < 1e-4f) return;
            float ang = Vector3.SignedAngle(head, want, Vector3.up);
            if (Mathf.Abs(ang) < 5f) return;
            Turned = ang;

            var moved = new HashSet<Transform>();
            void Turn(Transform t)
            {
                if (t == null || moved.Contains(t)) return;
                for (Transform p = t.parent; p != null; p = p.parent) if (moved.Contains(p)) return;   // ya se mueve con su padre
                moved.Add(t);
                t.RotateAround(pivot, Vector3.up, ang);
            }
            foreach (var r in parts) Turn(r.transform);
            Turn(StationFind.Find("lamp_bounce"));
            // El foco gira con la bombilla, pero sigue alumbrando el mismo sitio de la mesa.
            Turn(spotT);
            spotT.rotation = Quaternion.LookRotation(target - spotT.position, Vector3.up);
            Debug.Log("[DF] flexo girado " + ang.ToString("0") + "° sobre la pinza " + pivot + " (piezas: " + parts.Count + ")");
        }
    }
}

// Parte de abajo del cuerpo de Mikel en primera persona (Resources/Props/mikel_piernas.fbx, de herramientas/mikel_cuerpo.py):
// al mirar hacia abajo se ven la cintura, las piernas y las zapatillas. Va colgada del jugador (gira con él, no con la
// cabeza) y anda al ritmo de los pasos del FirstPersonWalker; al agacharse baja doblando las rodillas.
using UnityEngine;

namespace DeadFrequency
{
    [DefaultExecutionOrder(61)]
    public class FirstPersonBody : MonoBehaviour
    {
        FirstPersonWalker walker;
        Transform model, hips;
        readonly Transform[] thigh = new Transform[2], shin = new Transform[2], foot = new Transform[2];
        readonly System.Collections.Generic.Dictionary<Transform, Quaternion> rest = new System.Collections.Generic.Dictionary<Transform, Quaternion>();
        Vector3 basePos;

        public static void Attach(FirstPersonWalker w)
        {
            GameObject prefab = Resources.Load<GameObject>("Props/mikel_piernas");
            if (prefab == null || w == null) return;
            var b = w.gameObject.AddComponent<FirstPersonBody>();
            b.walker = w;
            b.model = Instantiate(prefab, w.transform, false).transform;
            b.model.name = "CuerpoJugador";
            b.Setup();
        }

        void Setup()
        {
            // Orientar con sus marcas: «frente» hacia +Z del jugador y «arriba» hacia +Y.
            Transform fr = StationFind.FindDeep(model, "frente"), up = StationFind.FindDeep(model, "arriba");
            if (fr != null && up != null)
            {
                Vector3 f = transform.InverseTransformPoint(fr.position) - transform.InverseTransformPoint(model.position);
                Vector3 u = transform.InverseTransformPoint(up.position) - transform.InverseTransformPoint(model.position);
                model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(f, u)) * model.localRotation;
            }
            basePos = new Vector3(0f, 0f, -0.16f);   // algo por detrás de los ojos: al mirar abajo se ven piernas y pies, no el corte de la cintura
            model.localPosition = basePos;
            foreach (var r in model.GetComponentsInChildren<Renderer>(true))
            {
                r.allowOcclusionWhenDynamic = false;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = true;
            }
            hips = StationFind.FindDeep(model, "cadera");
            string[] s = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                thigh[i] = StationFind.FindDeep(model, "muslo." + s[i]);
                shin[i] = StationFind.FindDeep(model, "espinilla." + s[i]);
                foot[i] = StationFind.FindDeep(model, "pie." + s[i]);
                foreach (var t in new[] { thigh[i], shin[i], foot[i] }) if (t != null) rest[t] = t.localRotation;
            }
        }

        void LateUpdate()
        {
            if (model == null) return;
            bool show = walker != null && walker.isActiveAndEnabled;
            if (model.gameObject.activeSelf != show) model.gameObject.SetActive(show);
            if (!show) return;

            float crouch = walker.Crouch01;
            model.localPosition = basePos + new Vector3(0f, -0.42f * crouch, -0.08f * crouch);
            float m = Mathf.Clamp01(walker.Speed01 * 2.2f);
            float ph = walker.StepPhase * Mathf.PI;
            Vector3 right = transform.right;
            for (int i = 0; i < 2; i++)
            {
                if (thigh[i] == null) continue;
                foreach (var t in new[] { thigh[i], shin[i], foot[i] }) if (t != null) t.localRotation = rest[t];
                float p = ph + (i == 0 ? 0f : Mathf.PI);
                // Muslo adelante/atrás; la rodilla se dobla al levantar el pie (fase de vuelo); el pie compensa.
                float swing = 24f * Mathf.Sin(p) * m;
                float knee = (40f * Mathf.Max(0f, Mathf.Sin(p + 1.3f)) + 4f) * m;
                thigh[i].rotation = Quaternion.AngleAxis(-swing - 70f * crouch, right) * thigh[i].rotation;
                if (shin[i] != null) shin[i].rotation = Quaternion.AngleAxis(knee + 110f * crouch, right) * shin[i].rotation;
                if (foot[i] != null) foot[i].rotation = Quaternion.AngleAxis(-(knee * 0.4f) - 40f * crouch, right) * foot[i].rotation;
            }
        }
    }
}

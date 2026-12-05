// Generado por Editor/DFCoroEyes.cs (Calibrate; no editar a mano): ojos, frente y centro de cada máscara del Coro en el
// espacio del modelo coro_v2. La malla está pegada a «root»: las máscaras no se mueven con los huesos head0..2.
using UnityEngine;

namespace DeadFrequency
{
    public static class CoroEyesData
    {
        /// <summary>Los dos ojos pintados de cada cabeza (espacio del modelo).</summary>
        public static readonly Vector3[][] Eyes =
        {
            new[] { new Vector3(0.24663f, 1.91304f, 0.10121f), new Vector3(0.17782f, 1.88569f, 0.10833f) },
            new[] { new Vector3(0.04572f, 1.99833f, 0.07434f), new Vector3(-0.02896f, 1.99873f, 0.08469f) },
            new[] { new Vector3(-0.21520f, 1.86830f, 0.06825f), new Vector3(-0.29208f, 1.87345f, 0.05207f) },
        };
        /// <summary>Hacia dónde mira cada máscara (espacio del modelo).</summary>
        public static readonly Vector3[] Front = { new Vector3(0.04690f, 0.04727f, 0.99778f), new Vector3(-0.51968f, -0.53347f, 0.66734f), new Vector3(-0.60222f, -0.22833f, 0.76498f) };
        /// <summary>Centro de cada cara (espacio del modelo): a qué cabeza apunta la linterna.</summary>
        public static readonly Vector3[] Center = { new Vector3(0.21082f, 1.86795f, 0.07483f), new Vector3(0.02397f, 1.98453f, 0.05950f), new Vector3(-0.23557f, 1.84773f, 0.03721f) };
    }
}

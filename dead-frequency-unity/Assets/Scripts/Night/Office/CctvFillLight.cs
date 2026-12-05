// Luz de relleno de la cámara de seguridad: solo se enciende mientras renderiza la cámara CCTV.
// HDRP no llama a OnPreCull/OnPostRender: se usan los eventos de RenderPipelineManager por cámara.
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadFrequency
{
    [RequireComponent(typeof(Camera))]
    public class CctvFillLight : MonoBehaviour
    {
        public Light fill;
        Camera cam;

        void OnEnable()
        {
            cam = GetComponent<Camera>();
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            if (fill != null) fill.enabled = false;
        }

        void Begin(ScriptableRenderContext ctx, Camera c)
        {
            if (fill != null) fill.enabled = c == cam;
        }

        void End(ScriptableRenderContext ctx, Camera c)
        {
            if (fill != null && c == cam) fill.enabled = false;
        }
    }
}

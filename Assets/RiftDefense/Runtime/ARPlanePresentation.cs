using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RiftDefense.AR
{
    /// <summary>Presentation only. ARPlaneMeshVisualizer continues to update the real boundary mesh.</summary>
    [DefaultExecutionOrder(100)]
    [RequireComponent(typeof(ARPlane), typeof(ARPlaneMeshVisualizer), typeof(MeshRenderer))]
    public sealed class ARPlanePresentation : MonoBehaviour
    {
        public static bool VisualizationEnabled { get; set; } = true;
        public static readonly Color HorizontalColor = new(0.15f, 0.9f, 1f, 0.55f);
        public static readonly Color VerticalColor = new(0.72f, 0.38f, 1f, 0.55f);
        static readonly int GridColorId = Shader.PropertyToID("_GridColor");
        static readonly int FillColorId = Shader.PropertyToID("_FillColor");
        ARPlane plane;
        MeshRenderer meshRenderer;
        MaterialPropertyBlock properties;
        PlaneAlignment previousAlignment = PlaneAlignment.None;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetVisibility() => VisualizationEnabled = true;

        void Awake()
        {
            plane = GetComponent<ARPlane>();
            meshRenderer = GetComponent<MeshRenderer>();
            properties = new MaterialPropertyBlock();
        }

        void LateUpdate()
        {
            // forceRenderingOff is not overwritten by ARPlaneMeshVisualizer.UpdateVisibility().
            meshRenderer.forceRenderingOff = !VisualizationEnabled || !ARPlaneGeometry.IsTrackedSurface(plane);
            if (previousAlignment == plane.alignment) return;
            previousAlignment = plane.alignment;
            var color = plane.alignment == PlaneAlignment.Vertical ? VerticalColor : HorizontalColor;
            meshRenderer.GetPropertyBlock(properties);
            properties.SetColor(GridColorId, color);
            color.a = 0.045f;
            properties.SetColor(FillColorId, color);
            meshRenderer.SetPropertyBlock(properties);
        }
    }
}

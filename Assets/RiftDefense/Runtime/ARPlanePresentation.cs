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
        [SerializeField] Material horizontalMaterial;
        [SerializeField] Material verticalMaterial;
        public static ARPlane SelectedPlane {get;private set;}
        static Vector3 focusPoint;
        MaterialPropertyBlock presentation;
        public static void Focus(ARPlane value,Vector3 point){SelectedPlane=value;focusPoint=point;}
        ARPlane plane;
        MeshRenderer meshRenderer;
        PlaneAlignment previousAlignment = PlaneAlignment.None;
        bool validBoundary;
        int boundaryRevision, fitRevision = -1;
        float fitHalfExtent, fitMargin, trackingSince;
        bool cachedFit, wasTracking;
        public bool HasValidBoundary => validBoundary;
        public static int GlobalBoundaryRevision { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetVisibility() { VisualizationEnabled = true; GlobalBoundaryRevision = 0; SelectedPlane=null; }

        void Awake()
        {
            presentation=new MaterialPropertyBlock();
            plane = GetComponent<ARPlane>();
            meshRenderer = GetComponent<MeshRenderer>();
        }

        void OnEnable() { plane.boundaryChanged += OnBoundaryChanged; RefreshBoundary(); }
        void OnDisable() { plane.boundaryChanged -= OnBoundaryChanged; GlobalBoundaryRevision++; }
        void OnBoundaryChanged(ARPlaneBoundaryChangedEventArgs args) => RefreshBoundary();
        void RefreshBoundary()
        {
            validBoundary = plane.boundary.IsCreated && plane.boundary.Length >= 3 && ARPlaneGeometry.Area(plane.boundary) > .0001f;
            boundaryRevision++; GlobalBoundaryRevision++;
        }

        public bool HasPlacementArea(float halfExtent, float margin)
        {
            if (!ARPlaneGeometry.IsHorizontalPlacementSurface(plane)) return false;
            if (fitRevision != boundaryRevision || fitHalfExtent != halfExtent || fitMargin != margin)
            {
                cachedFit = ARPlaneGeometry.HasFootprintArea(plane.boundary, halfExtent, margin);
                fitRevision = boundaryRevision; fitHalfExtent = halfExtent; fitMargin = margin;
            }
            return cachedFit;
        }

        void LateUpdate()
        {
            // forceRenderingOff is not overwritten by ARPlaneMeshVisualizer.UpdateVisibility().
            // Limited planes still convey real observations during scanning. Only placement requires Tracking.
            bool tracked = plane.trackingState != TrackingState.None && plane.subsumedBy == null && validBoundary && ARSession.state == ARSessionState.SessionTracking;
            if (tracked && !wasTracking) { trackingSince = Time.unscaledTime; fitRevision = -1; }
            wasTracking = tracked;
            if(SelectedPlane!=null&&SelectedPlane.subsumedBy!=null)SelectedPlane=SelectedPlane.subsumedBy;
            bool hidden = SelectedPlane!=plane || !VisualizationEnabled || !tracked || Time.unscaledTime - trackingSince < .25f;
            if (meshRenderer.forceRenderingOff != hidden) meshRenderer.forceRenderingOff = hidden;
            if(!hidden){var local=plane.transform.InverseTransformPoint(focusPoint);presentation.SetVector("_FocusPosition",new Vector4(local.x,local.z,0,0));presentation.SetFloat("_FocusRadius",.85f);meshRenderer.SetPropertyBlock(presentation);}
            if (previousAlignment == plane.alignment) return;
            previousAlignment = plane.alignment;
            var material = plane.alignment == PlaneAlignment.Vertical ? verticalMaterial : horizontalMaterial;
            if (material != null) meshRenderer.sharedMaterial = material;
        }
    }
}

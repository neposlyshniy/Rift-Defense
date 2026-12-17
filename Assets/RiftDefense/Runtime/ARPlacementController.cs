using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.UI;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace RiftDefense.AR
{
    public enum ARSetupStage { Placement, Confirmed }

    /// <summary>Room scan, bounded preview placement and confirmation. Anchors remain session-local.</summary>
    [DisallowMultipleComponent]
    public sealed class ARPlacementController : MonoBehaviour
    {
        [SerializeField] ARPlaneManager planeManager;
        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] ARAnchorManager anchorManager;
        [SerializeField] ARCameraManager cameraManager;
        [SerializeField] Camera arCamera;
        [SerializeField] GameObject testObjectPrefab;
        [SerializeField] TMP_Text statusText;
        [SerializeField] TMP_Text stageText;
        [SerializeField] TMP_Text planeCountText;
        [SerializeField] Button confirmPlacementButton;
        [SerializeField] ARScanDiagnostics diagnostics;
        [SerializeField, Min(0.01f)] float placementHalfExtent = 0.1f;
        [SerializeField, Min(0f)] float boundaryMargin = 0.02f;

        readonly List<ARRaycastHit> hits = new();
        readonly ARPlacementGestures gestures = new();
        ARAnchor placedAnchor;
        GameObject placedObject;
        bool placing, ownsEnhancedTouch;
        int lifetime;
        string temporaryMessage;
        float messageUntil;
        float nextPlaneCountRefresh;
        bool supportCached;
        int lastHorizontalCount = -1, lastVerticalCount = -1;
        string lastStatus, lastStageTitle;
        float previewYaw, previewScale=1;
        float minimumPreviewScale=.7f,maximumPreviewScale=1.4f;
        bool yawInitialized;
        public float PreviewScale=>previewScale;
        float CurrentHalfExtent=>placementHalfExtent*previewScale;
        Pose PreviewPose=>new Pose(placedObject!=null?placedObject.transform.position:placedAnchor.transform.position,placedObject!=null?placedObject.transform.rotation:placedAnchor.transform.rotation);
        public bool InteractionEnabled {get;set;}=true;
        bool OrientationAllowsInteraction => InteractionEnabled && (diagnostics == null || !diagnostics.IsPhysicalPortrait);

        public ARSetupStage Stage { get; private set; } = ARSetupStage.Placement;
        public int HorizontalPlaneCount { get; private set; }
        public int VerticalPlaneCount { get; private set; }
        public int SuitableHorizontalPlaneCount { get; private set; }
        public bool CanConfirmPlacement => Stage == ARSetupStage.Placement && !placing &&
            ARSession.state == ARSessionState.SessionTracking && placedAnchor != null &&
            OrientationAllowsInteraction && placedAnchor.trackingState == TrackingState.Tracking && supportCached;

        public ARAnchor PlacedAnchor => placedAnchor;
        public GameObject PlacedObject => placedObject;
        public bool IsPlacing => placing;

        void Awake()
        {
            Stage = ARSetupStage.Placement;
            ARPlanePresentation.VisualizationEnabled = true;
        }

        void OnEnable()
        {
            lifetime++;
            if (planeManager == null || raycastManager == null || anchorManager == null ||
                cameraManager == null || arCamera == null || testObjectPrefab == null || statusText == null ||
                stageText == null || planeCountText == null || confirmPlacementButton == null)
            {
                Debug.LogError("Rift Defense: AR placement references are incomplete.", this);
                enabled = false;
                return;
            }
            EnhancedTouchSupport.Enable();
            ownsEnhancedTouch = true;
            confirmPlacementButton.onClick.AddListener(ConfirmPlacement);
            RefreshPlaneCounts();
        }

        void OnDisable()
        {
            lifetime++;
            gestures.Reset();
            placing = false;
            if (confirmPlacementButton != null) confirmPlacementButton.onClick.RemoveListener(ConfirmPlacement);
            if (placedObject != null) placedObject.SetActive(false);
            if (ownsEnhancedTouch) { EnhancedTouchSupport.Disable(); ownsEnhancedTouch = false; }
        }

        void Update()
        {
            bool tracking = ARSession.state == ARSessionState.SessionTracking;
            if (placedObject != null)
            {
                bool visible = tracking && placedAnchor != null && placedAnchor.trackingState == TrackingState.Tracking;
                if (placedObject.activeSelf != visible) placedObject.SetActive(visible);
            }

            if (Time.unscaledTime >= nextPlaneCountRefresh)
            {
                RefreshPlaneCounts();
                UpdateSurfaceFocus();
                supportCached = Stage == ARSetupStage.Placement && placedAnchor != null && tracking &&
                    HasSupportingSurface(PreviewPose);
                UpdateStatus(tracking);
                SetActiveIfChanged(confirmPlacementButton.gameObject, Stage == ARSetupStage.Placement);
                if (confirmPlacementButton.interactable != CanConfirmPlacement) confirmPlacementButton.interactable = CanConfirmPlacement;
                nextPlaneCountRefresh = Time.unscaledTime + 0.25f;
            }
            if (!tracking || !OrientationAllowsInteraction || placing || Stage != ARSetupStage.Placement) { gestures.Reset(); return; }
            gestures.Tick(true,TryPlace,(angle,factor)=>AdjustPreview(angle,factor),null);
        }

        public void TryPlace(Vector2 screenPosition)
        {
            if (gestures.OverUI(screenPosition) || !isActiveAndEnabled || !OrientationAllowsInteraction || Stage != ARSetupStage.Placement || placing || ARSession.state != ARSessionState.SessionTracking) return;
            if (anchorManager.subsystem == null || !anchorManager.subsystem.running || !raycastManager.isActiveAndEnabled)
            {
                ShowMessage("AR ещё запускается. Подождите и повторите касание.");
                return;
            }
            hits.Clear();
            if (raycastManager.Raycast(screenPosition, hits, TrackableType.PlaneWithinPolygon) && hits.Count > 0)
            {
                // Only the nearest surface counts: do not place through a wall.
                var hit = hits[0];
                var plane = planeManager.GetPlane(hit.trackableId);
                if (IsPlacementSurface(plane))
                {
                    if(!yawInitialized){previewYaw=arCamera.transform.eulerAngles.y;yawInitialized=true;}
                    var pose = new Pose(hit.pose.position, Quaternion.Euler(0f, previewYaw, 0f));
                    if (!ARPlaneGeometry.FitsOnSurface(plane, pose, CurrentHalfExtent, boundaryMargin))
                    {
                        ShowMessage("Ядро должно целиком помещаться внутри сетки. Выберите точку дальше от края поверхности.");
                        return;
                    }
                    ARPlanePresentation.Focus(plane,pose.position);
                    if(placedObject==null) PlaceAsync(pose);
                    else {placedObject.transform.SetPositionAndRotation(pose.position,pose.rotation);supportCached=true;messageUntil=0;nextPlaneCountRefresh=0;}
                    return;
                }
            }
            ShowMessage("Коснитесь сетки на полу или столе. На стенах объект не размещается.");
        }

        public static bool IsPlacementSurface(ARPlane plane) => ARPlaneGeometry.IsHorizontalPlacementSurface(plane);

        async void PlaceAsync(Pose pose)
        {
            placing = true;
            int operationLifetime = lifetime;
            ARAnchor newAnchor = null;
            try
            {
                var result = await anchorManager.TryAddAnchorAsync(pose);
                newAnchor = result.value;
                if (this == null || !isActiveAndEnabled || operationLifetime != lifetime || Stage != ARSetupStage.Placement)
                {
                    RemoveAnchor(newAnchor);
                    return;
                }
                if (!result.status.IsSuccess() || newAnchor == null)
                {
                    ShowMessage("Не удалось закрепить объект. Медленно просканируйте поверхность и повторите.");
                    return;
                }
                if (!HasSupportingSurface(new Pose(newAnchor.transform.position, pose.rotation)))
                {
                    RemoveAnchor(newAnchor);
                    newAnchor = null;
                    ShowMessage("Граница поверхности уточнилась. Выберите место внутри сетки ещё раз.");
                    return;
                }
                var newObject = Instantiate(testObjectPrefab, newAnchor.transform, false);
                newObject.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                newObject.transform.rotation=pose.rotation;
                newObject.transform.localScale=Vector3.one*previewScale;
                var previousAnchor = placedAnchor;
                var previousObject = placedObject;
                placedAnchor = newAnchor;
                placedObject = newObject;
                supportCached = true;
                nextPlaneCountRefresh = 0;
                newAnchor = null; // Ownership passed to the current placement.
                if (previousObject != null) Destroy(previousObject);
                RemoveAnchor(previousAnchor);
                messageUntil = 0f;
            }
            catch (Exception exception)
            {
                RemoveAnchor(newAnchor);
                if (this != null && isActiveAndEnabled)
                {
                    ShowMessage("Ошибка закрепления. Повторите касание после сканирования поверхности.");
                    Debug.LogWarning("Rift Defense: anchor placement failed: " + exception.Message, this);
                }
            }
            finally
            {
                if (this != null && operationLifetime == lifetime) placing = false;
            }
        }

        void RemoveAnchor(ARAnchor anchor)
        {
            if (anchor == null) return;
            if (anchorManager != null && anchorManager.isActiveAndEnabled && anchorManager.subsystem != null &&
                anchorManager.TryRemoveAnchor(anchor)) return;
            Destroy(anchor.gameObject);
        }

        void ShowMessage(string message)
        {
            temporaryMessage = message;
            messageUntil = Time.unscaledTime + 4f;
        }

        public void SetFootprint(float halfExtent,float minScale=.7f,float maxScale=1.4f){placementHalfExtent=halfExtent;minimumPreviewScale=minScale;maximumPreviewScale=maxScale;nextPlaneCountRefresh=0;}

        public void ResetPlacement()
        {
            InteractionEnabled=true;
            lifetime++;placing=false;gestures.Reset();
            if(placedObject!=null)Destroy(placedObject);RemoveAnchor(placedAnchor);placedObject=null;placedAnchor=null;
            ARPlanePresentation.Focus(null,Vector3.zero);
            previewScale=1;previewYaw=0;yawInitialized=false;supportCached=false;ChangeStage(ARSetupStage.Placement);
        }

        public bool AdjustPreview(float yawDelta,float scaleMultiplier)
        {
            if(Stage!=ARSetupStage.Placement||placedObject==null||placing||!OrientationAllowsInteraction||ARSession.state!=ARSessionState.SessionTracking)return false;
            float newScale=Mathf.Clamp(previewScale*scaleMultiplier,minimumPreviewScale,maximumPreviewScale);float newYaw=previewYaw+yawDelta;
            var pose=new Pose(placedObject.transform.position,Quaternion.Euler(0,newYaw,0));bool fits=false;
            foreach(var plane in planeManager.trackables)if(ARPlaneGeometry.FitsOnSurface(plane,pose,placementHalfExtent*newScale,boundaryMargin)){fits=true;break;}
            if(!fits){ShowMessage("Ядро должно целиком помещаться внутри сетки");return false;}
            previewYaw=newYaw;previewScale=newScale;placedObject.transform.rotation=pose.rotation;placedObject.transform.localScale=Vector3.one*newScale;
            supportCached=true;nextPlaneCountRefresh=0;return true;
        }

        public async void ConfirmPlacement()
        {
            if (!isActiveAndEnabled || Stage != ARSetupStage.Placement || placedObject==null) return;
            supportCached = placedAnchor != null && HasSupportingSurface(PreviewPose);
            if (!CanConfirmPlacement) return;
            if(Vector3.Distance(placedAnchor.transform.position,placedObject.transform.position)<.001f){ChangeStage(ARSetupStage.Confirmed);return;}
            // Drag only moves the preview child. Commit creates a native anchor at its final world pose.
            var pose=PreviewPose;int token=lifetime;placing=true;ARAnchor final=null;
            try
            {
                var result=await anchorManager.TryAddAnchorAsync(pose);final=result.value;
                if(this==null||!isActiveAndEnabled||token!=lifetime||Stage!=ARSetupStage.Placement)return;
                if(!result.status.IsSuccess()||final==null||final.trackingState!=TrackingState.Tracking||!HasSupportingSurface(new Pose(final.transform.position,pose.rotation))||!OrientationAllowsInteraction)
                {ShowMessage("Не удалось подтвердить привязку. Повторите попытку");return;}
                var previous=placedAnchor;placedAnchor=final;final=null;
                placedObject.transform.SetParent(placedAnchor.transform,true);placedObject.transform.position=placedAnchor.transform.position;
                placedObject.transform.rotation=pose.rotation;placedObject.transform.localScale=Vector3.one*previewScale;
                RemoveAnchor(previous);ChangeStage(ARSetupStage.Confirmed);
            }
            catch(Exception ex){if(this!=null){ShowMessage("Повторите подтверждение размещения");Debug.LogWarning("Rift Defense: final core anchor: "+ex.Message);}}
            finally{if(final!=null)RemoveAnchor(final);if(this!=null&&token==lifetime)placing=false;}
        }

        void ChangeStage(ARSetupStage stage)
        {
            Stage = stage;
            gestures.Reset();
            messageUntil = 0f;
            nextPlaneCountRefresh = 0;
            ARPlanePresentation.VisualizationEnabled = stage != ARSetupStage.Confirmed;
        }

        void UpdateSurfaceFocus()
        {
            if(Stage != ARSetupStage.Placement||placedAnchor!=null)return;
            foreach(var plane in planeManager.trackables)
                if(ARPlaneGeometry.IsHorizontalPlacementSurface(plane)){ARPlanePresentation.Focus(plane,plane.center);break;}
        }

        void RefreshPlaneCounts()
        {
            HorizontalPlaneCount = 0;
            VerticalPlaneCount = 0;
            SuitableHorizontalPlaneCount = 0;
            foreach (var plane in planeManager.trackables)
            {
                if (!ARPlaneGeometry.IsObservedSurface(plane)) continue;
                if (plane.alignment == PlaneAlignment.Vertical) VerticalPlaneCount++;
                else if (plane.alignment == PlaneAlignment.HorizontalUp || plane.alignment == PlaneAlignment.HorizontalDown) HorizontalPlaneCount++;
                if (plane.alignment == PlaneAlignment.HorizontalUp &&
                    (plane.TryGetComponent<ARPlanePresentation>(out var view) ? view.HasPlacementArea(CurrentHalfExtent, boundaryMargin) : ARPlaneGeometry.HasPlacementArea(plane, CurrentHalfExtent, boundaryMargin))) SuitableHorizontalPlaneCount++;
            }
            if(planeCountText.gameObject.activeSelf!=RiftDefense.Game.RiftSettings.Diagnostics)planeCountText.gameObject.SetActive(RiftDefense.Game.RiftSettings.Diagnostics);
            if (lastHorizontalCount != HorizontalPlaneCount || lastVerticalCount != VerticalPlaneCount)
            {
                planeCountText.SetText("H {0:0}   /   V {1:0}", HorizontalPlaneCount, VerticalPlaneCount);
                lastHorizontalCount = HorizontalPlaneCount; lastVerticalCount = VerticalPlaneCount;
            }
        }

        bool HasSupportingSurface(Pose pose)
        {
            // Re-evaluate current polygons, including a replacement plane after subsumption.
            // Do not move or reparent an existing anchor when planes merge or refine their boundary.
            foreach (var plane in planeManager.trackables)
                if (ARPlaneGeometry.FitsOnSurface(plane, pose, CurrentHalfExtent, boundaryMargin)){ARPlanePresentation.Focus(plane,pose.position);return true;}
            return false;
        }

        void UpdateStatus(bool tracking)
        {
            string title = Stage == ARSetupStage.Placement ? "РАЗМЕЩЕНИЕ ЯДРА" : "ЯДРО ЗАКРЕПЛЕНО";
            if (title != lastStageTitle) { stageText.text = title; lastStageTitle = title; }
            string message;
            if (!tracking)
                message = "Ожидаем восстановления отслеживания пространства";
            else if (placing)
                message = "Закрепляем ядро…";
            else if (Time.unscaledTime < messageUntil)
                message = temporaryMessage;
            else if (placedAnchor != null && placedAnchor.trackingState != TrackingState.Tracking)
                message = "Привязка объекта уточняется. Направьте камеру на место размещения";
            else if (Stage == ARSetupStage.Confirmed && placedAnchor == null)
                message = "Привязка потеряна. Перезапустите игру для нового размещения";
            else if (Stage == ARSetupStage.Confirmed)
                message = "Объект закреплён. Осмотрите его со всех сторон. Поиск поверхностей продолжается в фоне.";
            else if (placedAnchor != null)
                message = supportCached
                    ? "Перетащите ядро · два пальца: поворот и масштаб"
                    : "Границы поверхности уточняются. Переместите ядро внутрь сетки, чтобы подтвердить размещение.";
            else
            {
                message = SuitableHorizontalPlaneCount > 0 ? "Коснитесь пола или стола, чтобы разместить ядро" : "Наведите камеру на стол или пол";
            }
            if (lastStatus != message) { statusText.text = message; lastStatus = message; }
        }

        static void SetActiveIfChanged(GameObject target, bool value)
        {
            if (target.activeSelf != value) target.SetActive(value);
        }
    }
}

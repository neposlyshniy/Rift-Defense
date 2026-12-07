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
    public enum ARSetupStage { Scanning, Placement, Confirmed }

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
        [SerializeField] Button finishScanningButton;
        [SerializeField] Button confirmPlacementButton;
        [SerializeField] ARScanDiagnostics diagnostics;
        [SerializeField, Min(0.01f)] float placementHalfExtent = 0.1f;
        [SerializeField, Min(0f)] float boundaryMargin = 0.02f;

        readonly List<ARRaycastHit> hits = new();
        readonly List<RaycastResult> uiHits = new();
        ARAnchor placedAnchor;
        GameObject placedObject;
        bool placing;
        bool ownsEnhancedTouch;
        int lifetime;
        int fingerId = -1;
        Vector2 pressPosition;
        float pressTime;
        bool tapCandidate;
        bool pendingTap;
        Vector2 pendingPosition;
        string temporaryMessage;
        float messageUntil;
        float nextPlaneCountRefresh;
        bool supportCached;
        int lastHorizontalCount = -1, lastVerticalCount = -1;
        string lastStatus, lastStageTitle;
        float previewYaw, previewScale=1, nextDrag;
        float minimumPreviewScale=.7f,maximumPreviewScale=1.4f;
        bool yawInitialized, twoFingerGesture;
        Vector2 previousGestureA,previousGestureB;
        public float PreviewScale=>previewScale;
        float CurrentHalfExtent=>placementHalfExtent*previewScale;
        Pose PreviewPose=>new Pose(placedAnchor.transform.position,placedObject!=null?placedObject.transform.rotation:placedAnchor.transform.rotation);
        bool OrientationAllowsInteraction => diagnostics == null || !diagnostics.IsPhysicalPortrait;

        public ARSetupStage Stage { get; private set; } = ARSetupStage.Scanning;
        public int HorizontalPlaneCount { get; private set; }
        public int VerticalPlaneCount { get; private set; }
        public int SuitableHorizontalPlaneCount { get; private set; }
        public bool CanFinishScanning => Stage == ARSetupStage.Scanning &&
            OrientationAllowsInteraction && ARSession.state == ARSessionState.SessionTracking && SuitableHorizontalPlaneCount > 0;
        public bool CanConfirmPlacement => Stage == ARSetupStage.Placement && !placing &&
            ARSession.state == ARSessionState.SessionTracking && placedAnchor != null &&
            OrientationAllowsInteraction && placedAnchor.trackingState == TrackingState.Tracking && supportCached;

        public ARAnchor PlacedAnchor => placedAnchor;
        public GameObject PlacedObject => placedObject;
        public bool IsPlacing => placing;

        void Awake()
        {
            Stage = ARSetupStage.Scanning;
            ARPlanePresentation.VisualizationEnabled = true;
        }

        void OnEnable()
        {
            lifetime++;
            if (planeManager == null || raycastManager == null || anchorManager == null ||
                cameraManager == null || arCamera == null || testObjectPrefab == null || statusText == null ||
                stageText == null || planeCountText == null || finishScanningButton == null || confirmPlacementButton == null)
            {
                Debug.LogError("Rift Defense: AR placement references are incomplete.", this);
                enabled = false;
                return;
            }
            EnhancedTouchSupport.Enable();
            ownsEnhancedTouch = true;
            Touch.onFingerDown += OnFingerDown;
            Touch.onFingerMove += OnFingerMove;
            Touch.onFingerUp += OnFingerUp;
            finishScanningButton.onClick.AddListener(CompleteScanning);
            confirmPlacementButton.onClick.AddListener(ConfirmPlacement);
            RefreshPlaneCounts();
        }

        void OnDisable()
        {
            lifetime++;
            tapCandidate = false;
            pendingTap = false;
            fingerId = -1;
            placing = false;
            Touch.onFingerDown -= OnFingerDown;
            Touch.onFingerMove -= OnFingerMove;
            Touch.onFingerUp -= OnFingerUp;
            if (finishScanningButton != null) finishScanningButton.onClick.RemoveListener(CompleteScanning);
            if (confirmPlacementButton != null) confirmPlacementButton.onClick.RemoveListener(ConfirmPlacement);
            if (placedObject != null) placedObject.SetActive(false);
            if (ownsEnhancedTouch) { EnhancedTouchSupport.Disable(); ownsEnhancedTouch = false; }
        }

        void Update()
        {
            ReadPreviewGesture();
            bool tracking = ARSession.state == ARSessionState.SessionTracking;
            if (placedObject != null)
            {
                bool visible = tracking && placedAnchor != null && placedAnchor.trackingState == TrackingState.Tracking;
                if (placedObject.activeSelf != visible) placedObject.SetActive(visible);
            }

            if (Time.unscaledTime >= nextPlaneCountRefresh)
            {
                RefreshPlaneCounts();
                supportCached = Stage == ARSetupStage.Placement && placedAnchor != null && tracking &&
                    HasSupportingSurface(PreviewPose);
                UpdateStatus(tracking);
                SetActiveIfChanged(finishScanningButton.gameObject, Stage == ARSetupStage.Scanning);
                SetActiveIfChanged(confirmPlacementButton.gameObject, Stage == ARSetupStage.Placement);
                if (finishScanningButton.interactable != CanFinishScanning) finishScanningButton.interactable = CanFinishScanning;
                if (confirmPlacementButton.interactable != CanConfirmPlacement) confirmPlacementButton.interactable = CanConfirmPlacement;
                nextPlaneCountRefresh = Time.unscaledTime + 0.25f;
            }
            if (!tracking || !OrientationAllowsInteraction || placing || Stage != ARSetupStage.Placement) { tapCandidate = false; pendingTap = false; return; }
            ReadMouseTap();
            if (pendingTap)
            {
                pendingTap = false;
                TryPlace(pendingPosition);
            }
        }

        void OnFingerDown(Finger finger)
        {
            if (fingerId != -1 || Touch.activeTouches.Count > 1) { tapCandidate = false; return; }
            fingerId = finger.index;
            BeginTap(finger.currentTouch.screenPosition);
        }

        void OnFingerMove(Finger finger)
        {
            if (finger.index == fingerId && Vector2.Distance(pressPosition, finger.currentTouch.screenPosition) > TapSlop())
            {
                tapCandidate = false;
                if(Stage==ARSetupStage.Placement&&Touch.activeTouches.Count==1&&placedObject!=null&&!IsOverUI(finger.currentTouch.screenPosition)&&Time.unscaledTime>=nextDrag)
                {nextDrag=Time.unscaledTime+.2f;TryPlace(finger.currentTouch.screenPosition);}
            }
        }

        void OnFingerUp(Finger finger)
        {
            if (finger.index != fingerId) return;
            if (finger.currentTouch.phase == UnityEngine.InputSystem.TouchPhase.Ended)
                EndTap(finger.currentTouch.screenPosition);
            else tapCandidate = false;
            fingerId = -1;
        }

        void ReadMouseTap()
        {
#if UNITY_EDITOR
            // Allows the same placement path to be exercised with XR Simulation.
            if (pendingTap || Touch.activeTouches.Count > 0) return;
            var mouse = Mouse.current;
            if (mouse == null) return;
            var position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame) BeginTap(position);
            if (mouse.leftButton.isPressed && Vector2.Distance(pressPosition, position) > TapSlop()) tapCandidate = false;
            if (mouse.leftButton.wasReleasedThisFrame) EndTap(position);
#endif
        }

        static float TapSlop() => Mathf.Max(18f, Mathf.Min(Screen.width, Screen.height) * 0.025f);

        void BeginTap(Vector2 position)
        {
            pressPosition = position;
            pressTime = Time.unscaledTime;
            tapCandidate = Stage == ARSetupStage.Placement && !IsOverUI(position);
        }

        void EndTap(Vector2 position)
        {
            bool accepted = tapCandidate && Time.unscaledTime - pressTime <= 0.6f &&
                            Vector2.Distance(pressPosition, position) <= TapSlop() && !IsOverUI(position);
            tapCandidate = false;
            if (accepted) { pendingPosition = position; pendingTap = true; }
        }

        bool IsOverUI(Vector2 position)
        {
            if (EventSystem.current == null) return false;
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = position }, uiHits);
            return uiHits.Count > 0;
        }

        public void TryPlace(Vector2 screenPosition)
        {
            if (!isActiveAndEnabled || !OrientationAllowsInteraction || Stage != ARSetupStage.Placement || placing || ARSession.state != ARSessionState.SessionTracking) return;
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
                    PlaceAsync(pose);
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

        public void CompleteScanning()
        {
            if (!isActiveAndEnabled || Stage != ARSetupStage.Scanning) return;
            RefreshPlaneCounts();
            if (!CanFinishScanning) return;
            ChangeStage(ARSetupStage.Placement);
        }

        public void SetFootprint(float halfExtent,float minScale=.7f,float maxScale=1.4f){placementHalfExtent=halfExtent;minimumPreviewScale=minScale;maximumPreviewScale=maxScale;nextPlaneCountRefresh=0;}

        public void ResetPlacement()
        {
            lifetime++;placing=false;fingerId=-1;tapCandidate=pendingTap=false;twoFingerGesture=false;
            if(placedObject!=null)Destroy(placedObject);RemoveAnchor(placedAnchor);placedObject=null;placedAnchor=null;
            previewScale=1;previewYaw=0;yawInitialized=false;supportCached=false;ChangeStage(ARSetupStage.Scanning);
        }

        public bool AdjustPreview(float yawDelta,float scaleMultiplier)
        {
            if(Stage!=ARSetupStage.Placement||placedObject==null||placing||!OrientationAllowsInteraction||ARSession.state!=ARSessionState.SessionTracking)return false;
            float newScale=Mathf.Clamp(previewScale*scaleMultiplier,minimumPreviewScale,maximumPreviewScale);float newYaw=previewYaw+yawDelta;
            var pose=new Pose(placedAnchor.transform.position,Quaternion.Euler(0,newYaw,0));bool fits=false;
            foreach(var plane in planeManager.trackables)if(ARPlaneGeometry.FitsOnSurface(plane,pose,placementHalfExtent*newScale,boundaryMargin)){fits=true;break;}
            if(!fits){ShowMessage("Ядро должно целиком помещаться внутри сетки");return false;}
            previewYaw=newYaw;previewScale=newScale;placedObject.transform.rotation=pose.rotation;placedObject.transform.localScale=Vector3.one*newScale;
            supportCached=true;nextPlaneCountRefresh=0;return true;
        }

        void ReadPreviewGesture()
        {
            var touches=Touch.activeTouches;
            if(Stage!=ARSetupStage.Placement||touches.Count!=2){twoFingerGesture=false;return;}
            tapCandidate=pendingTap=false;Vector2 a=touches[0].screenPosition,b=touches[1].screenPosition;
            if(IsOverUI(a)||IsOverUI(b)){twoFingerGesture=false;return;}
            if(twoFingerGesture){float distance=Vector2.Distance(previousGestureA,previousGestureB);if(distance>10)AdjustPreview(Vector2.SignedAngle(previousGestureB-previousGestureA,b-a),Vector2.Distance(a,b)/distance);}
            previousGestureA=a;previousGestureB=b;twoFingerGesture=true;
        }

        public void ConfirmPlacement()
        {
            if (!isActiveAndEnabled || Stage != ARSetupStage.Placement) return;
            // Never trust a throttled UI cache for the actual confirmation action.
            supportCached = placedAnchor != null && HasSupportingSurface(PreviewPose);
            if (!isActiveAndEnabled || !CanConfirmPlacement) return;
            ChangeStage(ARSetupStage.Confirmed);
        }

        void ChangeStage(ARSetupStage stage)
        {
            Stage = stage;
            tapCandidate = false;
            pendingTap = false;
            messageUntil = 0f;
            nextPlaneCountRefresh = 0;
            ARPlanePresentation.VisualizationEnabled = stage != ARSetupStage.Confirmed;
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
            if (lastHorizontalCount != HorizontalPlaneCount || lastVerticalCount != VerticalPlaneCount)
            {
                planeCountText.SetText("Горизонтальные: {0:0} | Вертикальные: {1:0}", HorizontalPlaneCount, VerticalPlaneCount);
                lastHorizontalCount = HorizontalPlaneCount; lastVerticalCount = VerticalPlaneCount;
            }
        }

        bool HasSupportingSurface(Pose pose)
        {
            // Re-evaluate current polygons, including a replacement plane after subsumption.
            // Do not move or reparent an existing anchor when planes merge or refine their boundary.
            foreach (var plane in planeManager.trackables)
                if (ARPlaneGeometry.FitsOnSurface(plane, pose, CurrentHalfExtent, boundaryMargin)) return true;
            return false;
        }

        void UpdateStatus(bool tracking)
        {
            string title = Stage == ARSetupStage.Scanning ? "СКАНИРОВАНИЕ КОМНАТЫ" :
                Stage == ARSetupStage.Placement ? "ВЫБОР МЕСТА" : "РАЗМЕЩЕНИЕ ПОДТВЕРЖДЕНО";
            if (title != lastStageTitle) { stageText.text = title; lastStageTitle = title; }
            string message;
            if (Stage == ARSetupStage.Scanning)
                message = "Медленно осмотрите комнату, направляя камеру на пол, стены и мебель";
            else if (!tracking)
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
                    ? "Перетащите ядро; два пальца: поворот и масштаб. Затем подтвердите."
                    : "Границы поверхности уточняются. Переместите ядро внутрь сетки, чтобы подтвердить размещение.";
            else
            {
                message = "Выберите поверхность для размещения ядра";
            }
            if (lastStatus != message) { statusText.text = message; lastStatus = message; }
        }

        static void SetActiveIfChanged(GameObject target, bool value)
        {
            if (target.activeSelf != value) target.SetActive(value);
        }
    }
}

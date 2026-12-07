using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;

namespace RiftDefense.AR
{
    [DisallowMultipleComponent]
    public sealed class ARScanDiagnostics : MonoBehaviour
    {
        [SerializeField] ARPlacementController placement;
        [SerializeField] Camera trackedCamera;
        [SerializeField] ARCameraManager cameraManager;
        [SerializeField] TMP_Text warningText;
        [SerializeField] GameObject warningPanel;
        [SerializeField] TMP_Text fpsText;
        readonly ARWarningFilter filter = new();
        readonly ARMotionMeasurements motion = new();
        Sensor enabledSensor;
        bool ownsSensor, hadTracking, accelerationInitialized;
        Vector3 filteredAcceleration;
        float nextSample, fpsTime, worstFrame;
        int frames;
        ARWarningCode lastDisplayed = (ARWarningCode)(-1);
        public ARWarningCode DisplayedWarning { get; private set; }
        public ARWarningCode RawWarning { get; private set; }
        public bool IsPhysicalPortrait { get; private set; }
        public float MeasuredFPS { get; private set; }
        public float WorstFrameMilliseconds { get; private set; }
        public float LinearSpeed => motion.LinearSpeed;
        public float AngularSpeed => motion.AngularSpeed;
        public string OrientationSensor { get; private set; } = "Unavailable";

        void OnEnable()
        {
            if (placement == null || trackedCamera == null || cameraManager == null || warningText == null || warningPanel == null || fpsText == null)
            { Debug.LogError("Rift Defense: diagnostic references incomplete.", this); enabled = false; return; }
            AcquireSensor();
            InputSystem.onDeviceChange += OnDeviceChange;
            nextSample = 0;
        }

        void OnDisable()
        {
            InputSystem.onDeviceChange -= OnDeviceChange;
            if (ownsSensor && enabledSensor != null && enabledSensor.added) InputSystem.DisableDevice(enabledSensor);
            enabledSensor = null; ownsSensor = false;
        }

        void OnDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is not Sensor) return;
            if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected || change == InputDeviceChange.Removed) AcquireSensor();
        }

        void AcquireSensor()
        {
            Sensor sensor = GravitySensor.current;
            if (sensor == null) sensor = Accelerometer.current;
            if (sensor == enabledSensor) return;
            if (ownsSensor && enabledSensor != null && enabledSensor.added) InputSystem.DisableDevice(enabledSensor);
            enabledSensor = sensor; ownsSensor = sensor != null && !sensor.enabled;
            accelerationInitialized = false;
            if (sensor != null)
            {
                if (ownsSensor)
                {
                    InputSystem.EnableDevice(sensor);
                    // Some providers/virtual devices do not expose rate control; native default remains valid.
                    sensor.samplingFrequency = 20f;
                }
                OrientationSensor = sensor is GravitySensor ? "GravitySensor raw axes" : "Accelerometer low-pass raw axes";
            }
            else OrientationSensor = "Unavailable";
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            frames++; fpsTime += dt; worstFrame = Mathf.Max(worstFrame, dt);
            if (fpsTime >= .75f)
            {
                MeasuredFPS = frames / fpsTime; WorstFrameMilliseconds = worstFrame * 1000f;
                fpsText.SetText("FPS: {0:1} | пик: {1:0} мс", MeasuredFPS, WorstFrameMilliseconds);
                frames = 0; fpsTime = worstFrame = 0;
            }
            if (Time.unscaledTime < nextSample) return;
            nextSample = Time.unscaledTime + .2f;
            Vector3 rawGravity = Vector3.zero;
            if (enabledSensor is GravitySensor gravity && gravity.added && gravity.enabled)
                rawGravity = gravity.gravity.ReadUnprocessedValue();
            else if (enabledSensor is Accelerometer accelerometer && accelerometer.added && accelerometer.enabled)
            {
                var acceleration = accelerometer.acceleration.ReadUnprocessedValue();
                filteredAcceleration = accelerationInitialized ? Vector3.Lerp(filteredAcceleration, acceleration, .35f) : acceleration;
                accelerationInitialized = true; rawGravity = filteredAcceleration;
            }
            IsPhysicalPortrait = ARDiagnosticPolicy.IsPhysicalPortrait(rawGravity);
            bool tracking = ARSession.state == ARSessionState.SessionTracking;
            motion.Update(tracking, trackedCamera.transform.position, trackedCamera.transform.rotation, Time.unscaledTime);
            bool permissionMissing = false;
#if UNITY_IOS && !UNITY_EDITOR
            permissionMissing = !Application.HasUserAuthorization(UserAuthorization.WebCam);
#elif UNITY_ANDROID && !UNITY_EDITOR
            permissionMissing = !UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera);
#endif
            RawWarning = ARDiagnosticPolicy.Evaluate(new ARDiagnosticSample
            {
                state = ARSession.state, reason = ARSession.notTrackingReason,
                portrait = IsPhysicalPortrait, permissionMissing = permissionMissing, hadTracking = hadTracking,
                scanning = placement.Stage == ARSetupStage.Scanning, suitableHorizontal = placement.SuitableHorizontalPlaneCount,
                stationary = motion.Stationary, fastMotion = motion.Fast
            });
            hadTracking |= tracking;
            DisplayedWarning = filter.Update(RawWarning, Time.unscaledTime);
            if (DisplayedWarning == lastDisplayed) return;
            lastDisplayed = DisplayedWarning;
            warningPanel.SetActive(DisplayedWarning != ARWarningCode.None);
            warningText.text = ARDiagnosticPolicy.Message(DisplayedWarning);
        }
    }
}

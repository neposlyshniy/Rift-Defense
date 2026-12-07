using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace RiftDefense.AR
{
    [DefaultExecutionOrder(-100)]
    public sealed class ARPerformanceSettings : MonoBehaviour
    {
        [SerializeField] ARSession session;
        [SerializeField] ARCameraManager cameraManager;
        bool cameraConfigured;
        bool cameraHasFrame;
        float nextConfigurationCheck;
        public string CameraConfiguration { get; private set; } = "Default / not running";

        void OnEnable() { if (cameraManager != null) cameraManager.frameReceived += OnCameraFrame; }
        void OnDisable() { if (cameraManager != null) cameraManager.frameReceived -= OnCameraFrame; }
        void OnCameraFrame(ARCameraFrameEventArgs args) => cameraHasFrame = true;

        void Awake()
        {
            QualitySettings.SetQualityLevel(0, true);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
            Screen.autorotateToPortrait = Screen.autorotateToPortraitUpsideDown = false;
            Screen.autorotateToLandscapeLeft = Screen.autorotateToLandscapeRight = true;
            Screen.orientation = ScreenOrientation.AutoRotation;
            if (session != null) session.matchFrameRateRequested = false;
        }

        void OnApplicationPause(bool paused)
        {
            if (!paused) { Application.targetFrameRate = 60; cameraConfigured = cameraHasFrame = false; nextConfigurationCheck = 0; }
        }

        void Update()
        {
            if (cameraConfigured || Time.unscaledTime < nextConfigurationCheck) return;
            nextConfigurationCheck = Time.unscaledTime + 1f;
            if (!cameraHasFrame || cameraManager == null || cameraManager.subsystem == null || !cameraManager.subsystem.running) return;
            cameraConfigured = true;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            // Observe only. Do not reconfigure the native camera or tracking session, including on resume.
            // The render-loop limit is independent of the provider's existing camera configuration.
            var current = cameraManager.currentConfiguration;
            CameraConfiguration = current.HasValue ? current.Value.ToString() : "Provider default; no configuration exposed";
            Debug.Log("Rift Defense: render target 60 FPS; camera " + CameraConfiguration, this);
#else
            CameraConfiguration = "Editor simulation; device configuration not selected";
#endif
        }
    }
}

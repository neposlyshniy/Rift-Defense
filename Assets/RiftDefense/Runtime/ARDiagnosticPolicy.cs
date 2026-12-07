using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RiftDefense.AR
{
    public enum ARWarningCode { None, NoHorizontal, Stationary, MeasuredFastMotion, Initializing, TrackingLost, InsufficientFeatures, ExcessiveMotion, InsufficientLight, CameraUnavailable, Portrait, Installing, Permission, Unsupported }

    public struct ARDiagnosticSample
    {
        public ARSessionState state;
        public NotTrackingReason reason;
        public bool permissionMissing, portrait, hadTracking, scanning, stationary, fastMotion;
        public int suitableHorizontal;
    }

    /// <summary>Pure decisions; native failure reasons are never inferred from timers or brightness guesses.</summary>
    public static class ARDiagnosticPolicy
    {
        public static ARWarningCode Evaluate(ARDiagnosticSample s)
        {
            if (s.state == ARSessionState.Unsupported) return ARWarningCode.Unsupported;
            if (s.permissionMissing) return ARWarningCode.Permission;
            if (s.portrait) return ARWarningCode.Portrait;
            if (s.state == ARSessionState.NeedsInstall || s.state == ARSessionState.Installing) return ARWarningCode.Installing;
            if (s.state != ARSessionState.SessionTracking)
            {
                switch (s.reason)
                {
                    case NotTrackingReason.CameraUnavailable: return ARWarningCode.CameraUnavailable;
                    case NotTrackingReason.InsufficientLight: return ARWarningCode.InsufficientLight;
                    case NotTrackingReason.ExcessiveMotion: return ARWarningCode.ExcessiveMotion;
                    case NotTrackingReason.InsufficientFeatures: return ARWarningCode.InsufficientFeatures;
                    case NotTrackingReason.Relocalizing: return ARWarningCode.TrackingLost;
                    case NotTrackingReason.Initializing: return ARWarningCode.Initializing;
                }
                return s.hadTracking ? ARWarningCode.TrackingLost : ARWarningCode.Initializing;
            }
            if (s.fastMotion) return ARWarningCode.MeasuredFastMotion;
            if (s.scanning && s.stationary) return ARWarningCode.Stationary;
            if (s.scanning && s.suitableHorizontal == 0) return ARWarningCode.NoHorizontal;
            return ARWarningCode.None;
        }

        public static int Priority(ARWarningCode code) => code switch
        {
            ARWarningCode.Unsupported => 140, ARWarningCode.Permission => 135,
            ARWarningCode.Portrait => 130, ARWarningCode.Installing => 125,
            ARWarningCode.CameraUnavailable => 120, ARWarningCode.InsufficientLight => 110,
            ARWarningCode.ExcessiveMotion => 105, ARWarningCode.InsufficientFeatures => 100,
            ARWarningCode.TrackingLost => 95, ARWarningCode.Initializing => 90,
            ARWarningCode.MeasuredFastMotion => 70, ARWarningCode.Stationary => 60,
            ARWarningCode.NoHorizontal => 50, _ => 0
        };

        public static string Message(ARWarningCode code) => code switch
        {
            ARWarningCode.Portrait => "Поверните телефон горизонтально",
            ARWarningCode.InsufficientLight => "Недостаточно света. Улучшите освещение комнаты",
            ARWarningCode.ExcessiveMotion or ARWarningCode.MeasuredFastMotion => "Перемещайте телефон медленнее",
            ARWarningCode.InsufficientFeatures => "Направьте камеру на более детализированную поверхность",
            ARWarningCode.TrackingLost => "Верните камеру к ранее обнаруженным поверхностям",
            ARWarningCode.Initializing => "Инициализация AR-системы…",
            ARWarningCode.NoHorizontal => "Направьте камеру на пол или стол",
            ARWarningCode.Stationary => "Медленно перемещайтесь, показывая поверхности с разных ракурсов",
            ARWarningCode.CameraUnavailable => "Камера недоступна. Вернитесь в приложение и закройте другие приложения камеры",
            ARWarningCode.Permission => "Разрешите доступ к камере в настройках приложения",
            ARWarningCode.Installing => InstallationMessage,
            ARWarningCode.Unsupported => UnsupportedMessage, _ => ""
        };

#if UNITY_IOS
        const string InstallationMessage = "ARKit недоступен. Проверьте поддержку устройства и версию iOS";
        const string UnsupportedMessage = "Устройство не поддерживает требуемый режим ARKit";
#else
        const string InstallationMessage = "Установите или обновите Google Play Services for AR";
        const string UnsupportedMessage = "Устройство не поддерживает ARCore";
#endif

        public static bool IsPhysicalPortrait(Vector3 rawGravity)
        {
            float magnitude = rawGravity.magnitude;
            if (magnitude < .2f || !float.IsFinite(magnitude)) return false;
            var direction = rawGravity / magnitude;
            // Raw device axes, not screen-compensated axes. Flat/face-up is deliberately unknown.
            float inPlaneGravity = Mathf.Sqrt(direction.x * direction.x + direction.y * direction.y);
            return inPlaneGravity > .25f && Mathf.Abs(direction.y) > Mathf.Abs(direction.x) * 1.35f;
        }
    }

    public sealed class ARWarningFilter
    {
        public ARWarningCode Displayed { get; private set; }
        ARWarningCode candidate;
        float candidateSince;

        public ARWarningCode Update(ARWarningCode raw, float now)
        {
            if (raw == Displayed) { candidate = raw; candidateSince = now; return Displayed; }
            if (raw != candidate) { candidate = raw; candidateSince = now; }
            float delay = raw == ARWarningCode.None ? .7f : ARDiagnosticPolicy.Priority(raw) > ARDiagnosticPolicy.Priority(Displayed) ? .35f : .9f;
            if (raw == ARWarningCode.Permission || raw == ARWarningCode.Unsupported) delay = 0f;
            if (now - candidateSince >= delay) Displayed = raw;
            return Displayed;
        }
    }

    /// <summary>Measured camera motion. A pose jump after tracking loss is not treated as fast movement.</summary>
    public sealed class ARMotionMeasurements
    {
        Vector3 previousPosition, travelOrigin;
        Quaternion previousRotation;
        float previousTime, lastTravelTime, fastSince = -1f;
        bool initialized;
        public bool Fast { get; private set; }
        public bool Stationary { get; private set; }
        public float LinearSpeed { get; private set; }
        public float AngularSpeed { get; private set; }

        public void Update(bool tracking, Vector3 position, Quaternion rotation, float now)
        {
            if (!tracking) { initialized = false; Fast = Stationary = false; return; }
            if (!initialized || now - previousTime > .8f)
            {
                previousPosition = travelOrigin = position; previousRotation = rotation;
                previousTime = lastTravelTime = now; fastSince = -1; initialized = true;
                Fast = Stationary = false; return;
            }
            float dt = now - previousTime;
            if (dt < .05f) return;
            LinearSpeed = Vector3.Distance(position, previousPosition) / dt;
            AngularSpeed = Quaternion.Angle(rotation, previousRotation) / dt;
            bool fast = LinearSpeed > 1.2f || AngularSpeed > 110f;
            if (!fast) fastSince = -1;
            else if (fastSince < 0) fastSince = now;
            Fast = fastSince >= 0 && now - fastSince >= .6f;
            if (Vector3.Distance(position, travelOrigin) >= .12f) { travelOrigin = position; lastTravelTime = now; }
            Stationary = now - lastTravelTime >= 5f;
            previousPosition = position; previousRotation = rotation; previousTime = now;
        }
    }
}

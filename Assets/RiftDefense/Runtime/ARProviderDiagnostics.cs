using System.Text;
using TMPro;
using RiftDefense.Game;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
#if UNITY_IOS
using UnityEngine.XR.ARKit;
#endif

namespace RiftDefense.AR
{
    /// <summary>Read-only native telemetry; never synthesizes planes or changes camera configuration.</summary>
    public sealed class ARProviderDiagnostics : MonoBehaviour
    {
        [SerializeField] RiftGame game;
        [SerializeField] ARCameraManager cameraManager;
        [SerializeField] ARScanDiagnostics diagnostics;
        [SerializeField] Button toggle;
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text label;
        readonly StringBuilder text = new(2048);
        float nextSample, nextLog, lastFrame = -1;
        int frames, previousFrames;
        bool expanded;
        public string Snapshot { get; private set; } = "AR ещё не запущен";

        void OnEnable()
        {
            if(game==null||cameraManager==null||diagnostics==null||toggle==null||panel==null||label==null)
            { Debug.LogError("Rift Defense: AR telemetry references incomplete",this); enabled=false; return; }
            toggle.onClick.AddListener(Toggle);
            cameraManager.frameReceived += OnFrame;
        }
        void OnDisable()
        {
            if(toggle!=null)toggle.onClick.RemoveListener(Toggle);
            if(cameraManager!=null)cameraManager.frameReceived-=OnFrame;
        }
        void OnFrame(ARCameraFrameEventArgs args) { frames++; lastFrame=Time.unscaledTime; }
        void Toggle() { expanded=!expanded; panel.SetActive(expanded); nextSample=0; }
        void OnApplicationPause(bool paused) { if(!paused){lastFrame=-1;nextSample=0;previousFrames=frames;} }

        void Update()
        {
            bool visible=RiftSettings.Diagnostics&&game.SessionVisible&&game.Phase!=RiftPhase.Settings;
            if(toggle.gameObject.activeSelf!=visible)toggle.gameObject.SetActive(visible);
            if(panel.activeSelf!=(visible&&expanded))panel.SetActive(visible&&expanded);
            if(!visible||Time.unscaledTime<nextSample)return;
            nextSample=Time.unscaledTime+.5f;
            int raw=0,tracking=0,limited=0,none=0,merged=0,invalid=0,horizontal=0,vertical=0,rendered=0;
            var manager=game.PlaneManager;
            foreach(var plane in manager.trackables)
            {
                raw++;
                if(plane.subsumedBy!=null){merged++;continue;}
                if(plane.trackingState==TrackingState.Tracking)tracking++;
                else if(plane.trackingState==TrackingState.Limited)limited++;else none++;
                if(ARPlaneGeometry.Area(plane.boundary)<=.0001f)invalid++;
                if(plane.alignment==PlaneAlignment.Vertical)vertical++;
                else if(plane.alignment==PlaneAlignment.HorizontalUp||plane.alignment==PlaneAlignment.HorizontalDown)horizontal++;
                if(plane.TryGetComponent<Renderer>(out var renderer)&&renderer.enabled&&!renderer.forceRenderingOff)rendered++;
            }
            string provider=manager.subsystem==null?"нет":manager.subsystem.subsystemDescriptor.id;
            text.Clear();
            text.Append("Провайдер: ").Append(provider).Append("\nСессия: ").Append(ARSession.state)
                .Append(" | причина: ").Append(ARSession.notTrackingReason);
#if UNITY_IOS
            var session=UnityEngine.XR.Management.XRGeneralSettings.Instance;
            if(session!=null&&session.Manager!=null&&session.Manager.activeLoader!=null)
            {
                var native=session.Manager.activeLoader.GetLoadedSubsystem<XRSessionSubsystem>() as ARKitSessionSubsystem;
                if(native!=null)text.Append("\nКарта ARKit: ").Append(native.worldMappingStatus).Append(" (не LiDAR)");
            }
#endif
            text.Append("\nПлоскости: ").Append(manager.enabled?"вкл":"выкл").Append(" / subsystem ").Append(manager.subsystem!=null&&manager.subsystem.running?"работает":"остановлен")
                .Append("\nРежим: ").Append(manager.requestedDetectionMode).Append(" → ").Append(manager.currentDetectionMode)
                .Append("\nОт провайдера: ").Append(raw).Append(" | H: ").Append(horizontal).Append(" | V: ").Append(vertical)
                .Append("\nTracking: ").Append(tracking).Append(" | Limited: ").Append(limited).Append(" | None: ").Append(none)
                .Append("\nОбъединены: ").Append(merged).Append(" | без polygon: ").Append(invalid)
                .Append("\nПод ядро: ").Append(game.Placement.SuitableHorizontalPlaneCount).Append(" | сеток: ").Append(rendered)
                .Append(ARPlanePresentation.VisualizationEnabled?" (вкл)":" (скрыты игроком)")
                .Append("\nКамера: ").Append(cameraManager.subsystem!=null&&cameraManager.subsystem.running?"работает":"остановлена")
                .Append(" | кадров/выборку: ").Append(frames-previousFrames)
                .Append(" | возраст: ").Append(lastFrame<0?"нет кадра":(Time.unscaledTime-lastFrame).ToString("F1")+"с")
                .Append("\nFPS: ").Append(diagnostics.MeasuredFPS.ToString("F1")).Append(" / цель ").Append(Application.targetFrameRate)
                .Append(" | пик: ").Append(diagnostics.WorstFrameMilliseconds.ToString("F1")).Append(" мс")
                .Append("\nUnity RAM: ").Append((Profiler.GetTotalAllocatedMemoryLong()/1048576f).ToString("F0"))
                .Append(" МБ | managed: ").Append((Profiler.GetMonoUsedSizeLong()/1048576f).ToString("F0")).Append(" МБ")
                .Append("\nGPU: ").Append(SystemInfo.graphicsDeviceType).Append(" | качество: ").Append(RiftSettings.Quality+1)
                .Append("\nРазмер: ").Append(Screen.width).Append('×').Append(Screen.height).Append(" | Safe Area: ").Append(Screen.safeArea)
                .Append("\nПричины состояния — данные провайдера; RAM только Unity.");
            Snapshot=text.ToString();previousFrames=frames;
            if(expanded)label.text=Snapshot;
            // Sparse logs provide evidence when a phone receives no planes at all.
            if(game.Phase==RiftPhase.ARSetup&&Time.unscaledTime>=nextLog)
            {nextLog=Time.unscaledTime+10;Debug.Log("Rift AR telemetry\n"+Snapshot,this);}
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using RiftDefense.AR;
using RiftDefense.Game;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARCore;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RiftDefense.Editor
{
    public static class RiftARBuild
    {
        public const string ScenePath = "Assets/Scenes/SampleScene.unity";
        public const string ApkPath = "Builds/Android/RiftDefense-AR-Test.apk";
        public static string LastBuildResult { get; private set; } = "Not started";

        public static string[] ValidateConfiguration(BuildTarget target = BuildTarget.Android)
        {
            var errors = new List<string>();
            ValidateGame(errors);
            if (PlayerSettings.productName != "Rift Defense" || new DirectoryInfo(Application.dataPath).Parent.Name != "Rift Defense")
                errors.Add("This setup belongs exclusively to the Rift Defense project.");
            if (EditorUserBuildSettings.activeBuildTarget != target) errors.Add("Active build target must be " + target + ".");
            if (target == BuildTarget.Android)
            {
            if (PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) != ScriptingImplementation.IL2CPP) errors.Add("IL2CPP is required.");
            if (PlayerSettings.Android.targetArchitectures != AndroidArchitecture.ARM64) errors.Add("Use ARM64 for this test APK.");
            if ((int)PlayerSettings.Android.minSdkVersion < 26) errors.Add("Minimum API level must be at least 26.");
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation || !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight || PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown) errors.Add("Use autorotation restricted to both landscape orientations.");
            if (!PlayerSettings.GetGraphicsAPIs(BuildTarget.Android).SequenceEqual(new[] { GraphicsDeviceType.OpenGLES3 })) errors.Add("Use OpenGLES3 for this AR test.");
            if (PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) == "com.unity.template.ar_mobile") errors.Add("Replace the template application identifier.");
            var settings = ARCoreSettings.currentSettings;
            if (settings == null || settings.requirement != ARCoreSettings.Requirement.Required) errors.Add("ARCore must be Required.");
            var xr = XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Android);
            if (xr == null || !xr.InitManagerOnStart || xr.Manager == null || !xr.Manager.activeLoaders.Any(x => x != null && x.GetType().Name == "ARCoreLoader")) errors.Add("Android ARCore loader must initialize at startup.");
            }
            if (PlayerSettings.defaultInterfaceOrientation != UIOrientation.AutoRotation || !PlayerSettings.allowedAutorotateToLandscapeLeft || !PlayerSettings.allowedAutorotateToLandscapeRight || PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown) errors.Add("Use autorotation restricted to both landscape orientations.");
            var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).ToArray();
            if (scenes.Length != 1 || scenes[0].path != ScenePath) errors.Add("Only the AR test scene should be enabled for this milestone.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath) errors.Add("Open SampleScene before validating or building the AR test.");
            if (scene.isDirty) errors.Add("Save the AR test scene before building.");
            if (UnityEngine.Object.FindObjectsByType<ARSession>(FindObjectsInactive.Include,FindObjectsSortMode.None).Length != 1) errors.Add("Exactly one active AR Session is required.");
            var origin = UnityEngine.Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Include);
            var planes = UnityEngine.Object.FindFirstObjectByType<ARPlaneManager>(FindObjectsInactive.Include);
            var raycasts = UnityEngine.Object.FindFirstObjectByType<ARRaycastManager>(FindObjectsInactive.Include);
            var anchors = UnityEngine.Object.FindFirstObjectByType<ARAnchorManager>(FindObjectsInactive.Include);
            var placement = UnityEngine.Object.FindFirstObjectByType<ARPlacementController>(FindObjectsInactive.Include);
            if (origin == null || origin.Camera == null) errors.Add("XR Origin needs its AR camera.");
            if (planes == null || planes.requestedDetectionMode != (PlaneDetectionMode.Horizontal | PlaneDetectionMode.Vertical)) errors.Add("Enable horizontal and vertical plane detection.");
            if (planes == null || planes.planePrefab == null) errors.Add("Missing plane visualization prefab.");
            else
            {
                var renderer = planes.planePrefab.GetComponent<MeshRenderer>();
                if (planes.planePrefab.GetComponent<ARPlaneMeshVisualizer>() == null || renderer == null || renderer.sharedMaterial == null || renderer.sharedMaterial.shader.name != "Rift Defense/AR Surface Grid") errors.Add("Plane prefab must use the AR mesh visualizer and surface-grid material.");
                if (renderer != null && renderer.sharedMaterial != null && ShaderUtil.ShaderHasError(renderer.sharedMaterial.shader)) errors.Add("Surface-grid shader has errors.");
            }
            if (raycasts == null || anchors == null || planes == null || anchors.gameObject != planes.gameObject || raycasts.gameObject != planes.gameObject) errors.Add("Plane, raycast and anchor managers must share the XR Origin.");
            if (placement == null || !placement.enabled) errors.Add("Missing AR placement controller.");
            else
            {
                var serialized = new SerializedObject(placement);
                foreach (var field in new[] { "planeManager", "raycastManager", "anchorManager", "cameraManager", "arCamera", "testObjectPrefab", "statusText", "stageText", "planeCountText", "confirmPlacementButton", "diagnostics" })
                    if (serialized.FindProperty(field)?.objectReferenceValue == null) errors.Add("Placement reference missing: " + field);
            }
            var camera = origin == null ? null : origin.Camera;
            var diagnostics = UnityEngine.Object.FindFirstObjectByType<ARScanDiagnostics>(FindObjectsInactive.Include);
            if (diagnostics == null) errors.Add("Missing live AR diagnostics.");
            else
            {
                var ds = new SerializedObject(diagnostics);
                foreach (var field in new[] { "placement", "trackedCamera", "cameraManager", "warningText", "warningPanel", "fpsText" })
                    if (ds.FindProperty(field)?.objectReferenceValue == null) errors.Add("Diagnostic reference missing: " + field);
            }
            if (UnityEngine.Object.FindFirstObjectByType<ARPerformanceSettings>(FindObjectsInactive.Include) == null) errors.Add("Missing 60 FPS runtime configuration.");
            if (origin != null && (origin.transform.lossyScale - Vector3.one).sqrMagnitude > 0.000001f) errors.Add("XR Origin must use meter scale (1,1,1).");
            if (planes != null && planes.planePrefab != null)
            {
                var prefab = planes.planePrefab;
                if (prefab.transform.localPosition.sqrMagnitude > 0.000001f || Quaternion.Angle(prefab.transform.localRotation, Quaternion.identity) > 0.01f || (prefab.transform.localScale-Vector3.one).sqrMagnitude > 0.000001f) errors.Add("Plane prefab transform must be identity.");
                if (prefab.GetComponent<ARPlanePresentation>() == null) errors.Add("Missing alignment/visibility presentation on plane prefab.");
                if (prefab.GetComponents<MonoBehaviour>().Any(x => x != null && x.GetType().Name == "ARFeatheredPlaneMeshVisualizer")) errors.Add("Legacy center-vertex feathering is incompatible with the AR Foundation 6.5 boundary mesh.");
                var visualizer = prefab.GetComponent<ARPlaneMeshVisualizer>();
                if (visualizer != null && (!visualizer.hideSubsumed || visualizer.trackingStateVisibilityThreshold != TrackingState.Limited)) errors.Add("Show native Limited/Tracking planes while scanning; hide subsumed planes.");
            }
            if (camera != null)
            {
                if (!camera.CompareTag("MainCamera") || camera.GetComponent<ARCameraManager>() == null || camera.GetComponent<ARCameraBackground>() == null || camera.GetComponent<TrackedPoseDriver>() == null) errors.Add("AR camera is missing a required component or MainCamera tag.");
                if (camera.nearClipPlane > 0.1f) errors.Add("AR camera near clipping plane is too far away.");
            }
            var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            if (pipeline == null) errors.Add("Expected the template Universal Render Pipeline.");
            else
            {
                var serializedPipeline = new SerializedObject(pipeline);
                var renderers = serializedPipeline.FindProperty("m_RendererDataList");
                int index = serializedPipeline.FindProperty("m_DefaultRendererIndex").intValue;
                var renderer = renderers.GetArrayElementAtIndex(index).objectReferenceValue as ScriptableRendererData;
                if (renderer == null || !renderer.rendererFeatures.Any(x => x != null && x.isActive && x.GetType().Name == "ARBackgroundRendererFeature")) errors.Add("The active URP renderer needs an enabled ARBackgroundRendererFeature.");
            }
            foreach (var root in scene.GetRootGameObjects())
                foreach (var transform in root.GetComponentsInChildren<Transform>(true))
                    if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(transform.gameObject) > 0) errors.Add("Missing script: " + transform.name);
            return errors.ToArray();
        }

        [MenuItem("Rift Defense/AR/Validate Android Setup")]
        public static void ValidateMenu()
        {
            var errors = ValidateConfiguration();
            if (errors.Length == 0) Debug.Log("Rift Defense AR: Android configuration validation passed.");
            else foreach (var error in errors) Debug.LogError("Rift Defense AR: " + error);
        }

        static void ValidateGame(List<string> errors)
        {
            var game=UnityEngine.Object.FindFirstObjectByType<RiftGame>(FindObjectsInactive.Include);
            if(game==null||!game.enabled){errors.Add("Missing enabled Rift Defense game host.");return;}
            var data=new SerializedObject(game);
            foreach(var field in new[]{"catalog","placement","diagnostics","arCamera","menuCamera","sessionRoot","rigRoot","placementRoot","legacyUI","scanPanel","menuStage","session","planeManager","raycastManager","anchorManager","hud"})
                if(data.FindProperty(field)?.objectReferenceValue==null)errors.Add("Missing game reference: "+field);
            foreach(var field in new[]{"sessionRoot","rigRoot","placementRoot","legacyUI"})
            {var go=data.FindProperty(field)?.objectReferenceValue as GameObject;if(go!=null&&go.activeSelf)errors.Add("AR must start after the menu button: "+field);}
            var catalog=game.Catalog;
            if(catalog==null||catalog.balance==null){errors.Add("Missing game catalog/balance.");return;}
            if(catalog.balance.waves==null||catalog.balance.waves.Length!=5)errors.Add("Expected five complete waves.");
            if(catalog.enemies==null||catalog.enemies.Length!=4||catalog.enemies.Any(x=>x==null))errors.Add("Expected three enemy types and boss prefabs.");
            if(catalog.turrets==null||catalog.turrets.Length!=3||catalog.turrets.Any(x=>x==null))errors.Add("Expected three turret prefabs.");
            if(new[]{catalog.core,catalog.blaster,catalog.portal,catalog.projectile,catalog.effect}.Any(x=>x==null))errors.Add("Missing core, blaster, portal, projectile or effects prefab.");
            if(catalog.core!=null&&catalog.core.GetComponent<RiftEntity>()==null)errors.Add("Core must have working health.");
            if(new[]{catalog.preparationMusic,catalog.bossMusic,catalog.repairSound}.Any(x=>x==null))errors.Add("Missing 0.5.0 phase music/repair audio.");
            if(catalog.musicGroup==null||catalog.effectsGroup==null)errors.Add("Missing Music/Effects AudioMixer routing.");
            if(game.HUD==null)errors.Add("Missing game HUD.");
            else
            {
                var hud=new SerializedObject(game.HUD);var it=hud.GetIterator();
                if(it.NextVisible(true))do{if(it.propertyType==SerializedPropertyType.ObjectReference&&it.name!="m_Script"&&it.objectReferenceValue==null)errors.Add("Missing HUD reference: "+it.propertyPath);}while(it.NextVisible(true));
            }
        }

        [MenuItem("Rift Defense/AR/Build Test APK")]
        public static void BuildTestApk()
        {
            var errors = ValidateConfiguration();
            if (errors.Length > 0) throw new BuildFailedException(string.Join("\n", errors));
            Directory.CreateDirectory("Builds/Android");
            EditorUserBuildSettings.buildAppBundle = false;
            LastBuildResult = "Building";
            try
            {
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { ScenePath },
                    locationPathName = ApkPath,
                    target = BuildTarget.Android,
                    // Device performance tests should not pay Development/profiler instrumentation overhead.
                    options = BuildOptions.None
                });
                var result = new TestBuildResult
                {
                    result = report.summary.result.ToString(),
                    errors = (int)report.summary.totalErrors,
                    warnings = (int)report.summary.totalWarnings,
                    outputPath = report.summary.outputPath,
                    apkSizeBytes = File.Exists(report.summary.outputPath) ? new FileInfo(report.summary.outputPath).Length : 0,
                    totalBuildSizeBytes = report.summary.totalSize,
                    messages = report.steps.SelectMany(x => x.messages).Where(x => x.type == LogType.Error || x.type == LogType.Exception).Select(x => x.content).ToArray(),
                    warningMessages = report.steps.SelectMany(x => x.messages).Where(x => x.type == LogType.Warning).Select(x => x.content).ToArray()
                };
                LastBuildResult = JsonUtility.ToJson(result, true);
                File.WriteAllText("Builds/Android/build-result.json", LastBuildResult);
                if (report.summary.result != BuildResult.Succeeded) throw new BuildFailedException(LastBuildResult);
            }
            catch (Exception exception)
            {
                LastBuildResult = "Failed: " + exception.Message;
                throw;
            }
        }

        [Serializable]
        class TestBuildResult
        {
            public string result;
            public int errors;
            public int warnings;
            public string outputPath;
            public long apkSizeBytes;
            public ulong totalBuildSizeBytes;
            public string[] messages;
            public string[] warningMessages;
        }
    }

    public sealed class RiftARBuildValidation : IPreprocessBuildWithReport, IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            var errors = RiftARBuild.ValidateConfiguration();
            if (errors.Length > 0) throw new BuildFailedException(string.Join("\n", errors));
        }

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var document = new XmlDocument();
            document.Load(Path.Combine(path, "src/main/AndroidManifest.xml"));
            var ns = new XmlNamespaceManager(document.NameTable);
            ns.AddNamespace("android", "http://schemas.android.com/apk/res/android");
            if (document.SelectSingleNode("/manifest/uses-permission[@android:name='android.permission.CAMERA']", ns) == null)
                throw new BuildFailedException("ARCore did not add Android CAMERA permission.");
            if (document.SelectSingleNode("/manifest/uses-feature[@android:name='android.hardware.camera.ar' and @android:required='true']", ns) == null)
                throw new BuildFailedException("ARCore Required camera feature is missing from the generated manifest.");
            if (document.SelectSingleNode("/manifest/application/meta-data[@android:name='com.google.ar.core' and @android:value='required']", ns) == null)
                throw new BuildFailedException("ARCore Required metadata is missing from the generated manifest.");
        }
    }
}

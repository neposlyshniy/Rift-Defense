using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.ARKit;
using UnityEditor.XR.Management;
using UnityEngine;
using UnityEngine.Rendering;
#if UNITY_IOS
using UnityEditor.iOS.Xcode;
#endif

namespace RiftDefense.Editor
{
    public static class RiftIOSBuild
    {
        public const string ExportPath="Builds/iOS/Xcode";
        public const string IpaPath="Builds/iOS/RiftDefense.ipa";

        public static string[] ValidateConfiguration()
        {
            var errors=RiftARBuild.ValidateConfiguration(BuildTarget.iOS).ToList();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.iOS,BuildTarget.iOS))errors.Add("Install iOS Build Support for Unity 6000.3.17f1.");
            if(PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.iOS)!="com.riftdefense.game")errors.Add("Set iOS application identifier to com.riftdefense.game.");
            if(PlayerSettings.GetScriptingBackend(NamedBuildTarget.iOS)!=ScriptingImplementation.IL2CPP||PlayerSettings.GetArchitecture(NamedBuildTarget.iOS)!=1)errors.Add("Use IL2CPP ARM64 for iPhone.");
            if(!PlayerSettings.GetGraphicsAPIs(BuildTarget.iOS).SequenceEqual(new[]{GraphicsDeviceType.Metal}))errors.Add("Use Metal on iOS.");
            if(string.IsNullOrWhiteSpace(PlayerSettings.iOS.cameraUsageDescription))errors.Add("Camera usage description is required.");
            if(PlayerSettings.iOS.targetDevice!=iOSTargetDevice.iPhoneOnly)errors.Add("This test export is configured for iPhone.");
            var xr=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.iOS);
            if(xr==null||!xr.InitManagerOnStart||xr.Manager==null||!xr.Manager.activeLoaders.Any(x=>x!=null&&x.GetType().Name=="ARKitLoader"))errors.Add("Enable ARKit loader for iOS.");
            var arkit=ARKitSettings.currentSettings;
            if(arkit==null||arkit.requirement!=ARKitSettings.Requirement.Required||arkit.faceTracking)errors.Add("Use required world-tracking ARKit without face tracking.");
            return errors.ToArray();
        }

        [MenuItem("Rift Defense/iOS/Validate Setup")]
        public static void ValidateMenu()
        {
            var errors=ValidateConfiguration();
            if(errors.Length>0)throw new BuildFailedException(string.Join("\n",errors));
            Debug.Log("Rift Defense: iOS ARKit configuration passed.");
        }

        [MenuItem("Rift Defense/iOS/Export Xcode Project")]
        public static void Export()
        {
            var errors=ValidateConfiguration();
            if(errors.Length>0)throw new BuildFailedException(string.Join("\n",errors));
            Directory.CreateDirectory("Builds/iOS");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{RiftARBuild.ScenePath},locationPathName=ExportPath,target=BuildTarget.iOS,options=BuildOptions.None });
            var result=new IOSExportResult {
                result=report.summary.result.ToString(),errors=report.summary.totalErrors,warnings=report.summary.totalWarnings,
                output=report.summary.outputPath,version=PlayerSettings.bundleVersion,
                messages=report.steps.SelectMany(x=>x.messages).Where(x=>x.type==LogType.Error||x.type==LogType.Exception||x.type==LogType.Warning).Select(x=>x.content).Distinct().ToArray()
            };
            File.WriteAllText("Builds/iOS/export-result.json",JsonUtility.ToJson(result,true));
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("iOS export failed; see Builds/iOS/export-result.json.");
            // This is an Xcode export, never claim that a Windows export is a compiled IPA.
            Debug.Log("Rift Defense: Xcode export ready. macOS/Xcode compilation is still required: "+ExportPath);
        }
        [Serializable] class IOSExportResult {public string result,output,version;public int errors,warnings;public string[] messages;}
    }

    public sealed class RiftIOSValidation : IPreprocessBuildWithReport, IPostprocessBuildWithReport
    {
        public int callbackOrder=>2000;
        public void OnPreprocessBuild(BuildReport report)
        {
            if(report.summary.platform!=BuildTarget.iOS)return;
            var errors=RiftIOSBuild.ValidateConfiguration();
            if(errors.Length>0)throw new BuildFailedException(string.Join("\n",errors));
        }
        public void OnPostprocessBuild(BuildReport report)
        {
#if UNITY_IOS
            if(report.summary.platform!=BuildTarget.iOS)return;
            string root=report.summary.outputPath;
            var plist=new PlistDocument();string info=Path.Combine(root,"Info.plist");plist.ReadFromFile(info);
            plist.root.SetString("NSCameraUsageDescription",PlayerSettings.iOS.cameraUsageDescription);
            plist.root.SetBoolean("UIRequiresFullScreen",true);
            var orientations=plist.root.CreateArray("UISupportedInterfaceOrientations");
            orientations.AddString("UIInterfaceOrientationLandscapeLeft");orientations.AddString("UIInterfaceOrientationLandscapeRight");
            File.WriteAllText(info,plist.WriteToString());
            string projectPath=PBXProject.GetPBXProjectPath(root);var project=new PBXProject();project.ReadFromFile(projectPath);
            foreach(var target in new[]{project.GetUnityMainTargetGuid(),project.GetUnityFrameworkTargetGuid()})
            {
                project.SetBuildProperty(target,"ENABLE_BITCODE","NO");
                project.SetBuildProperty(target,"SUPPORTED_PLATFORMS","iphoneos");
            }
            project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(),"AVFoundation.framework",false);
            project.WriteToFile(projectPath);
#endif
        }
    }
}

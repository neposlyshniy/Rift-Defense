using UnityEngine;
using UnityEngine.Rendering.Universal;
namespace RiftDefense.Game
{
    public static class RiftSettings
    {
        public static float Master {get;private set;}=.8f;
        public static bool Diagnostics {get;private set;}
        public static void PreviewMaster(float value){Master=Mathf.Clamp01(value);}
        public static void SetDiagnostics(bool value){Diagnostics=value;}
        public static float Music {get;private set;}=.35f;
        public static float Effects {get;private set;}=.8f;
        public static int Quality {get;private set;}
        public static RiftDifficulty Difficulty {get;private set;}=RiftDifficulty.Normal;
        public static void SelectDifficulty(RiftDifficulty value){Difficulty=(RiftDifficulty)Mathf.Clamp((int)value,0,2);PlayerPrefs.SetInt("rift.difficulty",(int)Difficulty);PlayerPrefs.Save();}
        public static void PreviewVolume(float music,float effects){Music=Mathf.Clamp01(music);Effects=Mathf.Clamp01(effects);}
        public static void Load(){Difficulty=(RiftDifficulty)Mathf.Clamp(PlayerPrefs.GetInt("rift.difficulty",1),0,2);Master=Mathf.Clamp01(PlayerPrefs.GetFloat("rift.master",.8f));Diagnostics=PlayerPrefs.GetInt("rift.diagnostics",0)==1;Music=Mathf.Clamp01(PlayerPrefs.GetFloat("rift.music",.35f));Effects=Mathf.Clamp01(PlayerPrefs.GetFloat("rift.sfx",.8f));Quality=Mathf.Clamp(PlayerPrefs.GetInt("rift.quality",0),0,2);Apply();}
        public static void Save(float music,float effects,int quality)
        {
            Music=Mathf.Clamp01(music);Effects=Mathf.Clamp01(effects);Quality=Mathf.Clamp(quality,0,2);
            PlayerPrefs.SetFloat("rift.master",Master);PlayerPrefs.SetInt("rift.diagnostics",Diagnostics?1:0);PlayerPrefs.SetFloat("rift.music",Music);PlayerPrefs.SetFloat("rift.sfx",Effects);PlayerPrefs.SetInt("rift.quality",Quality);PlayerPrefs.Save();Apply();
        }
        public static void Apply()
        {
            QualitySettings.SetQualityLevel(Quality,true);QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
            foreach(var camera in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                camera.allowMSAA=Quality>0;
                if(camera.TryGetComponent<UniversalAdditionalCameraData>(out var extra))extra.renderShadows=Quality==2;
            }
            foreach(var light in Object.FindObjectsByType<Light>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                if(light.type==LightType.Directional)light.shadows=Quality==2?LightShadows.Hard:LightShadows.None;
        }
    }
}


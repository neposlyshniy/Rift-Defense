using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using RiftDefense.Game;
namespace RiftDefense.Editor
{
 public static class RiftAudio050
 {
  const string Root="Assets/RiftDefense/Game/Audio050/";
  static AudioClip Clip(string relative){var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(Root+relative);if(clip==null||clip.samples==0)throw new Exception("Missing audio "+relative);return clip;}
  public static void Configure(RiftCatalog c)
  {
   var m=AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/RiftDefense/Game/Audio/RiftDefenseMix.mixer");if(m==null)throw new Exception("RiftDefenseMix absent");
   var groups=m.FindMatchingGroups("");var music=groups.SingleOrDefault(g=>g.name=="Music");var effects=groups.SingleOrDefault(g=>g.name=="Effects");var master=groups.SingleOrDefault(g=>g.name=="Master");if(music==null||effects==null||master==null)throw new Exception("Create Master/Music/Effects groups first");
   var so=new SerializedObject(m);var exposed=so.FindProperty("m_ExposedParameters");if(exposed==null)throw new Exception("Mixer parameter schema missing");exposed.arraySize=3;var ordered=new[]{master,music,effects};
   for(int i=0;i<3;i++){var e=exposed.GetArrayElementAtIndex(i);var name=e.FindPropertyRelative("name");var guid=e.FindPropertyRelative("guid");if(name==null||guid==null)throw new Exception("Mixer exposed parameter schema changed");name.stringValue=ordered[i].name;var gso=new SerializedObject(ordered[i]);for(int k=0;k<4;k++){var src=gso.FindProperty("m_Volume.data["+k+"]");var dst=guid.FindPropertyRelative("data["+k+"]");if(src==null||dst==null)throw new Exception("Volume GUID schema missing");dst.uintValue=src.uintValue;}}
   so.ApplyModifiedProperties();EditorUtility.SetDirty(m);AssetDatabase.SaveAssetIfDirty(m);c.musicGroup=music;c.effectsGroup=effects;
   foreach(string guid in AssetDatabase.FindAssets("t:AudioClip",new[]{Root.TrimEnd('/')}))
   {
    string path=AssetDatabase.GUIDToAssetPath(guid);var importer=AssetImporter.GetAtPath(path) as AudioImporter;if(importer==null)throw new Exception("Audio importer absent "+path);bool isMusic=!path.Contains("/Interface/")&&!path.Contains("/SciFi/");importer.forceToMono=!isMusic;importer.loadInBackground=isMusic;var settings=importer.defaultSampleSettings;settings.preloadAudioData=!isMusic;settings.loadType=isMusic?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=isMusic?.65f:.7f;settings.sampleRateSetting=AudioSampleRateSetting.OverrideSampleRate;settings.sampleRateOverride=isMusic?44100u:22050u;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
   }
   c.menuMusic=Clip("Menu.ogg");c.preparationMusic=Clip("Preparation.wav");c.battleMusic=Clip("Combat.ogg");c.bossMusic=Clip("Boss.wav");c.uiClick=Clip("Interface/click_003.ogg");c.build=Clip("Interface/maximize_004.ogg");c.upgrade=Clip("Interface/confirmation_002.ogg");c.repairSound=Clip("Interface/drop_004.ogg");c.waveStart=Clip("Interface/open_002.ogg");c.waveEnd=Clip("Interface/close_002.ogg");c.victory=Clip("Interface/confirmation_004.ogg");c.defeat=Clip("Interface/error_003.ogg");
   c.shot=Clip("SciFi/laserSmall_002.ogg");c.machinegun=Clip("SciFi/laserRetro_002.ogg");c.laser=Clip("SciFi/laserLarge_003.ogg");c.rocket=Clip("SciFi/lowFrequency_explosion_001.ogg");c.reload=Clip("SciFi/doorClose_001.ogg");c.impact=Clip("SciFi/impactMetal_002.ogg");c.explosion=Clip("SciFi/explosionCrunch_003.ogg");c.portalOpen=Clip("SciFi/forceField_002.ogg");c.portalClose=Clip("SciFi/doorOpen_002.ogg");c.coreHum=Clip("SciFi/spaceEngineLow_002.ogg");c.coreDamage=c.impact;
   EditorUtility.SetDirty(c);AssetDatabase.SaveAssetIfDirty(c);
  }
 }
}

using System.Collections.Generic;
using UnityEngine;
namespace RiftDefense.Game
{
 public sealed class RiftAudio : MonoBehaviour
 {
  AudioSource[] voices,music;AudioSource hum;RiftGame game;int nextVoice,activeMusic;AudioClip desired;
  readonly Dictionary<AudioClip,float> lastPlayed=new();float crossfade=1,lastClick=-1;float lastMaster=-1,lastMusic=-1,fxGain=1,lastFxDb=float.NaN,duck=1;
  public const float EffectsPeakBudget=.9f,MasterHeadroomDb=-9;
  public float EffectsGain=>fxGain;
  public int PlayedSounds {get;private set;}public int SuppressedSounds {get;private set;}
  public void Initialize(RiftGame owner)
  {
   game=owner;gameObject.AddComponent<AudioListener>();voices=new AudioSource[12];music=new AudioSource[2];
   var root=new GameObject("World audio voices");root.transform.SetParent(game.transform,false);
   for(int i=0;i<voices.Length;i++){var obj=new GameObject("Voice "+i);obj.transform.SetParent(root.transform,false);var s=voices[i]=obj.AddComponent<AudioSource>();s.playOnAwake=false;s.rolloffMode=AudioRolloffMode.Linear;s.minDistance=.5f;s.maxDistance=7;s.dopplerLevel=0;s.outputAudioMixerGroup=game.Catalog.effectsGroup;}
   for(int i=0;i<2;i++){var obj=new GameObject("Music crossfade "+i);obj.transform.SetParent(transform,false);var s=music[i]=obj.AddComponent<AudioSource>();s.loop=false;s.playOnAwake=false;s.spatialBlend=0;s.priority=32;s.volume=0;s.outputAudioMixerGroup=game.Catalog.musicGroup;}
   var humObj=new GameObject("Core emitter");humObj.transform.SetParent(root.transform,false);hum=humObj.AddComponent<AudioSource>();hum.volume=.018f;hum.loop=true;hum.playOnAwake=false;hum.spatialBlend=1;hum.minDistance=.3f;hum.maxDistance=5;hum.rolloffMode=AudioRolloffMode.Linear;hum.dopplerLevel=0;hum.clip=game.Catalog.coreHum;hum.outputAudioMixerGroup=game.Catalog.effectsGroup;
   SetMusic(false);
  }
  public void Play(AudioClip clip,Vector3 position,float volume=1,bool spatial=true,float pitch=1)
  {
   if(clip==null||voices==null)return;
   if(lastPlayed.TryGetValue(clip,out var last)&&Time.unscaledTime-last<.055f){SuppressedSounds++;return;}lastPlayed[clip]=Time.unscaledTime;
   AudioSource source=null;for(int i=0;i<voices.Length;i++){var s=voices[(nextVoice+i)%voices.Length];if(!s.isPlaying){source=s;break;}}
   if(source==null){SuppressedSounds++;return;}nextVoice=(nextVoice+1)%voices.Length;
   source.transform.position=position;source.spatialBlend=spatial?1:0;source.pitch=Mathf.Clamp(pitch,.5f,2);source.volume=Mathf.Clamp01(volume);source.clip=clip;UpdateEffectsBus(source.volume,true);source.Play();PlayedSounds++;
  }
  public void UI(){if(Time.unscaledTime-lastClick<.065f)return;lastClick=Time.unscaledTime;Play(game.Catalog.uiClick,Vector3.zero,.36f,false);}
  public void SetMusic(bool battle){SwitchMusic(battle?game.Catalog.preparationMusic:game.Catalog.menuMusic);}
  void SwitchMusic(AudioClip clip,bool force=false)
  {
   if(music==null||clip==desired&&!force)return;desired=clip;activeMusic=1-activeMusic;music[activeMusic].Stop();music[activeMusic].clip=clip;music[activeMusic].volume=0;if(clip!=null)music[activeMusic].Play();crossfade=0;
  }
  public void SetHum(bool value){if(hum==null)return;if(value&&!hum.isPlaying&&hum.clip!=null)hum.Play();else if(!value)hum.Stop();}
  void LateUpdate()
  {
   if(game==null||music==null)return;
   var phase=game.Phase;
   if(phase==RiftPhase.Menu||phase==RiftPhase.Difficulty||phase==RiftPhase.Settings&&!game.SessionVisible)SwitchMusic(game.Catalog.menuMusic);
   else if(phase==RiftPhase.ARSetup||phase==RiftPhase.Preparation)SwitchMusic(game.Catalog.preparationMusic);
   else if(phase==RiftPhase.Wave)SwitchMusic(game.Wave==5?game.Catalog.bossMusic:game.Catalog.battleMusic);
   if(desired!=null&&crossfade>=1&&music[activeMusic].isPlaying&&music[activeMusic].time>=desired.length-1.6f)SwitchMusic(desired,true);
   var mixer=game.Catalog.musicGroup.audioMixer;
   if(lastMaster!=RiftSettings.Master||lastMusic!=RiftSettings.Music){lastMaster=RiftSettings.Master;lastMusic=RiftSettings.Music;mixer.SetFloat("Master",Mathf.Max(-80,Db(lastMaster)+MasterHeadroomDb));mixer.SetFloat("Music",Db(lastMusic));}
   UpdateEffectsBus();
   crossfade=Mathf.MoveTowards(crossfade,1,Time.unscaledDeltaTime/1.5f);duck=Mathf.Lerp(duck,phase==RiftPhase.Paused||phase==RiftPhase.Settings?.6f:1,1-Mathf.Exp(-8*Time.unscaledDeltaTime));
   music[activeMusic].volume=MusicGain(music[activeMusic].clip)*duck*crossfade;music[1-activeMusic].volume=MusicGain(music[1-activeMusic].clip)*duck*(1-crossfade);if(crossfade>=1&&music[1-activeMusic].isPlaying)music[1-activeMusic].Stop();
   hum.volume=.018f;if(game.Core!=null)hum.transform.position=game.Core.Aim;
   if(game.ARCamera!=null&&game.SessionVisible)transform.position=game.ARCamera.transform.position;
  }
  float MusicGain(AudioClip clip)
  {
   // Match the measured source loudness; keep the boss slightly more present.
   return clip==game.Catalog.menuMusic?1:clip==game.Catalog.preparationMusic?.18f:clip==game.Catalog.battleMusic?.15f:.22f;
  }
  void UpdateEffectsBus(float incoming=0,bool attack=false)
  {
   float sum=incoming+(hum!=null&&hum.isPlaying?hum.volume:0);
   foreach(var source in voices)if(source.isPlaying)sum+=source.volume;
   float required=Mathf.Min(1,EffectsPeakBudget/Mathf.Max(EffectsPeakBudget,sum));
   fxGain=attack?Mathf.Min(fxGain,required):Mathf.Min(required,Mathf.MoveTowards(fxGain,required,Time.unscaledDeltaTime*3));
   float db=Db(RiftSettings.Effects*fxGain);
   if(float.IsNaN(lastFxDb)||Mathf.Abs(lastFxDb-db)>.02f){lastFxDb=db;game.Catalog.effectsGroup.audioMixer.SetFloat("Effects",db);}
  }
  static float Db(float value)=>value>.0001f?20*Mathf.Log10(value):-80;
  public void StopWorld(){if(voices!=null)foreach(var s in voices)s.Stop();SetHum(false);lastPlayed.Clear();lastClick=-1;fxGain=1;lastFxDb=float.NaN;}
 }
}


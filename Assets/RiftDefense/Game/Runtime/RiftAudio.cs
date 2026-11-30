using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftAudio : MonoBehaviour
    {
        AudioSource[] voices;AudioSource music,hum;AudioListener listener;int nextVoice;RiftGame game;
        public int PlayedSounds {get;private set;}
        public void Initialize(RiftGame game)
        {
            this.game=game;listener=gameObject.AddComponent<AudioListener>();voices=new AudioSource[16];
            var voiceRoot=new GameObject("World audio voices");voiceRoot.transform.SetParent(game.transform,false);
            for(int i=0;i<voices.Length;i++){var child=new GameObject("Voice "+i);child.transform.SetParent(voiceRoot.transform,false);voices[i]=child.AddComponent<AudioSource>();voices[i].playOnAwake=false;voices[i].rolloffMode=AudioRolloffMode.Linear;voices[i].minDistance=.4f;voices[i].maxDistance=8;voices[i].dopplerLevel=0;}
            music=gameObject.AddComponent<AudioSource>();music.loop=true;music.playOnAwake=false;music.spatialBlend=0;
            var humObject=new GameObject("Core hum emitter");humObject.transform.SetParent(voiceRoot.transform,false);hum=humObject.AddComponent<AudioSource>();hum.loop=true;hum.playOnAwake=false;hum.spatialBlend=1;hum.minDistance=.3f;hum.maxDistance=6;hum.rolloffMode=AudioRolloffMode.Linear;hum.dopplerLevel=0;hum.clip=game.Catalog.coreHum;
            SetMusic(false);
        }
        public void Play(AudioClip clip,Vector3 position,float volume=1,bool spatial=true)
        {
            if(clip==null||voices==null)return;var source=voices[nextVoice++%voices.Length];source.Stop();source.transform.position=position;source.spatialBlend=spatial?1:0;source.pitch=1;source.volume=RiftSettings.Effects*volume;source.clip=clip;source.Play();PlayedSounds++;
        }
        public void UI(){Play(game.Catalog.uiClick,Vector3.zero,.5f,false);}
        public void SetMusic(bool battle){if(music==null)return;var clip=battle?game.Catalog.battleMusic:game.Catalog.menuMusic;if(music.clip!=clip){music.clip=clip;if(clip!=null)music.Play();}}
        public void SetHum(bool enabled){if(hum==null)return;if(enabled&&!hum.isPlaying&&hum.clip!=null)hum.Play();else if(!enabled)hum.Stop();}
        void LateUpdate()
        {
            if(game==null||music==null)return;music.volume=RiftSettings.Music*.5f;hum.volume=RiftSettings.Effects*.07f;
            if(game.Core!=null)hum.transform.position=game.Core.Aim;
            // Only the listener follows the camera; the voice root remains stationary.
            if(game.ARCamera!=null&&game.SessionVisible)transform.position=game.ARCamera.transform.position;
        }
        public void StopWorld(){foreach(var source in voices)source.Stop();SetHum(false);}
    }
}

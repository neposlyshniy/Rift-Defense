using System.Collections.Generic;
using UnityEngine;
namespace RiftDefense.Game
{
    public enum RiftEntityKind { Core,Turret,Enemy,Boss }
    public sealed class RiftEntity : MonoBehaviour
    {
        public Transform aim,healthBar,healthFill,rotor;
        public float radius=.12f;
        public RiftGame Game {get;private set;}
        public RiftEntityKind Kind {get;private set;}
        public float Health {get;private set;}
        public float MaxHealth {get;private set;}
        public bool Alive=>Health>0&&gameObject.activeInHierarchy;
        public Vector3 Aim=>aim==null?transform.position:aim.position;
        Renderer[] renderers;MaterialPropertyBlock flash;float flashUntil,healthUntil;bool flashed;
        Quaternion rotorRotation,barRotation;Vector3 fillScale;
        void Awake()
        {
            // Health geometry is presentation, never part of the damage flash or core preview.
            var body=new List<Renderer>();
            foreach(var renderer in GetComponentsInChildren<Renderer>(true))
                if(healthBar==null||!renderer.transform.IsChildOf(healthBar))body.Add(renderer);
            renderers=body.ToArray();flash=new MaterialPropertyBlock();
            rotorRotation=rotor!=null?rotor.localRotation:Quaternion.identity;
            barRotation=healthBar!=null?healthBar.localRotation:Quaternion.identity;
            fillScale=healthFill!=null?healthFill.localScale:Vector3.one;
            HideBar();
        }
        void HideBar(){if(healthBar!=null)healthBar.gameObject.SetActive(false);}
        void ResetFlash()
        {
            if(renderers!=null)foreach(var renderer in renderers)if(renderer!=null)renderer.SetPropertyBlock(null);
            flashed=false;flashUntil=healthUntil=0;
        }
        void OnDisable(){ResetFlash();HideBar();}
        public void Initialize(RiftGame game,RiftEntityKind kind,float health)
        {
            Game=game;Kind=kind;MaxHealth=Health=health;ResetFlash();
            if(rotor!=null)rotor.localRotation=rotorRotation;
            if(healthBar!=null)healthBar.localRotation=barRotation;
            foreach(var col in GetComponentsInChildren<Collider>(true))col.enabled=true;
            HideBar();RefreshBar();
        }
        public void ResizeHealth(float maximum)
        {float fraction=MaxHealth>0?Health/MaxHealth:1;MaxHealth=maximum;Health=maximum*fraction;RefreshBar();}
        public void Repair(){if(Alive){Health=MaxHealth;RefreshBar();}}
        public void Damage(float amount)
        {
            if(!Alive||Game==null||!Game.CanSimulate||amount<=0)return;
            healthUntil=Time.unscaledTime+2.5f;Health=Mathf.Max(0,Health-amount);RefreshBar();
            flashUntil=Time.unscaledTime+.12f;flashed=true;flash.SetColor("_BaseColor",Color.white);
            foreach(var renderer in renderers)if(renderer!=null)renderer.SetPropertyBlock(flash);
            Game.Effects.Burst(Aim,Kind==RiftEntityKind.Enemy||Kind==RiftEntityKind.Boss?new Color(1,.3f,.08f):Color.cyan,.12f);
            if(Kind==RiftEntityKind.Core){Game.Audio.Play(Game.Catalog.coreDamage,Aim,.7f);Game.HUD.DamageFlash();}
            if(Health<=0)Game.EntityDestroyed(this);
        }
        void RefreshBar(){if(healthFill!=null){var s=fillScale;s.x*=Mathf.Max(.001f,Health/MaxHealth);healthFill.localScale=s;}}
        public void TickVisual(float dt,Camera camera)
        {
            if(healthBar!=null&&camera!=null){bool useful=Kind!=RiftEntityKind.Core&&(Time.unscaledTime<healthUntil||(Kind==RiftEntityKind.Turret&&Game.Construction.Selected!=null&&Game.Construction.Selected.Entity==this));if(healthBar.gameObject.activeSelf!=useful)healthBar.gameObject.SetActive(useful);healthBar.rotation=camera.transform.rotation;}
            if(rotor!=null)rotor.Rotate(Vector3.up,dt*55,Space.Self);
            if(flashed&&Time.unscaledTime>=flashUntil)ResetFlashOnly();
        }
        void ResetFlashOnly()
        {
            foreach(var renderer in renderers)if(renderer!=null)renderer.SetPropertyBlock(null);
            flashed=false;
        }
    }
}

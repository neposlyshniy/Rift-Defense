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
        Renderer[] renderers;MaterialPropertyBlock flash;float flashUntil;bool flashed;
        public void Initialize(RiftGame game,RiftEntityKind kind,float health)
        {
            Game=game;Kind=kind;MaxHealth=Health=health;
            if(renderers==null){renderers=GetComponentsInChildren<Renderer>(true);flash=new MaterialPropertyBlock();}
            foreach(var r in renderers)r.SetPropertyBlock(null);flashed=false;
            foreach(var col in GetComponentsInChildren<Collider>(true))col.enabled=true;
            if(healthBar!=null)healthBar.gameObject.SetActive(true);RefreshBar();
        }
        public void ResizeHealth(float maximum)
        {float fraction=MaxHealth>0?Health/MaxHealth:1;MaxHealth=maximum;Health=maximum*fraction;RefreshBar();}
        public void Repair(){if(Alive){Health=MaxHealth;RefreshBar();}}
        public void Damage(float amount)
        {
            if(!Alive||Game==null||!Game.CanSimulate||amount<=0)return;
            Health=Mathf.Max(0,Health-amount);RefreshBar();
            flashUntil=Time.unscaledTime+.12f;flashed=true;flash.SetColor("_BaseColor",Color.white);
            foreach(var r in renderers)r.SetPropertyBlock(flash);
            Game.Effects.Burst(Aim,Kind==RiftEntityKind.Enemy||Kind==RiftEntityKind.Boss?new Color(1,.3f,.08f):Color.cyan,.12f);
            if(Kind==RiftEntityKind.Core){Game.Audio.Play(Game.Catalog.coreDamage,Aim,.7f);Game.HUD.DamageFlash();}
            if(Health<=0)Game.EntityDestroyed(this);
        }
        void RefreshBar(){if(healthFill!=null){var s=healthFill.localScale;s.x=Mathf.Max(.001f,Health/MaxHealth);healthFill.localScale=s;}}
        public void TickVisual(float dt,Camera camera)
        {
            if(healthBar!=null&&camera!=null)healthBar.rotation=camera.transform.rotation;
            if(rotor!=null)rotor.Rotate(Vector3.up,dt*55,Space.Self);
            if(flashed&&Time.unscaledTime>=flashUntil){foreach(var r in renderers)r.SetPropertyBlock(null);flashed=false;}
        }
    }
}

using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
namespace RiftDefense.Game
{
    public sealed class RiftTurret : MonoBehaviour
    {
        public Transform pivot,muzzle;public GameObject[] levelIndicators;
        public RiftEntity Entity {get;private set;}
        public ARAnchor Anchor {get;private set;}
        public int Type {get;private set;}
        public int Level {get;private set;}=1;
        public int Invested {get;private set;}
        RiftGame game;RiftEnemy target;float searchClock,attackClock;
        public void Initialize(RiftGame game,int type,ARAnchor anchor)
        {
            this.game=game;Type=type;Anchor=anchor;Level=1;Invested=game.Balance.turrets[type].cost;Entity=GetComponent<RiftEntity>();Entity.Initialize(game,RiftEntityKind.Turret,game.Balance.turrets[type].health);RefreshLevel();
        }
        public void Tick(float dt)
        {
            Entity.TickVisual(dt,game.ARCamera);
            if(Anchor==null||Anchor.trackingState!=TrackingState.Tracking)return;
            searchClock-=dt;attackClock-=dt;var stats=game.Balance.turrets[Type];float range=stats.range*(1+.1f*(Level-1));
            if(searchClock<=0||target==null||!target.Entity.Alive){searchClock=.25f;target=game.ClosestEnemy(Entity.Aim,range);}
            if(target==null||Vector3.Distance(Entity.Aim,target.Entity.Aim)>range)return;
            Vector3 direction=target.Entity.Aim-pivot.position;
            if(direction.sqrMagnitude>.0001f)pivot.rotation=Quaternion.RotateTowards(pivot.rotation,Quaternion.LookRotation(direction),dt*220);
            if(attackClock>0)return;attackClock=stats.interval;float damage=stats.damage*game.Balance.LevelMultiplier(Level);
            if(Type==2)game.LaunchProjectile(muzzle.position,target.Entity,damage,2.4f,stats.splash,true);
            else {game.Effects.Beam(muzzle.position,target.Entity.Aim,Type==1?new Color(.1f,1,1):new Color(1,.85f,.3f),Type==1?.016f:.008f,Type==1?.16f:.055f);target.Entity.Damage(damage);}
            game.Audio.Play(Type==0?game.Catalog.machinegun:Type==1?game.Catalog.laser:game.Catalog.rocket,muzzle.position,Type==0?.16f:.35f);
        }
        public bool Upgrade()
        {
            if(Level>=3||!Entity.Alive)return false;int cost=game.Balance.UpgradeCost(Type,Level);if(!game.TrySpend(cost))return false;
            Invested+=cost;Level++;Entity.ResizeHealth(game.Balance.turrets[Type].health*game.Balance.LevelMultiplier(Level));RefreshLevel();game.Effects.Burst(Entity.Aim,Color.cyan,.24f);game.HUD.Notify("Турель улучшена");game.Audio.Play(game.Catalog.upgrade,Entity.Aim,.7f);return true;
        }
        void RefreshLevel(){if(levelIndicators!=null)for(int i=0;i<levelIndicators.Length;i++)if(levelIndicators[i]!=null)levelIndicators[i].SetActive(i<Level);}
        public bool Repair()
        {
            if(!Entity.Alive||Entity.Health>=Entity.MaxHealth-.01f)return false;int cost=game.Balance.RepairCost(Type,Entity.MaxHealth-Entity.Health,Entity.MaxHealth);
            if(!game.TrySpend(cost))return false;Entity.Repair();game.Effects.Burst(Entity.Aim,new Color(.25f,1,.65f),.2f);game.HUD.Notify("Турель восстановлена");game.Audio.Play(game.Catalog.repairSound,Entity.Aim,.5f);return true;
        }
        public void Sell(){if(!Entity.Alive||!game.CanSimulate)return;game.AddEnergy(Mathf.FloorToInt(Invested*.6f));game.RemoveTurret(this,false);}
    }
}

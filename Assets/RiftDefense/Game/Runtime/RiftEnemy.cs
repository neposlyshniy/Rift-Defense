using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftEnemy : MonoBehaviour
    {
        public RiftEntity Entity {get;private set;}
        public int Type {get;private set;}
        RiftGame game;EnemyStats stats;RiftEntity target;float nextTarget,attackClock,age,seed,phaseDamage;
        public void Initialize(RiftGame game,int type)
        {
            this.game=game;Type=type;stats=game.Balance.enemies[type];Entity=GetComponent<RiftEntity>();
            Entity.Initialize(game,type==3?RiftEntityKind.Boss:RiftEntityKind.Enemy,stats.health*game.DifficultyProfile.EnemyHealth);target=null;nextTarget=attackClock=age=0;seed=Random.value*10;
        }
        public void Tick(float dt)
        {
            age+=dt;nextTarget-=dt;attackClock-=dt;
            if(nextTarget<=0||target==null||!target.Alive){target=game.ChooseEnemyTarget(Type,transform.position);nextTarget=.45f;}
            if(target==null)return;
            var to=target.Aim-transform.position;float distance=to.magnitude;
            if(to.sqrMagnitude>.0001f)transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(to),dt*3f);
            bool enraged=Type==3&&Entity.Health<Entity.MaxHealth*.5f;
            if(distance>stats.range)
            {
                Vector3 velocity=to.normalized*stats.speed*game.Balance.waves[Mathf.Clamp(game.Wave-1,0,game.Balance.waves.Length-1)].speed*(enraged?game.Balance.bossEnrageSpeed:1f)*(Type==0&&Mathf.Sin(age*2.2f+seed)>.4f?game.Balance.scoutSurge:1);
                if(Type==1||Type==3)velocity+=Vector3.Cross(to.normalized,Vector3.up)*(Mathf.Sin(age*2+seed)*game.Balance.assaultStrafe);
                velocity+=Vector3.up*(Mathf.Sin(age*2+seed)*.035f);
                transform.position=game.World.FlightStep(transform.position,transform.position+velocity*game.DifficultyProfile.EnemySpeed*dt,Entity.radius);
            }
            if(distance<=stats.range+.1f&&attackClock<=0)
            {
                attackClock=stats.attackInterval*(enraged?game.Balance.bossEnrageCadence:1f);phaseDamage=stats.damage*game.DifficultyProfile.EnemyDamage;
                game.LaunchProjectile(Entity.Aim,target,phaseDamage,1.8f,0,false);
                game.Audio.Play(Type==3?game.Catalog.rocket:game.Catalog.laser,Entity.Aim,Type==3?.5f:.22f);
                if(enraged)
                    for(int i=0;i<game.Turrets.Count;i++){var turret=game.Turrets[i];if(turret!=null&&turret.Entity.Alive){game.LaunchProjectile(Entity.Aim,turret.Entity,phaseDamage*.5f,1.6f,0,false);break;}}
            }
            Entity.TickVisual(dt,game.ARCamera);
        }
    }
}


using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftProjectile : MonoBehaviour
    {
        RiftGame game;RiftEntity target;float damage,speed,splash,remaining;bool friendly;
        public void Launch(RiftGame game,RiftEntity target,float damage,float speed,float splash,bool friendly)
        {this.game=game;this.target=target;this.damage=damage;this.speed=speed;this.splash=splash;this.friendly=friendly;remaining=6;}
        public void Tick(float dt)
        {
            if(target==null||!target.Alive||(remaining-=dt)<=0){game.ReturnProjectile(this);return;}
            Vector3 goal=target.Aim;var step=Vector3.MoveTowards(transform.position,goal,speed*dt);
            if((goal-transform.position).sqrMagnitude>.0001f)transform.rotation=Quaternion.LookRotation(goal-transform.position);
            transform.position=step;
            if(Vector3.Distance(step,goal)>.04f)return;
            game.Effects.Burst(goal,friendly?Color.cyan:new Color(1,.25f,.05f),splash>0?splash:.15f);
            if(splash>0)
            {
                game.Audio.Play(game.Catalog.explosion,goal,.4f);
            }
            game.ResolveProjectileHit(target,damage,splash);
            game.ReturnProjectile(this);
        }
    }
}

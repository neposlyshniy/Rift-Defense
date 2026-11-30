using System;
using UnityEngine;

namespace RiftDefense.Game
{
    [Serializable] public class EnemyStats
    {
        public string title; public float health, speed, damage, attackInterval, range; public int reward;
        public EnemyStats(string title, float health, float speed, float damage, float interval, float range, int reward)
        { this.title=title; this.health=health; this.speed=speed; this.damage=damage; attackInterval=interval; this.range=range; this.reward=reward; }
    }
    [Serializable] public class TurretStats
    {
        public string title; public int cost; public float health, damage, interval, range, splash;
        public TurretStats(string title,int cost,float health,float damage,float interval,float range,float splash=0)
        { this.title=title;this.cost=cost;this.health=health;this.damage=damage;this.interval=interval;this.range=range;this.splash=splash; }
    }
    [Serializable] public class WaveStats
    {
        public int scouts, assaults, heavies; public bool boss; public int reward;
        public int Count => scouts+assaults+heavies+(boss?1:0);
        public WaveStats(int a,int b,int c,bool boss,int reward){scouts=a;assaults=b;heavies=c;this.boss=boss;this.reward=reward;}
    }
    [CreateAssetMenu(menuName="Rift Defense/Balance")]
    public sealed class RiftBalance : ScriptableObject
    {
        public float coreHealth=600, coreHalfExtent=.12f, turretHalfExtent=.105f, boundaryMargin=.02f;
        public float coreBodyHeight=.29f,turretBodyHeight=.24f;
        public int startingEnergy=360, maxActiveEnemies=16, magazine=14;
        public float playerDamage=24, shotInterval=.18f, reloadSeconds=1.6f, spawnInterval=1.05f;
        public float minCoreScale=.7f,maxCoreScale=1.4f,minTurretScale=.8f,maxTurretScale=1.2f;
        public EnemyStats[] enemies={
            new("Разведчик",48,.5f,6,1.5f,.65f,12),
            new("Штурмовик",105,.32f,11,1.8f,.9f,22),
            new("Тяжёлый робот",230,.20f,21,2.2f,1.05f,38),
            new("РАЗЛОМ / Командир",1100,.16f,25,2.3f,1.3f,150)};
        public TurretStats[] turrets={
            new("Пулемётная",90,150,9,.23f,2.7f),
            new("Лазерная",140,125,34,.8f,3.4f),
            new("Ракетная",200,185,65,2.3f,3.8f,.55f)};
        public WaveStats[] waves={new(7,0,0,false,65),new(7,4,0,false,85),new(8,5,2,false,110),new(10,7,4,false,145),new(9,7,5,true,200)};
        public int UpgradeCost(int type,int level)=>Mathf.RoundToInt(turrets[type].cost*(.6f+.25f*(level-1)));
        public int RepairCost(int type,float missingHealth,float maxHealth)=>Mathf.Max(1,Mathf.CeilToInt(turrets[type].cost*.45f*missingHealth/maxHealth));
        public float LevelMultiplier(int level)=>1f+.45f*(level-1);
    }
}

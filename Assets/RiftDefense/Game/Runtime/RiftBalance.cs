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
        public float cadence=1, speed=1;
        public int Count => scouts+assaults+heavies+(boss?1:0);
        public WaveStats(int a,int b,int c,bool boss,int reward){scouts=a;assaults=b;heavies=c;this.boss=boss;this.reward=reward;}
    }
    [CreateAssetMenu(menuName="Rift Defense/Balance")]
    public sealed class RiftBalance : ScriptableObject
    {
        public float coreHealth=600, coreHalfExtent=.12f, turretHalfExtent=.105f, boundaryMargin=.02f;
        public float coreBodyHeight=.29f,turretBodyHeight=.24f;
        public int startingEnergy=90, maxActiveEnemies=16, magazine=20;
        public float playerDamage=30, shotInterval=.18f, reloadSeconds=1.2f, spawnInterval=1.05f;
        public float upgradeDamage=.25f,upgradeCostBase=.8f,upgradeCostStep=.25f,repairCostFraction=.65f;
        public float scoutSurge=1.35f,assaultStrafe=.12f,bossEnrageSpeed=1.35f,bossEnrageCadence=.6f;
        public float portalMinCoreDistance=1.65f,portalMinCameraDistance=.9f,portalMinSeparation=.9f;
        public float minCoreScale=.7f,maxCoreScale=1.4f,minTurretScale=.8f,maxTurretScale=1.2f;
        public EnemyStats[] enemies={
            new("Разведчик",54,.62f,8,1.4f,.55f,5),
            new("Штурмовик",110,.4f,12,1.6f,.85f,9),
            new("Тяжёлый робот",210,.25f,22,2.1f,.95f,15),
            new("Командир разлома",1000,.2f,26,1.8f,1.15f,60)};
        public TurretStats[] turrets={new("Страж",90,90,6,.38f,1.75f),new("Призма",150,85,24,1.2f,2.2f),new("Бастион",210,130,55,3.3f,2.65f,.45f)};
        public WaveStats[] waves={new(8,0,0,false,18){cadence=1.65f,speed=1},new(6,5,0,false,22){cadence=1.35f,speed=1.04f},new(8,6,2,false,28){cadence=1.13f,speed=1.08f},new(8,8,4,false,34){cadence=.97f,speed=1.12f},new(9,8,5,true,45){cadence=.85f,speed=1.16f}};
        public int UpgradeCost(int type,int level)=>Mathf.RoundToInt(turrets[type].cost*(upgradeCostBase+upgradeCostStep*(level-1)));
        public int RepairCost(int type,float missingHealth,float maxHealth)=>Mathf.Max(1,Mathf.CeilToInt(turrets[type].cost*repairCostFraction*missingHealth/maxHealth));
        public float LevelMultiplier(int level)=>1f+upgradeDamage*(level-1);
    }
}


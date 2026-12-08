using UnityEngine;
namespace RiftDefense.Game
{
    public enum RiftDifficulty { Easy, Normal, Hard }
    public readonly struct RiftDifficultyProfile
    {
        public readonly float EnemyHealth,EnemyDamage,EnemySpeed,EnergyMultiplier,CoreHealth;
        public readonly string Title,Description;
        RiftDifficultyProfile(string title,string description,float health,float damage,float speed,float energy,float core)
        {Title=title;Description=description;EnemyHealth=health;EnemyDamage=damage;EnemySpeed=speed;EnergyMultiplier=energy;CoreHealth=core;}
        public int Reward(int baseline)=>Mathf.FloorToInt(baseline*EnergyMultiplier+.5f);
        public static RiftDifficultyProfile For(RiftDifficulty difficulty)
        {
            switch(difficulty)
            {
                case RiftDifficulty.Easy:return new("Легко","Больше запаса для освоения AR-боя.\nВраги слабее, энергии больше. Ядро: 750 HP.",.8f,.7f,.9f,1.25f,750);
                case RiftDifficulty.Hard:return new("Сложно","Испытание для опытного защитника.\nВраги быстрее, награды обычные. Ядро: 600 HP.",1,1,1.1f,1,600);
                default:return new("Нормально","Активная стрельба и продуманная оборона.\nУмеренно ослабленные враги. Ядро: 600 HP.",.9f,.85f,1,1.1f,600);
            }
        }
    }
}

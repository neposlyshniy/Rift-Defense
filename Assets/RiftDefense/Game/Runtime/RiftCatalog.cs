using TMPro;
using UnityEngine;
namespace RiftDefense.Game
{
    [CreateAssetMenu(menuName="Rift Defense/Catalog")]
    public sealed class RiftCatalog : ScriptableObject
    {
        public UnityEngine.Audio.AudioMixerGroup musicGroup,effectsGroup;
        public AudioClip preparationMusic,bossMusic,repairSound;
        public RiftBalance balance;
        public GameObject core, blaster, portal, effect, projectile;
        public GameObject[] enemies, turrets;
        public Material validPreview,invalidPreview;
        public TMP_FontAsset font;
        public AudioClip shot, reload, machinegun, laser, rocket, impact, explosion, portalOpen, portalClose, coreHum, coreDamage, uiClick, build, upgrade, waveStart, waveEnd, victory, defeat, menuMusic, battleMusic;
    }
}

using UnityEngine;
using UnityEngine.EventSystems;
namespace RiftDefense.Game
{
    public sealed class RiftHoldButton : MonoBehaviour,IPointerDownHandler,IPointerUpHandler
    {
        public RiftGame game;
        public void OnPointerDown(PointerEventData data){if(game==null||!game.CanShoot)return;game.HUD.FireHeld=true;game.Fire();}
        public void OnPointerUp(PointerEventData data){if(game!=null)game.HUD.FireHeld=false;}
        void OnDisable(){if(game!=null&&game.HUD!=null)game.HUD.FireHeld=false;}
    }
}

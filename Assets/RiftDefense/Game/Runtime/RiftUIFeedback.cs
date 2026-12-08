using UnityEngine;
using UnityEngine.EventSystems;
namespace RiftDefense.Game
{
    public sealed class RiftUIFeedback : MonoBehaviour,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler
    {
        bool pressed;
        public void OnPointerDown(PointerEventData e){pressed=true;}
        public void OnPointerUp(PointerEventData e){pressed=false;}
        public void OnPointerExit(PointerEventData e){pressed=false;}
        void OnDisable(){pressed=false;transform.localScale=Vector3.one;}
        void Update(){transform.localScale=Vector3.Lerp(transform.localScale,Vector3.one*(pressed?.965f:1),1-Mathf.Exp(-24*Time.unscaledDeltaTime));}
    }
}

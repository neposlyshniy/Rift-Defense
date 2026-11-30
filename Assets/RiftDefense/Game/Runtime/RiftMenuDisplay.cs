using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftMenuDisplay : MonoBehaviour
    {
        public Transform display;Vector3 home;
        void Start(){if(display!=null)home=display.localPosition;}
        void Update(){if(display==null)return;display.Rotate(Vector3.up,Time.unscaledDeltaTime*15);display.localPosition=home+Vector3.up*(Mathf.Sin(Time.unscaledTime*.9f)*.035f);}
    }
}

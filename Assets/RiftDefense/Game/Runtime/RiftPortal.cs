using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftPortal : MonoBehaviour
    {
        public Transform ring,innerRing;float opened;bool closing;
        public bool IsClosed=>closing&&opened<=0;
        public bool IsOpen=>!closing&&opened>=.99f;
        public void Open(){opened=0;closing=false;transform.localScale=Vector3.zero;}
        public void Close(){closing=true;}
        public void Tick(float dt)
        {
            opened=Mathf.MoveTowards(opened,closing?0:1,dt*1.7f);transform.localScale=Vector3.one*Mathf.SmoothStep(0,1,opened);
            if(ring!=null)ring.Rotate(Vector3.forward,dt*40);if(innerRing!=null)innerRing.Rotate(Vector3.forward,-dt*65);
        }
    }
}

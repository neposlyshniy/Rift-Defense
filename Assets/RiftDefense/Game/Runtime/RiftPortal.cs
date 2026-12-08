using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftPortal : MonoBehaviour
    {
        public Transform ring,innerRing;float opened,age;bool closing;
        public bool IsClosed=>closing&&opened<=0;
        public bool IsOpen=>!closing&&opened>=.99f;
        public void Open(){opened=0;closing=false;transform.localScale=Vector3.zero;}
        public void Close(){closing=true;}
        public void Tick(float dt)
        {
            opened=Mathf.MoveTowards(opened,closing?0:1,dt*1.7f);transform.localScale=Vector3.one*Mathf.SmoothStep(0,1,opened);
            age+=dt;if(ring!=null)ring.localRotation=Quaternion.Euler(0,0,Mathf.Sin(age*.6f)*5);if(innerRing!=null)innerRing.localRotation=Quaternion.Euler(0,0,Mathf.Sin(age*.9f)*-9);
        }
    }
}

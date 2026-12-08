using System;
using UnityEngine;
namespace RiftDefense.Game
{
    // Conservative radius enclosing the existing membrane, shells and nodes at scale one.
    public static class RiftPortalLayout
    {
        public const float Radius=.55f,MinDistance=1.9f,MaxDistance=3.2f,MaxAngle=70;
        static float Range(System.Random random,float min,float max)=>(float)(min+(max-min)*random.NextDouble());
        public static Vector3 Sample(System.Random random,int style,float clusterAngle,float clusterDistance,Vector3 coreBase,Vector3 forward)
        {
            float angle,distance;
            if(style==1){angle=Mathf.Clamp(clusterAngle+Range(random,-31,31),-MaxAngle,MaxAngle);distance=Mathf.Clamp(clusterDistance+Range(random,-.65f,.65f),MinDistance,MaxDistance);}
            else if(style==2){float side=clusterAngle<0?-1:1;angle=side*Range(random,4,MaxAngle);distance=Range(random,MinDistance,MaxDistance);}
            else {angle=Range(random,-MaxAngle,MaxAngle);distance=Range(random,MinDistance,MaxDistance);}
            return coreBase+Quaternion.AngleAxis(angle,Vector3.up)*forward.normalized*distance+Vector3.up*Range(random,.5f,1.1f);
        }
        public static float Separation(float configured)=>Mathf.Max(configured,Radius*2+.05f);
        public static bool ClearOfObject(Vector3 portal,Vector3 objectAim,float objectRadius)
            =>Vector3.Distance(portal,objectAim)>=Radius+objectRadius+.08f;
    }
}

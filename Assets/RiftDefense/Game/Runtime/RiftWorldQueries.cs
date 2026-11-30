using System.Collections.Generic;
using RiftDefense.AR;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
namespace RiftDefense.Game
{
    public sealed class RiftWorldQueries
    {
        readonly RiftGame game;readonly List<ARPlane> planes=new(64);float refreshAt;
        public RiftWorldQueries(RiftGame game){this.game=game;}
        void Refresh()
        {
            if(Time.unscaledTime<refreshAt)return;refreshAt=Time.unscaledTime+.4f;planes.Clear();
            foreach(var p in game.PlaneManager.trackables)if(ARPlaneGeometry.IsTrackedSurface(p))planes.Add(p);
        }
        public bool Fits(Pose pose,float halfExtent)
        {
            foreach(var plane in game.PlaneManager.trackables)if(ARPlaneGeometry.FitsOnSurface(plane,pose,halfExtent,game.Balance.boundaryMargin))return true;
            return false;
        }
        public bool Overlaps(Vector3 position,float halfExtent)
        {
            float height=game.Balance.turretBodyHeight*halfExtent/game.Balance.turretHalfExtent;
            if(game.Core!=null&&Near(position,halfExtent,height,game.Core.transform.position,game.Core.radius*game.Core.transform.lossyScale.x,game.Balance.coreBodyHeight*game.Core.transform.lossyScale.y))return true;
            foreach(var turret in game.Turrets)if(turret!=null&&turret.Entity.Alive&&Near(position,halfExtent,height,turret.transform.position,turret.Entity.radius*turret.transform.lossyScale.x,game.Balance.turretBodyHeight*turret.transform.lossyScale.y))return true;
            return false;
        }
        static bool Near(Vector3 a,float ar,float ah,Vector3 b,float br,float bh)
        {return a.y<b.y+bh+.025f&&b.y<a.y+ah+.025f&&new Vector2(a.x-b.x,a.z-b.z).magnitude<1.42f*(ar+br)+.025f;}
        public bool PortalPose(int index,int total,out Pose pose)
        {
            Refresh();Vector3 center=game.Core.Aim;float desired=index*360f/total+game.Wave*47f;float best=999;Vector3 chosen=Vector3.zero;bool found=false,wall=false;Quaternion wallRotation=Quaternion.identity;
            foreach(var plane in planes)
            {
                if(!ARPlaneGeometry.IsTrackedSurface(plane)||plane.alignment!=PlaneAlignment.Vertical)continue;
                Vector2 centroid=Vector2.zero;foreach(var vertex in plane.boundary)centroid+=vertex;centroid/=plane.boundary.Length;
                Vector3 p=plane.transform.TransformPoint(new Vector3(centroid.x,0,centroid.y));p.y=center.y+.35f;
                var local=plane.transform.InverseTransformPoint(p);
                if(!ARPlaneGeometry.ContainsPoint(plane.boundary,new Vector2(local.x,local.z),.31f))continue;
                p=plane.transform.TransformPoint(new Vector3(local.x,0,local.z));
                Vector3 normal=plane.transform.up;if(Vector3.Dot(center-p,normal)<0)normal=-normal;p+=normal*.12f;
                if(!ValidPortalPosition(p)||Vector3.Distance(p,center)>5)continue;
                Vector3 d=p-center;float angle=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;float score=Mathf.Abs(Mathf.DeltaAngle(angle,desired));
                if(score<best){best=score;chosen=p;found=true;wall=true;wallRotation=Quaternion.LookRotation(normal,Vector3.up);}
            }
            if(!found)
            {
                // These are virtual fallback points, not claims that physical space is empty.
                for(int attempt=0;attempt<24;attempt++)
                {
                    float angle=(desired+attempt*37f)*Mathf.Deg2Rad;float distance=1.6f+(attempt%3)*.4f;
                    Vector3 p=center+new Vector3(Mathf.Sin(angle)*distance,.25f+(index%2)*.3f,Mathf.Cos(angle)*distance);
                    if(!ValidPortalPosition(p))continue;chosen=p;found=true;break;
                }
            }
            pose=found?new Pose(chosen,wall?wallRotation:Quaternion.LookRotation(center-chosen,Vector3.up)):default;return found;
        }
        bool ValidPortalPosition(Vector3 p)
        {
            if(Vector3.Distance(p,game.Core.Aim)<1||!game.IsSpawnSafe(p))return false;
            foreach(var t in game.Turrets)if(t!=null&&Vector3.Distance(p,t.Entity.Aim)<.65f)return false;
            foreach(var a in game.Portals)if(a!=null&&Vector3.Distance(p,a.transform.position)<.8f)return false;
            return true;
        }
        public Vector3 FlightStep(Vector3 previous,Vector3 next,float radius)
        {
            Refresh();
            foreach(var plane in planes)
            {
                if(!ARPlaneGeometry.IsTrackedSurface(plane))continue;
                Vector3 n=plane.transform.InverseTransformPoint(next),p=plane.transform.InverseTransformPoint(previous);
                if(plane.alignment==PlaneAlignment.HorizontalUp)
                {
                    if(p.y>=0&&n.y<radius+.025f&&n.y>-.15f&&ARPlaneGeometry.ContainsPoint(plane.boundary,new Vector2(n.x,n.z)))next+=plane.transform.up*(radius+.025f-n.y);
                }
                else if(plane.alignment==PlaneAlignment.Vertical&&Mathf.Abs(n.y)<radius+.02f&&ARPlaneGeometry.ContainsPoint(plane.boundary,new Vector2(n.x,n.z)))
                {float side=p.y>=0?1:-1;next+=plane.transform.up*(side*(radius+.025f)-n.y);next+=Vector3.up*.003f;}
                else if(plane.alignment==PlaneAlignment.HorizontalDown&&p.y>=0&&n.y<radius&&n.y>-.15f&&ARPlaneGeometry.ContainsPoint(plane.boundary,new Vector2(n.x,n.z)))next+=plane.transform.up*(radius-n.y);
            }
            return next;
        }
    }
}

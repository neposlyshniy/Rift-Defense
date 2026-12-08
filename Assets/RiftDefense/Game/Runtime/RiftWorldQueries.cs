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
            foreach(var plane in game.PlaneManager.trackables)if(ARPlaneGeometry.FitsOnSurface(plane,pose,halfExtent,game.Balance.boundaryMargin)){if(game.Construction.Active)ARPlanePresentation.Focus(plane,pose.position);return true;}
            return false;
        }
        public bool Overlaps(Vector3 position,float halfExtent)
        {
            float height=game.Balance.turretBodyHeight*halfExtent/game.Balance.turretHalfExtent;
            if(game.Core!=null&&Near(position,halfExtent,height,game.Core.transform.position,game.Core.radius*game.Core.transform.lossyScale.x,game.Balance.coreBodyHeight*game.Core.transform.lossyScale.y))return true;
            foreach(var turret in game.Turrets)if(turret!=null&&turret.Entity.Alive&&Near(position,halfExtent,height,turret.transform.position,turret.Entity.radius*turret.transform.lossyScale.x,game.Balance.turretBodyHeight*turret.transform.lossyScale.y))return true;
            // Construction also respects already anchored portals, so later turrets cannot intersect them.
            float objectRadius=Mathf.Sqrt(halfExtent*halfExtent*2+height*height*.25f);
            foreach(var portal in game.Portals)if(portal!=null&&!portal.IsClosed&&!RiftPortalLayout.ClearOfObject(portal.transform.position,position+Vector3.up*height*.5f,objectRadius))return true;
            return false;
        }
        static bool Near(Vector3 a,float ar,float ah,Vector3 b,float br,float bh)
        {return a.y<b.y+bh+.025f&&b.y<a.y+ah+.025f&&new Vector2(a.x-b.x,a.z-b.z).magnitude<1.42f*(ar+br)+.025f;}
        System.Random portalRandom;int layoutStyle;float clusterAngle,clusterDistance;
        readonly List<Vector3> previousLayout=new(3),currentLayout=new(3);
        public void BeginPortalLayout(int? seed=null)
        {
            previousLayout.Clear();previousLayout.AddRange(currentLayout);currentLayout.Clear();
            portalRandom=new System.Random(seed??UnityEngine.Random.Range(0,int.MaxValue));
            layoutStyle=portalRandom.Next(4);clusterAngle=(float)(portalRandom.NextDouble()*100-50);clusterDistance=(float)(2.1+portalRandom.NextDouble()*.7);
        }
        public bool PortalPose(int index,int total,out Pose pose)
        {
            Refresh();if(portalRandom==null)BeginPortalLayout();
            bool found=false;float best=-1;Vector3 chosen=Vector3.zero;
            // Every candidate is sampled freely; there are no left/centre/right slots.
            for(int attempt=0;attempt<96;attempt++)
            {
                Vector3 p=RiftPortalLayout.Sample(portalRandom,attempt<64?layoutStyle:0,clusterAngle,clusterDistance,game.Core.transform.position,game.ArenaForward);
                if(!ValidPortalPosition(p))continue;
                bool repeated=false;foreach(var old in previousLayout)if(Vector3.Distance(old,p)<.3f){repeated=true;break;}if(repeated)continue;
                float nearest=10;foreach(var portal in game.Portals)if(portal!=null)nearest=Mathf.Min(nearest,Vector3.Distance(p,portal.transform.position));
                // The spread style maximises the nearest gap among random valid candidates.
                if(layoutStyle==3&&game.Portals.Count>0){if(nearest<=best)continue;best=nearest;}
                chosen=p;found=true;if(layoutStyle!=3||game.Portals.Count==0)break;
            }
            if(found)currentLayout.Add(chosen);
            pose=found?new Pose(chosen,Quaternion.LookRotation(game.Core.Aim-chosen,Vector3.up)):default;return found;
        }
        public bool ValidPortalPosition(Vector3 p)
        {
            if(!RiftArenaGeometry.InForwardZone(p,game.ArenaOrigin,game.Core.Aim,game.ArenaForward)||Vector3.Distance(p,game.Core.Aim)<game.Balance.portalMinCoreDistance||!game.IsSpawnSafe(p))return false;
            if(!RiftPortalLayout.ClearOfObject(p,game.Core.Aim,game.Core.radius*game.Core.transform.lossyScale.x))return false;
            foreach(var t in game.Turrets)if(t!=null&&t.Entity.Alive&&!RiftPortalLayout.ClearOfObject(p,t.Entity.Aim,Mathf.Sqrt(t.Entity.radius*t.Entity.radius+game.Balance.turretBodyHeight*game.Balance.turretBodyHeight)*Mathf.Max(t.transform.lossyScale.x,t.transform.lossyScale.y)))return false;
            float separation=RiftPortalLayout.Separation(game.Balance.portalMinSeparation);
            foreach(var a in game.Portals)if(a!=null&&Vector3.Distance(p,a.transform.position)<separation)return false;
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




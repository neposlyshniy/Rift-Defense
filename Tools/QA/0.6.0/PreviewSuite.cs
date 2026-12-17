using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.XR.Simulation;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using RiftDefense.AR;
using RiftDefense.Game;
using KitWright.Editor.Tools.Scripting;
public class PreviewSuite060:IKitWrightCommand
{
 public void Execute(ExecutionContext ctx)
 {
  var g=UnityEngine.Object.FindFirstObjectByType<RiftGame>();var camera=UnityEngine.Object.FindFirstObjectByType<SimulationCameraPoseProvider>();if(g==null||camera==null||g.Phase!=RiftPhase.ARSetup)throw new Exception("Native setup required");
  var root=new GameObject("Rift QA 060 Preview");ctx.RegisterObjectCreation(root);var status=new GameObject("SCANNING");status.transform.SetParent(root.transform,false);var hits=new List<ARRaycastHit>();var router=new ARPlacementGestures();double start=EditorApplication.timeSinceStartup,next=0;int stage=0;Vector3 stored=Vector3.zero;ARAnchor original=null;float yaw=0;int moves=0;EditorApplication.CallbackFunction tick=null;
  tick=()=>{try{
   if(!Application.isPlaying||g==null){EditorApplication.update-=tick;return;}double now=EditorApplication.timeSinceStartup;if(now-start>90)throw new Exception("Preview timeout stage="+stage);if(now<next)return;next=now+.06;
   if(stage==0){float a=(float)(now-start)*.7f;camera.transform.SetPositionAndRotation(new(Mathf.Sin(a)*.35f,1.1f,Mathf.Cos(a)*.35f),Quaternion.Euler(55,310+Mathf.Sin(a)*40,0));if(now-start>12)stage=1;return;}
   if(stage==1){
    if(g.Placement.PlacedObject!=null){original=g.Placement.PlacedAnchor;stored=g.Placement.PlacedObject.transform.position;yaw=g.Placement.PlacedObject.transform.eulerAngles.y;stage=2;start=now;return;}
    if(g.Placement.IsPlacing)return;
    for(int y=5;y<15;y++)for(int x=4;x<17;x++){var point=new Vector2(Screen.width*x/20f,Screen.height*y/20f);if(router.OverUI(point))continue;hits.Clear();if(!g.RaycastManager.Raycast(point,hits,TrackableType.PlaneWithinPolygon)||hits.Count==0)continue;var h=hits[0];if(!ARPlaneGeometry.FitsOnSurface(g.PlaneManager.GetPlane(h.trackableId),new(h.pose.position,Quaternion.Euler(0,g.ARCamera.transform.eulerAngles.y,0)),g.Balance.coreHalfExtent*1.1f,g.Balance.boundaryMargin+.02f))continue;g.Placement.TryPlace(point);return;}throw new Exception("No native core site");
   }
   if(stage==2){camera.transform.SetPositionAndRotation(camera.transform.position+new Vector3(.012f,0,0),camera.transform.rotation*Quaternion.Euler(0,2,0));if(Vector3.Distance(stored,g.Placement.PlacedObject.transform.position)>.025f)throw new Exception("Core moved with camera");if(now-start<1)return;stage=3;}
   if(stage==3){
    bool moved=false;for(int y=5;y<15&&!moved;y++)for(int x=4;x<17&&!moved;x++){var point=new Vector2(Screen.width*x/20f,Screen.height*y/20f);if(router.OverUI(point))continue;hits.Clear();if(!g.RaycastManager.Raycast(point,hits,TrackableType.PlaneWithinPolygon)||hits.Count==0)continue;var h=hits[0];if(Vector3.Distance(h.pose.position,stored)<.08f||!ARPlaneGeometry.FitsOnSurface(g.PlaneManager.GetPlane(h.trackableId),new(h.pose.position,Quaternion.Euler(0,yaw,0)),g.Balance.coreHalfExtent*1.1f,g.Balance.boundaryMargin+.02f))continue;
     var a=new[]{new ARPlacementGestures.Pointer(70,point,UnityEngine.InputSystem.TouchPhase.Began)};router.Process(a,1,true,g.Placement.TryPlace,(d,f)=>g.Placement.AdjustPreview(d,f),null,Time.unscaledTime);router.Process(Array.Empty<ARPlacementGestures.Pointer>(),0,true,null,null,null,Time.unscaledTime+.01f);moved=true;moves++;
    }
    if(!moved||Vector3.Distance(stored,g.Placement.PlacedObject.transform.position)<.05f)throw new Exception("Touch world move failed");if(original!=g.Placement.PlacedAnchor)throw new Exception("Drag replaced native anchor instead of child");
    if(!g.Placement.AdjustPreview(12,.85f))throw new Exception("Core rotation/scale refused");if(Mathf.Abs(g.Placement.PreviewScale-.85f)>.001f)throw new Exception("Core scale incorrect");if(g.Placement.PlacedObject.GetComponent<RiftEntity>().healthBar.gameObject.activeSelf)throw new Exception("Preview health bar visible");
    status.name="SUCCESS native core touch, drag, rotation, pinch, camera stability; preview anchor unchanged; ready to confirm";EditorApplication.update-=tick;return;
   }
  }catch(Exception ex){status.name="FAILED "+ex.Message;EditorApplication.update-=tick;}};
  EditorApplication.update+=tick;ctx.ReturnValue="12-second native floor scan followed by production touch core placement and camera/gesture regression. Leaves preview for visual inspection.";
 }
}

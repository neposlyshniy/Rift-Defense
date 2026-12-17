using System;
using UnityEngine;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
using RiftDefense.AR;
using RiftDefense.Game;
using KitWright.Editor.Tools.Scripting;
public class RecognizerChecks060:IKitWrightCommand
{
 public void Execute(ExecutionContext ctx){var g=UnityEngine.Object.FindFirstObjectByType<RiftGame>();if(g==null)throw new Exception("Game absent");var r=new ARPlacementGestures();Vector2 a=default;bool free=false;for(int y=4;y<15&&!free;y++)for(int x=3;x<17&&!free;x++){a=new(Screen.width*x/20f,Screen.height*y/20f);free=!r.OverUI(a);}if(!free)throw new Exception("No clear AR input area");Vector2 b=a+new Vector2(70,0),ui=RectTransformUtility.WorldToScreenPoint(null,g.HUD.pauseGame.transform.position);if(!r.OverUI(ui))throw new Exception("Core UI not blocking raycasts");int moves=0,adjusts=0,taps=0;Action<Vector2> move=_=>moves++;Action<float,float> adjust=(d,f)=>adjusts++;Action<Vector2> tap=_=>taps++;
 Action<ARPlacementGestures.Pointer[],bool,float> send=(p,placement,t)=>r.Process(p,p.Length,placement,move,adjust,tap,t);
 send(new[]{new ARPlacementGestures.Pointer(1,ui,TouchPhase.Began)},true,0);send(new[]{new ARPlacementGestures.Pointer(1,a,TouchPhase.Moved)},true,.1f);send(Array.Empty<ARPlacementGestures.Pointer>(),true,.2f);if(moves!=0)throw new Exception("UI-origin drag leaked");
 send(new[]{new ARPlacementGestures.Pointer(1,a,TouchPhase.Began)},true,1);send(new[]{new ARPlacementGestures.Pointer(1,a,TouchPhase.Stationary)},true,1.1f);if(moves!=1)throw new Exception("Stationary touch reprojected");
 send(new[]{new ARPlacementGestures.Pointer(1,a,TouchPhase.Stationary),new ARPlacementGestures.Pointer(2,b,TouchPhase.Began)},true,1.2f);send(new[]{new ARPlacementGestures.Pointer(1,a-new Vector2(10,0),TouchPhase.Moved),new ARPlacementGestures.Pointer(2,b+new Vector2(10,20),TouchPhase.Moved)},true,1.3f);if(adjusts!=1)throw new Exception("Two-finger adjustment failed");send(new[]{new ARPlacementGestures.Pointer(1,a+new Vector2(50,0),TouchPhase.Moved)},true,1.4f);if(moves!=1)throw new Exception("Two-to-one finger jump");send(Array.Empty<ARPlacementGestures.Pointer>(),true,1.5f);
 send(new[]{new ARPlacementGestures.Pointer(3,a,TouchPhase.Began)},false,2);send(new[]{new ARPlacementGestures.Pointer(3,a,TouchPhase.Ended)},false,2.1f);if(taps!=1)throw new Exception("Selection release tap failed");
 send(new[]{new ARPlacementGestures.Pointer(4,ui,TouchPhase.Began)},false,3);send(new[]{new ARPlacementGestures.Pointer(4,a,TouchPhase.Ended)},false,3.1f);if(taps!=1)throw new Exception("UI selection leaked");
 ctx.ReturnValue=new{uiOriginBlocked=true,stationaryDoesNotReproject=true,twoFingerAdjustment=true,twoToOneJumpBlocked=true,selectionOnlyOnRelease=true,moves,adjusts,taps};}
}

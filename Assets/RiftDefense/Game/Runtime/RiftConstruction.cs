using System;
using System.Collections.Generic;
using RiftDefense.AR;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using Finger=UnityEngine.InputSystem.EnhancedTouch.Finger;
using EnhancedTouchSupport=UnityEngine.InputSystem.EnhancedTouch.EnhancedTouchSupport;
namespace RiftDefense.Game
{
    public sealed class RiftConstruction : MonoBehaviour
    {
        readonly List<ARRaycastHit> hits=new();readonly List<RaycastResult> uiHits=new();
        RiftGame game;GameObject ghost;Renderer[] ghostRenderers;int type,operation;float yaw,scale=1,nextRaycast;bool busy,lastValid,gesture;Vector2 previousA,previousB,screen;
        Pose candidate;public bool Active=>ghost!=null;public bool Valid {get;private set;}public bool Busy=>busy;
        public RiftTurret Selected {get;private set;}
        public string Hint {get;private set;}="";
        public int Type=>type;public float Scale=>scale;
        public void Initialize(RiftGame game){this.game=game;}
        void OnEnable(){EnhancedTouchSupport.Enable();Touch.onFingerDown+=OnFingerDown;}
        void OnDisable(){Touch.onFingerDown-=OnFingerDown;EnhancedTouchSupport.Disable();}
        void OnFingerDown(Finger finger){if(game!=null)TrySelect(finger.currentTouch.screenPosition);}
        public void Begin(int kind)
        {
            if(!game.CanSimulate||kind<0||kind>=game.Catalog.turrets.Length)return;Cancel();Selected=null;type=kind;scale=1;yaw=game.ARCamera.transform.eulerAngles.y;
            ghost=Instantiate(game.Catalog.turrets[type]);ghost.name="Предпросмотр турели";ghostRenderers=ghost.GetComponentsInChildren<Renderer>(true);
            foreach(var col in ghost.GetComponentsInChildren<Collider>(true))col.enabled=false;
            var entity=ghost.GetComponent<RiftEntity>();if(entity!=null&&entity.healthBar!=null)entity.healthBar.gameObject.SetActive(false);
            foreach(var renderer in ghostRenderers)renderer.sharedMaterial=game.Catalog.invalidPreview;
            ARPlanePresentation.VisualizationEnabled=true;
            screen=new Vector2(Screen.width*.5f,Screen.height*.5f);nextRaycast=0;lastValid=false;game.Audio.UI();
        }
        public void Cancel(){if(game!=null&&game.Placement.Stage==ARSetupStage.Confirmed)ARPlanePresentation.VisualizationEnabled=false;operation++;busy=false;if(ghost!=null)Destroy(ghost);ghost=null;Valid=false;gesture=false;Hint="";}
        public void Deselect(){Selected=null;}
        public void Rotate(float delta){if(busy)return;yaw+=delta;nextRaycast=0;}
        public void Resize(float multiplier){if(busy)return;scale=Mathf.Clamp(scale*multiplier,game.Balance.minTurretScale,game.Balance.maxTurretScale);nextRaycast=0;}
        public bool Validate(Pose pose)
        {return Validate(pose,scale,type);}
        bool Validate(Pose pose,float modelScale,int kind)
        {return game.CanSimulate&&game.World.Fits(pose,game.Balance.turretHalfExtent*modelScale)&&!game.World.Overlaps(pose.position,game.Balance.turretHalfExtent*modelScale)&&game.Energy>=game.Balance.turrets[kind].cost;}
        void Update()
        {
            if(game==null||!game.CanSimulate)return;
            var touches=Touch.activeTouches;
            if(Active&&touches.Count==2)
            {
                Vector2 a=touches[0].screenPosition,b=touches[1].screenPosition;
                if(!OverUI(a)&&!OverUI(b))
                {
                    if(gesture){Rotate(Vector2.SignedAngle(previousB-previousA,b-a));float before=Vector2.Distance(previousA,previousB);if(before>10)Resize(Vector2.Distance(a,b)/before);}
                    gesture=true;previousA=a;previousB=b;
                }
            }
            else
            {
                gesture=false;
                if(touches.Count==1&&!OverUI(touches[0].screenPosition))
                {
                    if(Active){screen=touches[0].screenPosition;nextRaycast=0;}
                }
#if UNITY_EDITOR
                var mouse=Mouse.current;if(mouse!=null&&touches.Count==0&&mouse.leftButton.isPressed&&!OverUI(mouse.position.ReadValue()))
                {if(Active){screen=mouse.position.ReadValue();nextRaycast=0;}else if(mouse.leftButton.wasPressedThisFrame)TrySelect(mouse.position.ReadValue());}
#endif
            }
            if(!Active||Time.unscaledTime<nextRaycast)return;nextRaycast=Time.unscaledTime+.08f;RefreshGhost();
        }
        void RefreshGhost()
        {
            hits.Clear();bool hit=game.RaycastManager.Raycast(screen,hits,TrackableType.PlaneWithinPolygon)&&hits.Count>0;
            candidate=new Pose(hit?hits[0].pose.position:game.ARCamera.transform.position+game.ARCamera.transform.forward*.8f,Quaternion.Euler(0,yaw,0));
            bool horizontal=hit&&ARPlaneGeometry.IsHorizontalPlacementSurface(game.PlaneManager.GetPlane(hits[0].trackableId));
            Valid=horizontal&&Validate(candidate);ghost.transform.SetPositionAndRotation(candidate.position,candidate.rotation);ghost.transform.localScale=Vector3.one*scale;
            Hint=!horizontal?"Наведите на обнаруженный пол или стол":game.Energy<game.Balance.turrets[type].cost?"Недостаточно энергии":!game.World.Fits(candidate,game.Balance.turretHalfExtent*scale)?"Основание выходит за границу поверхности":game.World.Overlaps(candidate.position,game.Balance.turretHalfExtent*scale)?"Слишком близко к ядру или другой турели":"Место допустимо. Два пальца: поворот и масштаб";
            if(Valid!=lastValid){foreach(var r in ghostRenderers)r.sharedMaterial=Valid?game.Catalog.validPreview:game.Catalog.invalidPreview;lastValid=Valid;}
        }
        public async void Confirm()
        {
            if(!Active||busy)return;RefreshGhost();if(!Valid)return;
            int request=++operation;int epoch=game.Epoch;int chosenType=type;float chosenScale=scale;var pose=candidate;busy=true;ARAnchor anchor=null;GameObject created=null;int paid=0;
            try
            {
                var result=await game.AnchorManager.TryAddAnchorAsync(pose);anchor=result.value;
                if(!result.status.IsSuccess()||anchor==null){Hint="Не удалось создать привязку. Повторите установку";return;}
                var actual=new Pose(anchor.transform.position,pose.rotation);
                if(this==null||request!=operation||epoch!=game.Epoch||!Active||!Validate(actual,chosenScale,chosenType))return;
                int cost=game.Balance.turrets[chosenType].cost;if(!game.TrySpend(cost))return;paid=cost;
                created=Instantiate(game.Catalog.turrets[chosenType],anchor.transform,false);created.transform.localScale=Vector3.one*chosenScale;
                created.transform.rotation=pose.rotation;var turret=created.GetComponent<RiftTurret>();turret.Initialize(game,chosenType,anchor);game.RegisterTurret(turret);game.Audio.Play(game.Catalog.build,actual.position,.7f);
                anchor=null;created=null;paid=0;Cancel();
            }
            catch(Exception ex){if(game!=null){game.HUD.Notify("Не удалось установить турель. Повторите попытку");Debug.LogWarning("Rift Defense: turret anchor: "+ex.Message);}}
            finally
            {
                if(created!=null)Destroy(created);if(paid>0&&epoch==game.Epoch)game.AddEnergy(paid);if(anchor!=null)game.RemoveAnchor(anchor);
                if(this!=null&&request==operation)busy=false;
            }
        }
        public void TrySelect(Vector2 position)
        {
            if(game==null||!game.CanSimulate||Active||OverUI(position))return;Physics.SyncTransforms();
            if(!Physics.Raycast(game.ARCamera.ScreenPointToRay(position),out var hit,15))return;
            var turret=hit.collider.GetComponentInParent<RiftTurret>();Selected=turret!=null&&turret.Entity!=null&&turret.Entity.Alive?turret:null;
        }
        bool OverUI(Vector2 position)
        {
            if(EventSystem.current==null)return false;uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=position},uiHits);return uiHits.Count>0;
        }
    }
}

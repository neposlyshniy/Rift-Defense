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
        readonly List<ARRaycastHit> hits=new();readonly ARPlacementGestures gestures=new();
        RiftGame game;GameObject ghost;Renderer[] ghostRenderers;int type,operation;float yaw,scale=1,nextRaycast;bool busy,lastValid,hasCandidate,acceptedHit;
        Pose candidate;public bool Active=>ghost!=null;public bool Valid {get;private set;}public bool Busy=>busy;
        public RiftTurret Selected {get;private set;}
        public string Hint {get;private set;}="";
        public int Type=>type;public float Scale=>scale;public Vector3 CandidatePosition=>candidate.position;
        public void Initialize(RiftGame game){this.game=game;}
        void OnEnable(){EnhancedTouchSupport.Enable();}
        void OnDisable(){gestures.Reset();EnhancedTouchSupport.Disable();}
        public void Begin(int kind)
        {
            if(!game.CanSimulate||kind<0||kind>=game.Catalog.turrets.Length)return;Cancel();Selected=null;type=kind;scale=1;yaw=game.ARCamera.transform.eulerAngles.y;
            ghost=Instantiate(game.Catalog.turrets[type]);ghost.name="Предпросмотр турели";ghostRenderers=ghost.GetComponentsInChildren<Renderer>(true);
            foreach(var col in ghost.GetComponentsInChildren<Collider>(true))col.enabled=false;
            var entity=ghost.GetComponent<RiftEntity>();if(entity!=null&&entity.healthBar!=null)entity.healthBar.gameObject.SetActive(false);
            foreach(var renderer in ghostRenderers)renderer.sharedMaterial=game.Catalog.invalidPreview;
            ARPlanePresentation.VisualizationEnabled=true;
            hasCandidate=acceptedHit=false;ghost.SetActive(false);nextRaycast=0;lastValid=false;Hint="Коснитесь пола или стола";game.Audio.UI();
        }
        public void Cancel(){if(game!=null&&game.Placement.Stage==ARSetupStage.Confirmed)ARPlanePresentation.VisualizationEnabled=false;operation++;busy=false;if(ghost!=null)Destroy(ghost);ghost=null;Valid=false;hasCandidate=false;gestures.Reset();Hint="";}
        public void Deselect(){Selected=null;}
        public void Rotate(float delta){if(busy)return;yaw+=delta;nextRaycast=0;}
        public void Resize(float multiplier){if(busy)return;scale=Mathf.Clamp(scale*multiplier,game.Balance.minTurretScale,game.Balance.maxTurretScale);nextRaycast=0;}
        public bool Validate(Pose pose)
        {return Validate(pose,scale,type);}
        bool Validate(Pose pose,float modelScale,int kind)
        {return game.CanSimulate&&game.World.Fits(pose,game.Balance.turretHalfExtent*modelScale)&&!game.World.Overlaps(pose.position,game.Balance.turretHalfExtent*modelScale)&&game.Energy>=game.Balance.turrets[kind].cost;}
        void Update()
        {
            if(game==null||!game.CanSimulate||game.HUD.ModalVisible||busy){gestures.Reset();return;}
            if(!game.HUD.ConstructionInputBlocked)gestures.Tick(Active,SelectPosition,(angle,factor)=>{Rotate(angle);Resize(factor);},TrySelect);
            else gestures.Reset();
            if(Active&&Time.unscaledTime>=nextRaycast){nextRaycast=Time.unscaledTime+.1f;RefreshGhost();}
        }
        public void SelectPosition(Vector2 screenPosition)
        {
            if(!Active||busy||gestures.OverUI(screenPosition)||!game.CanSimulate)return;
            hits.Clear();
            if(!game.RaycastManager.Raycast(screenPosition,hits,TrackableType.PlaneWithinPolygon)||hits.Count==0)
            {acceptedHit=false;Valid=false;Hint="Коснитесь обнаруженной поверхности";SetPreviewMaterial(false);return;}
            var hit=hits[0];acceptedHit=false;candidate=new Pose(hit.pose.position,Quaternion.Euler(0,yaw,0));hasCandidate=true;
            ghost.SetActive(true);
            if(!ARPlaneGeometry.IsHorizontalPlacementSurface(game.PlaneManager.GetPlane(hit.trackableId)))
            {Valid=false;Hint="Выберите горизонтальную поверхность";ApplyPose();SetPreviewMaterial(false);return;}
            acceptedHit=true;ARPlanePresentation.Focus(game.PlaneManager.GetPlane(hit.trackableId),candidate.position);RefreshGhost();
        }
        void ApplyPose(){ghost.transform.SetPositionAndRotation(candidate.position,Quaternion.Euler(0,yaw,0));ghost.transform.localScale=Vector3.one*scale;}
        void SetPreviewMaterial(bool valid)
        {
            if(valid==lastValid)return;foreach(var r in ghostRenderers)r.sharedMaterial=valid?game.Catalog.validPreview:game.Catalog.invalidPreview;lastValid=valid;
        }
        void RefreshGhost()
        {
            if(!Active||!hasCandidate){Valid=false;return;}
            // Revalidate the stored world pose as boundaries refine; never reproject an old screen point.
            candidate.rotation=Quaternion.Euler(0,yaw,0);Valid=acceptedHit&&Validate(candidate);ApplyPose();
            Hint=!acceptedHit?"Коснитесь пола или стола":game.Energy<game.Balance.turrets[type].cost?"Недостаточно энергии":!game.World.Fits(candidate,game.Balance.turretHalfExtent*scale)?"Основание за границей поверхности":game.World.Overlaps(candidate.position,game.Balance.turretHalfExtent*scale)?"Слишком близко к игровым объектам":"Можно установить · два пальца: поворот и масштаб";
            SetPreviewMaterial(Valid);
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
            if(game==null||!game.CanSimulate||Active||gestures.OverUI(position)||game.HUD.ConstructionInputBlocked)return;Physics.SyncTransforms();
            if(!Physics.Raycast(game.ARCamera.ScreenPointToRay(position),out var hit,15))return;
            var turret=hit.collider.GetComponentInParent<RiftTurret>();Selected=turret!=null&&turret.Entity!=null&&turret.Entity.Alive?turret:null;
        }
    }
}

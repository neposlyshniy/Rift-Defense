using System;
using System.Collections.Generic;
using RiftDefense.AR;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace RiftDefense.Game
{
    public enum RiftPhase { Menu,Settings,ARSetup,Preparation,Wave,Paused,Victory,Defeat,Difficulty }
    [DefaultExecutionOrder(-250)]
    public sealed class RiftGame : MonoBehaviour
    {
        [SerializeField] RiftCatalog catalog;
        [SerializeField] ARPlacementController placement;
        [SerializeField] ARScanDiagnostics diagnostics;
        [SerializeField] Camera arCamera,menuCamera;
        [SerializeField] GameObject sessionRoot,rigRoot,placementRoot,legacyUI,scanPanel,menuStage;
        [SerializeField] ARSession session;
        [SerializeField] ARPlaneManager planeManager;
        [SerializeField] ARRaycastManager raycastManager;
        [SerializeField] ARAnchorManager anchorManager;
        [SerializeField] RiftHUD hud;
        public RiftCatalog Catalog=>catalog;public RiftBalance Balance=>catalog.balance;public Camera ARCamera=>arCamera;
        public ARPlaneManager PlaneManager=>planeManager;public ARRaycastManager RaycastManager=>raycastManager;public ARAnchorManager AnchorManager=>anchorManager;
        public ARPlacementController Placement=>placement;public RiftHUD HUD=>hud;
        public RiftAudio Audio {get;private set;}public RiftPool Pool {get;private set;}public RiftEffects Effects {get;private set;}
        public RiftWorldQueries World {get;private set;}public RiftConstruction Construction {get;private set;}
        public RiftPhase Phase {get;private set;}=RiftPhase.Menu;
        public RiftEntity Core {get;private set;}
        public RiftDifficulty CurrentDifficulty {get;private set;}=RiftDifficulty.Normal;
        public RiftDifficulty SelectedDifficulty {get;private set;}=RiftDifficulty.Normal;
        public RiftDifficultyProfile DifficultyProfile=>RiftDifficultyProfile.For(CurrentDifficulty);
        public List<RiftEnemy> Enemies {get;}=new(32);public List<RiftTurret> Turrets {get;}=new(32);public List<RiftPortal> Portals {get;}=new(4);
        readonly List<RiftProjectile> projectiles=new(64);readonly List<int> spawnQueue=new(40);
        RiftPhase beforePause,settingsReturn;GameObject weapon;Vector3 weaponHome;int spawnIndex;float spawnClock,shotClock,reloadClock,recoil,elapsed;
        bool portalBusy;float uiClock;
        public int Epoch {get;private set;}public int Energy {get;private set;}public int Wave {get;private set;}public int CompletedWaves {get;private set;}
        public int Kills {get;private set;}public int Built {get;private set;}public int Shots {get;private set;}public int Hits {get;private set;}public int Ammo {get;private set;}
        public Vector3 ArenaOrigin {get;private set;}
        public Vector3 ArenaForward {get;private set;}=Vector3.forward;
        public float ReloadProgress=>Reloading?1-Mathf.Clamp01(reloadClock/Balance.reloadSeconds):1;
        public int Remaining=>Enemies.Count+Mathf.Max(0,spawnQueue.Count-spawnIndex);
        public bool Reloading=>reloadClock>0;public float Elapsed=>elapsed;public bool PortalBusy=>portalBusy;
        public bool SessionVisible=>Phase!=RiftPhase.Menu&&Phase!=RiftPhase.Difficulty&&!(Phase==RiftPhase.Settings&&settingsReturn==RiftPhase.Menu);
        public bool IsCombatPhase=>Phase==RiftPhase.Preparation||Phase==RiftPhase.Wave;
        public bool TrackingReady=>ARSession.state==ARSessionState.SessionTracking&&!diagnostics.IsPhysicalPortrait&&placement.PlacedAnchor!=null&&placement.PlacedAnchor.trackingState==TrackingState.Tracking;
        public bool CanSimulate=>IsCombatPhase&&TrackingReady&&Core!=null&&Core.Alive;
        public bool CanShoot=>CanSimulate&&!Construction.Active&&Construction.Selected==null&&!hud.BlocksCombatInput;
        public RiftEntity Boss {get{foreach(var enemy in Enemies)if(enemy.Type==3&&enemy.Entity.Alive)return enemy.Entity;return null;}}

        void Awake()
        {
            if(catalog==null||catalog.balance==null||placement==null||diagnostics==null||arCamera==null||menuCamera==null||sessionRoot==null||rigRoot==null||placementRoot==null||legacyUI==null||scanPanel==null||menuStage==null||session==null||planeManager==null||raycastManager==null||anchorManager==null||hud==null)
            {Debug.LogError("Rift Defense: game references incomplete",this);enabled=false;return;}
            var storage=new GameObject("Pooled game objects");storage.transform.SetParent(transform,false);Pool=new RiftPool(storage.transform);Effects=new RiftEffects(this);World=new RiftWorldQueries(this);
            Construction=gameObject.AddComponent<RiftConstruction>();Construction.Initialize(this);
            var audioObject=new GameObject("Rift audio listener");audioObject.transform.SetParent(transform,false);Audio=audioObject.AddComponent<RiftAudio>();Audio.Initialize(this);
            hud.Initialize(this);SetSessionVisible(false);RiftSettings.Load();CurrentDifficulty=SelectedDifficulty=RiftSettings.Difficulty;Energy=Balance.startingEnergy;Ammo=Balance.magazine;hud.Refresh();
        }
        void Start(){RiftSettings.Apply();}
        void SetSessionVisible(bool visible)
        {
            session.enabled=false;
            if(!visible){placementRoot.SetActive(false);rigRoot.SetActive(false);sessionRoot.SetActive(false);}
            else {sessionRoot.SetActive(true);rigRoot.SetActive(true);placementRoot.SetActive(true);session.enabled=true;}
            legacyUI.SetActive(visible);menuCamera.gameObject.SetActive(!visible);menuStage.SetActive(!visible);
        }
        public void OpenDifficultySelection()
        {
            if(Phase!=RiftPhase.Menu)return;
            SelectedDifficulty=RiftSettings.Difficulty;Phase=RiftPhase.Difficulty;hud.RefreshDifficulty();hud.Refresh();
        }
        public void SelectDifficulty(RiftDifficulty value)
        {
            if(Phase!=RiftPhase.Difficulty)return;
            SelectedDifficulty=(RiftDifficulty)Mathf.Clamp((int)value,0,2);RiftSettings.SelectDifficulty(SelectedDifficulty);hud.RefreshDifficulty();
        }
        public void ConfirmDifficulty()
        {
            if(Phase!=RiftPhase.Difficulty)return;
            CurrentDifficulty=SelectedDifficulty;StartGame();
        }
        public void StartGame()
        {
            ClearSession();Audio.UI();Phase=RiftPhase.ARSetup;Energy=Balance.startingEnergy;Ammo=Balance.magazine;Wave=CompletedWaves=Kills=Built=Shots=Hits=0;elapsed=0;
            SetSessionVisible(true);placement.SetFootprint(Balance.coreHalfExtent,Balance.minCoreScale,Balance.maxCoreScale);placement.ResetPlacement();scanPanel.SetActive(true);session.Reset();RiftSettings.Apply();Audio.SetMusic(true);hud.Notify("Наведите камеру на стол или пол");hud.Refresh();
        }
        public void ReturnToMenu()
        {ClearSession();Audio.UI();Phase=RiftPhase.Menu;SetSessionVisible(false);Audio.SetMusic(false);hud.Refresh();}
        void ClearSession()
        {
            Epoch++;portalBusy=false;hud.ResetSessionUI();Construction.Cancel();Construction.Deselect();
            Effects.Clear();foreach(var turret in Turrets)if(turret!=null)RemoveAnchor(turret.Anchor);Turrets.Clear();
            foreach(var portal in Portals)if(portal!=null)RemoveAnchor(portal.GetComponentInParent<ARAnchor>());Portals.Clear();
            projectiles.Clear();Enemies.Clear();Pool.ClearActive();spawnQueue.Clear();spawnIndex=0;
            placement.ResetPlacement();Core=null;if(weapon!=null)Destroy(weapon);weapon=null;reloadClock=shotClock=0;Audio.StopWorld();
        }
        void Update()
        {
            if(!enabled||Pool==null)return;
            if(menuStage.activeSelf!=(Phase==RiftPhase.Menu))menuStage.SetActive(Phase==RiftPhase.Menu);
            placement.InteractionEnabled=Phase==RiftPhase.ARSetup&&!hud.ModalVisible;
            if(Phase==RiftPhase.ARSetup&&placement.Stage==ARSetupStage.Confirmed&&placement.PlacedObject!=null)
            {
                Core=placement.PlacedObject.GetComponent<RiftEntity>();if(Core==null){Debug.LogError("Core prefab lacks RiftEntity");return;}
                ArenaOrigin=arCamera.transform.position;ArenaForward=Vector3.ProjectOnPlane(arCamera.transform.forward,Vector3.up).normalized;if(ArenaForward.sqrMagnitude<.5f)ArenaForward=Vector3.forward;
                Core.Initialize(this,RiftEntityKind.Core,DifficultyProfile.CoreHealth);scanPanel.SetActive(false);Phase=RiftPhase.Preparation;
                weapon=Instantiate(catalog.blaster,arCamera.transform,false);weapon.transform.localPosition=weaponHome=new Vector3(.105f,-.075f,.42f);weapon.transform.localRotation=Quaternion.Euler(0,180,0);
                Audio.Play(catalog.build,Core.Aim,.6f);Audio.SetHum(true);hud.Notify("Ядро закреплено. Постройте турели и начните первую волну");hud.Refresh();
            }
            float dt=Time.deltaTime;
            if(CanSimulate)
            {
                elapsed+=dt;shotClock=Mathf.Max(0,shotClock-dt);
                if(reloadClock>0){reloadClock-=dt;if(reloadClock<=0){Ammo=Balance.magazine;hud.Notify("Бластер заряжен");}}
                if(hud.FireHeld)Fire();
                Core.TickVisual(dt,arCamera);
                for(int i=Enemies.Count-1;i>=0&&CanSimulate;i--)Enemies[i].Tick(dt);
                for(int i=Turrets.Count-1;i>=0&&CanSimulate;i--){var turret=Turrets[i];if(turret==null){Turrets.RemoveAt(i);continue;}turret.Tick(dt);}
                for(int i=projectiles.Count-1;i>=0&&CanSimulate;i--)projectiles[i].Tick(dt);
                if(Phase==RiftPhase.Wave)TickWave(dt);
                Effects.Tick(dt);
            }
            else {hud.FireHeld=false;if(Phase==RiftPhase.Victory||Phase==RiftPhase.Defeat)Effects.Tick(Time.unscaledDeltaTime);}
            if(SessionVisible&&Phase!=RiftPhase.Paused&&Phase!=RiftPhase.Settings)
                for(int i=Portals.Count-1;i>=0;i--){var portal=Portals[i];if(portal==null){Portals.RemoveAt(i);continue;}portal.Tick(dt);if(portal.IsClosed){Portals.RemoveAt(i);RemoveAnchor(portal.GetComponentInParent<ARAnchor>());}}
            if(weapon!=null)
            {
                bool show=CanShoot;if(weapon.activeSelf!=show)weapon.SetActive(show);recoil=Mathf.MoveTowards(recoil,0,Time.unscaledDeltaTime*4);
                float reloadPose=Reloading?Mathf.Sin(Mathf.PI*ReloadProgress):0;
                weapon.transform.localPosition=weaponHome+new Vector3(0,recoil*.009f-reloadPose*.025f,-recoil*.032f);weapon.transform.localRotation=Quaternion.Euler(-recoil*6,180,reloadPose*22);
            }
            if(Time.unscaledTime>=uiClock){uiClock=Time.unscaledTime+.1f;hud.Refresh();}
        }
        public void Fire()
        {
            if(!CanShoot||shotClock>0||Reloading)return;
            if(Ammo<=0){Reload();return;}Ammo--;Shots++;shotClock=Balance.shotInterval;recoil=1;
            Physics.SyncTransforms();Ray ray=arCamera.ViewportPointToRay(new Vector3(.5f,.5f,0));Vector3 point=ray.GetPoint(8);bool hitEnemy=false;
            if(Physics.Raycast(ray,out var hit,12))
            {
                point=hit.point;var entity=hit.collider.GetComponentInParent<RiftEntity>();
                if(entity!=null&&(entity.Kind==RiftEntityKind.Enemy||entity.Kind==RiftEntityKind.Boss)&&entity.Alive)
                {Hits++;hitEnemy=true;entity.Damage(Balance.playerDamage);hud.ShowHit();}
            }
            var muzzle=weapon==null?arCamera.transform.position+arCamera.transform.forward*.15f:weapon.transform.position+arCamera.transform.forward*.15f;
            Effects.Beam(muzzle,point,Color.cyan,.009f,.08f);if(hitEnemy)Audio.Play(catalog.impact,point,.35f);Audio.Play(catalog.shot,arCamera.transform.position,.4f,false);
        }
        public void Reload()
        {if(!CanShoot||Reloading||Ammo>=Balance.magazine)return;reloadClock=Balance.reloadSeconds;hud.FireHeld=false;Audio.Play(catalog.reload,arCamera.transform.position,.65f,false,1.6f/Balance.reloadSeconds);}
        public bool TrySpend(int amount){if(!CanSimulate||amount<0||Energy<amount){hud.Notify("Недостаточно энергии или нет отслеживания");return false;}Energy-=amount;hud.Refresh();return true;}
        public void AddEnergy(int amount){Energy+=Mathf.Max(0,amount);hud.Notify("+"+amount+" энергии");}
        public void RegisterTurret(RiftTurret turret){Turrets.Add(turret);Built++;Effects.Burst(turret.Entity.Aim,Color.cyan,.3f);}
        public RiftEnemy ClosestEnemy(Vector3 origin,float range)
        {RiftEnemy closest=null;float best=range*range;foreach(var e in Enemies){if(e==null||!e.Entity.Alive)continue;float d=(e.Entity.Aim-origin).sqrMagnitude;if(d<best){best=d;closest=e;}}return closest;}
        public RiftEntity ChooseEnemyTarget(int type,Vector3 position)
        {
            RiftEntity target=Core;float best=type==1?float.MaxValue:Core==null?float.MaxValue:(Core.Aim-position).sqrMagnitude;
            if(type!=0)foreach(var t in Turrets)if(t!=null&&t.Entity.Alive){float distance=(t.Entity.Aim-position).sqrMagnitude;if(distance<best){target=t.Entity;best=distance;}}
            return target;
        }
        public void LaunchProjectile(Vector3 origin,RiftEntity target,float damage,float speed,float splash,bool friendly)
        {
            if(target==null||!target.Alive)return;
            // Bound projectiles. The attack still lands when the cosmetic projectile budget is exhausted.
            if(projectiles.Count>=48){ResolveProjectileHit(target,damage,splash);return;}
            var obj=Pool.Take(catalog.projectile,origin,Quaternion.identity);var p=obj.GetComponent<RiftProjectile>();p.Launch(this,target,damage,speed,splash,friendly);projectiles.Add(p);
        }
        public void ReturnProjectile(RiftProjectile p){projectiles.Remove(p);Pool.Return(p.gameObject);}
        public void ResolveProjectileHit(RiftEntity target,float damage,float splash)
        {
            if(target==null||!target.Alive)return;Vector3 goal=target.Aim;
            if(splash<=0){target.Damage(damage);return;}
            for(int i=Enemies.Count-1;i>=0;i--){var e=Enemies[i];if(e!=null&&e.Entity.Alive&&Vector3.Distance(e.Entity.Aim,goal)<=splash)e.Entity.Damage(damage);}
        }
        public void EntityDestroyed(RiftEntity entity)
        {
            Vector3 position=entity.Aim;Effects.Burst(position,entity.Kind==RiftEntityKind.Core?Color.cyan:new Color(1,.3f,.04f),entity.Kind==RiftEntityKind.Boss?.8f:.35f);Audio.Play(catalog.explosion,position,.6f);
            if(entity.Kind==RiftEntityKind.Core){Finish(false);return;}
            if(entity.Kind==RiftEntityKind.Turret){RemoveTurret(entity.GetComponent<RiftTurret>(),true);return;}
            var enemy=entity.GetComponent<RiftEnemy>();if(!Enemies.Remove(enemy))return;Kills++;AddEnergy(DifficultyProfile.Reward(Balance.enemies[enemy.Type].reward));Pool.Return(entity.gameObject);
        }
        public void RemoveTurret(RiftTurret turret,bool destroyed)
        {if(turret==null||!Turrets.Remove(turret))return;if(Construction.Selected==turret)Construction.Deselect();RemoveAnchor(turret.Anchor);hud.Refresh();}
        public void RemoveAnchor(ARAnchor anchor)
        {if(anchor==null)return;if(anchorManager.isActiveAndEnabled&&anchorManager.subsystem!=null&&anchorManager.TryRemoveAnchor(anchor))return;Destroy(anchor.gameObject);}
        public bool IsSpawnSafe(Vector3 point)
        {
            if(arCamera==null)return false;Vector3 d=point-arCamera.transform.position;float distance=d.magnitude;
            return distance>Balance.portalMinCameraDistance&&!(distance<1.5f&&Vector3.Dot(d.normalized,arCamera.transform.forward)>.8f);
        }
        public async void StartWave()
        {
            if(Phase!=RiftPhase.Preparation||!CanSimulate||portalBusy||Portals.Count>0||Wave>=Balance.waves.Length||Construction.Active)return;
            Construction.Deselect();portalBusy=true;int epoch=Epoch;int nextWave=Wave+1;
            World.BeginPortalLayout();
            try
            {
                for(int i=0;i<3;i++)
                {
                    if(epoch!=Epoch||Phase!=RiftPhase.Preparation||!TrackingReady)break;
                    if(!World.PortalPose(i,3,out var pose))continue;
                    var result=await anchorManager.TryAddAnchorAsync(pose);var anchor=result.value;
                    if(epoch!=Epoch||Phase!=RiftPhase.Preparation||!TrackingReady||!result.status.IsSuccess()||anchor==null){RemoveAnchor(anchor);continue;}
                    if(!World.ValidPortalPosition(anchor.transform.position)){RemoveAnchor(anchor);continue;}
                    var obj=Instantiate(catalog.portal,anchor.transform,false);var portal=obj.GetComponent<RiftPortal>();portal.Open();Portals.Add(portal);Audio.Play(catalog.portalOpen,anchor.transform.position,.55f);
                }
                if(epoch!=Epoch)return;
                if(Portals.Count==0||Phase!=RiftPhase.Preparation||!TrackingReady){hud.Notify("Не удалось закрепить порталы. Восстановите отслеживание и повторите запуск волны");return;}
                Wave=nextWave;var wave=Balance.waves[Wave-1];spawnQueue.Clear();
                for(int i=0;i<wave.scouts;i++)spawnQueue.Add(0);for(int i=0;i<wave.assaults;i++)spawnQueue.Add(1);for(int i=0;i<wave.heavies;i++)spawnQueue.Add(2);
                for(int i=spawnQueue.Count-1;i>0;i--){int j=UnityEngine.Random.Range(0,i+1);(spawnQueue[i],spawnQueue[j])=(spawnQueue[j],spawnQueue[i]);}
                if(wave.boss)spawnQueue.Add(3);spawnIndex=0;spawnClock=1;Phase=RiftPhase.Wave;Audio.Play(catalog.waveStart,Core.Aim,.7f,false);hud.Notify("Волна "+Wave+" началась");
            }
            catch(Exception ex){if(epoch==Epoch){hud.Notify("Порталы не готовы. Повторите запуск волны");Debug.LogWarning("Rift Defense portals: "+ex.Message);}}
            finally{if(epoch==Epoch)portalBusy=false;}
        }
        void TickWave(float dt)
        {
            spawnClock-=dt;
            if(spawnIndex<spawnQueue.Count&&Enemies.Count<Balance.maxActiveEnemies&&spawnClock<=0)
            {
                RiftPortal portal=null;
                for(int i=0;i<Portals.Count;i++){var p=Portals[(i+spawnIndex)%Portals.Count];if(p==null)continue;var anchor=p.GetComponentInParent<ARAnchor>();if(p.IsOpen&&anchor!=null&&anchor.trackingState==TrackingState.Tracking&&IsSpawnSafe(p.transform.position)){portal=p;break;}}
                if(portal!=null)
                {
                    int type=spawnQueue[spawnIndex++];var obj=Pool.Take(catalog.enemies[type],portal.transform.position+portal.transform.forward*.15f,portal.transform.rotation);
                    var enemy=obj.GetComponent<RiftEnemy>();enemy.Initialize(this,type);Enemies.Add(enemy);Effects.Burst(obj.transform.position,new Color(.7f,.2f,1),.25f);spawnClock=Balance.spawnInterval*Balance.waves[Wave-1].cadence;
                }
            }
            if(spawnIndex>=spawnQueue.Count&&Enemies.Count==0)
            {
                CompletedWaves=Wave;AddEnergy(DifficultyProfile.Reward(Balance.waves[Wave-1].reward));foreach(var p in Portals){p.Close();Audio.Play(catalog.portalClose,p.transform.position,.3f);}
                spawnQueue.Clear();spawnIndex=0;Audio.Play(catalog.waveEnd,Core.Aim,.6f,false);
                if(Wave>=Balance.waves.Length)Finish(true);else {Phase=RiftPhase.Preparation;hud.Notify("Волна пройдена. Улучшайте оборону и начинайте следующую");}
            }
        }
        void Finish(bool won)
        {
            if(Phase==RiftPhase.Victory||Phase==RiftPhase.Defeat)return;Phase=won?RiftPhase.Victory:RiftPhase.Defeat;hud.FireHeld=false;Construction.Cancel();Construction.Deselect();
            foreach(var portal in Portals)portal.Close();Audio.SetHum(false);Audio.Play(won?catalog.victory:catalog.defeat,Vector3.zero,.8f,false);
            if(Core!=null&&!won)foreach(var renderer in Core.GetComponentsInChildren<Renderer>())renderer.enabled=false;hud.Refresh();
        }
        public void Pause()
        {if(Phase!=RiftPhase.ARSetup&&!IsCombatPhase)return;beforePause=Phase;Phase=RiftPhase.Paused;hud.FireHeld=false;Audio.UI();hud.Refresh();}
        public void Resume(){if(Phase!=RiftPhase.Paused)return;Phase=beforePause;Audio.UI();hud.Refresh();}
        public void OpenSettings(){if(Phase!=RiftPhase.Menu&&Phase!=RiftPhase.Paused)return;settingsReturn=Phase;Phase=RiftPhase.Settings;Audio.UI();hud.RefreshSettings();hud.Refresh();}
        public void CloseSettings(){if(Phase!=RiftPhase.Settings)return;hud.SaveSettings();Phase=settingsReturn;Audio.UI();hud.Refresh();}
        void OnApplicationPause(bool paused){if(paused&&enabled&&hud!=null)Pause();}
        public void Quit()
        {
            Application.Quit();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying=false;
#endif
        }
    }
}


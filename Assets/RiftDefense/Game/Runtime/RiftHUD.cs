using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using RiftDefense.AR;
namespace RiftDefense.Game
{
    public sealed class RiftHUD : MonoBehaviour
    {
        public GameObject menuPanel,settingsPanel,pausePanel,resultPanel,combatPanel,setupPanel,buildChoices,buildControls,managePanel,bossPanel,hitMarker;
        public TMP_Text coreText,energyText,waveText,ammoText,stateText,toastText,resultTitle,resultStats,buildHint,manageTitle,manageStats,bossText,qualityText;
        public Image coreFill,bossFill,damageOverlay;
        public Button start,settingsMenu,quit,resume,settingsPause,menuPause,restart,menuResult,backSettings,pauseGame,fire,reload,buildToggle,startWave;
        public Button confirmBuild,cancelBuild,rotateBuildLeft,rotateBuildRight,scaleBuildDown,scaleBuildUp,upgrade,repair,sell,closeManage;
        public Button rotateCoreLeft,rotateCoreRight,scaleCoreDown,scaleCoreUp;
        public Button[] turretChoices,qualityChoices;public Slider musicSlider,effectsSlider,masterSlider;public Toggle diagnosticsToggle;public Image reloadFill;
        public GameObject difficultyPanel;public Button[] difficultyChoices;public Button confirmDifficulty,backDifficulty;public TMP_Text difficultyDescription;
        RiftGame game;float toastUntil,hitUntil,damageUntil;bool choicesVisible;int selectedQuality;
        public bool FireHeld {get;set;}
        public void Initialize(RiftGame game)
        {
            var version=transform.Find("Safe Area/Main menu/Version");
            if(version!=null&&version.TryGetComponent<TMP_Text>(out var label))
                label.text="AR / "+Application.version+"   ·   "+(Application.isEditor?"XR SIMULATION":Application.platform==RuntimePlatform.IPhonePlayer?"iOS":"ANDROID");
            if(Application.platform==RuntimePlatform.IPhonePlayer)quit.gameObject.SetActive(false);
            this.game=game;Bind(start,game.OpenDifficultySelection);Bind(settingsMenu,game.OpenSettings);Bind(quit,game.Quit);
            for(int i=0;i<difficultyChoices.Length;i++){int index=i;Bind(difficultyChoices[i],()=>game.SelectDifficulty((RiftDifficulty)index));}
            Bind(confirmDifficulty,game.ConfirmDifficulty);Bind(backDifficulty,game.ReturnToMenu);
            Bind(resume,game.Resume);Bind(settingsPause,game.OpenSettings);Bind(menuPause,game.ReturnToMenu);
            Bind(restart,game.StartGame);Bind(menuResult,game.ReturnToMenu);Bind(backSettings,game.CloseSettings);Bind(pauseGame,game.Pause);
            Bind(reload,game.Reload);Bind(buildToggle,()=>{choicesVisible=!choicesVisible;game.Construction.Cancel();game.Construction.Deselect();Refresh();});
            Bind(startWave,game.StartWave);
            for(int i=0;i<turretChoices.Length;i++){int type=i;Bind(turretChoices[i],()=>{choicesVisible=false;game.Construction.Begin(type);Refresh();});}
            Bind(confirmBuild,game.Construction.Confirm);Bind(cancelBuild,()=>{game.Construction.Cancel();Refresh();});
            Bind(rotateBuildLeft,()=>game.Construction.Rotate(-15));Bind(rotateBuildRight,()=>game.Construction.Rotate(15));Bind(scaleBuildDown,()=>game.Construction.Resize(.9f));Bind(scaleBuildUp,()=>game.Construction.Resize(1.1f));
            Bind(upgrade,()=>{var selected=game.Construction.Selected;if(selected!=null)selected.Upgrade();Refresh();});
            Bind(repair,()=>{var selected=game.Construction.Selected;if(selected!=null)selected.Repair();Refresh();});
            Bind(sell,()=>{var selected=game.Construction.Selected;if(selected!=null)selected.Sell();Refresh();});Bind(closeManage,()=>{game.Construction.Deselect();Refresh();});
            Bind(rotateCoreLeft,()=>game.Placement.AdjustPreview(-15,1));Bind(rotateCoreRight,()=>game.Placement.AdjustPreview(15,1));Bind(scaleCoreDown,()=>game.Placement.AdjustPreview(0,.9f));Bind(scaleCoreUp,()=>game.Placement.AdjustPreview(0,1.1f));
            for(int i=0;i<qualityChoices.Length;i++){int index=i;Bind(qualityChoices[i],()=>{selectedQuality=index;RefreshQualityLabel();});}
            masterSlider.onValueChanged.AddListener(RiftSettings.PreviewMaster);diagnosticsToggle.onValueChanged.AddListener(value=>{RiftSettings.SetDiagnostics(value);game.Audio.UI();});
            musicSlider.onValueChanged.AddListener(_=>RiftSettings.PreviewVolume(musicSlider.value,effectsSlider.value));effectsSlider.onValueChanged.AddListener(_=>RiftSettings.PreviewVolume(musicSlider.value,effectsSlider.value));
            var held=fire.gameObject.AddComponent<RiftHoldButton>();held.game=game;
        }
        void Bind(Button button,UnityEngine.Events.UnityAction action){button.onClick.AddListener(()=>{action();game.Audio.UI();});}
        public void ResetSessionUI(){choicesVisible=false;FireHeld=false;toastUntil=hitUntil=damageUntil=0;}
        static void Show(GameObject obj,bool value){if(obj.activeSelf!=value)obj.SetActive(value);}
        static void Text(TMP_Text label,string value){if(label.text!=value)label.text=value;}
        public void Notify(string text){Text(toastText,text);toastUntil=Time.unscaledTime+3;}
        public void ShowHit(){hitUntil=Time.unscaledTime+.18f;}
        public void DamageFlash(){damageUntil=Time.unscaledTime+.28f;}
        public void RefreshSettings(){masterSlider.SetValueWithoutNotify(RiftSettings.Master);diagnosticsToggle.SetIsOnWithoutNotify(RiftSettings.Diagnostics);musicSlider.SetValueWithoutNotify(RiftSettings.Music);effectsSlider.SetValueWithoutNotify(RiftSettings.Effects);selectedQuality=RiftSettings.Quality;RefreshQualityLabel();}
        void RefreshQualityLabel(){Text(qualityText,"Качество: "+new[]{"НИЗКОЕ","СРЕДНЕЕ","ВЫСОКОЕ"}[selectedQuality]);for(int i=0;i<qualityChoices.Length;i++)qualityChoices[i].interactable=i!=selectedQuality;}
        public void RefreshDifficulty(){Text(difficultyDescription,"Выбрано: "+RiftDifficultyProfile.For(game.SelectedDifficulty).Title);for(int i=0;i<difficultyChoices.Length;i++)difficultyChoices[i].interactable=i!=(int)game.SelectedDifficulty;}
        public void SaveSettings(){RiftSettings.Save(musicSlider.value,effectsSlider.value,selectedQuality);}
        public void Refresh()
        {
            if(game==null)return;var phase=game.Phase;bool combat=game.IsCombatPhase;bool building=game.Construction.Active;var selected=game.Construction.Selected;
            Show(difficultyPanel,phase==RiftPhase.Difficulty);Show(menuPanel,phase==RiftPhase.Menu);Show(settingsPanel,phase==RiftPhase.Settings);Show(pausePanel,phase==RiftPhase.Paused);Show(resultPanel,phase==RiftPhase.Victory||phase==RiftPhase.Defeat);
            Show(combatPanel,combat);Show(setupPanel,phase==RiftPhase.ARSetup&&game.Placement.Stage==ARSetupStage.Placement);Show(pauseGame.gameObject,phase==RiftPhase.ARSetup||combat);
            Show(buildChoices,combat&&choicesVisible&&!building&&selected==null);Show(buildControls,combat&&building);Show(managePanel,combat&&selected!=null&&!building);
            Show(fire.gameObject,combat&&!building&&selected==null);Show(reload.gameObject,combat&&!building&&selected==null);
            Show(startWave.gameObject,phase==RiftPhase.Preparation&&!building&&selected==null&&!choicesVisible);
            startWave.interactable=game.CanSimulate&&!game.PortalBusy&&game.Portals.Count==0;buildToggle.interactable=game.CanSimulate;
            confirmBuild.interactable=game.Construction.Valid&&!game.Construction.Busy&&game.CanSimulate;
            fire.interactable=game.CanShoot;reload.interactable=game.CanShoot&&!game.Reloading&&game.Ammo<game.Balance.magazine;
            Text(energyText,game.Energy.ToString());Text(waveText,"ВОЛНА  "+Mathf.Max(1,game.Wave)+" / 5   •   ЦЕЛИ  "+game.Remaining);
            if(game.Core!=null){Text(coreText,Mathf.CeilToInt(100*game.Core.Health/game.Core.MaxHealth)+"%");coreFill.fillAmount=game.Core.Health/game.Core.MaxHealth;}
            Text(ammoText,game.Reloading?"ЗАРЯДКА":""+game.Ammo+" / "+game.Balance.magazine);reloadFill.fillAmount=game.ReloadProgress;
            Text(stateText,!game.TrackingReady&&combat?"ОТСЛЕЖИВАНИЕ ПОТЕРЯНО · БОЙ ПРИОСТАНОВЛЕН":phase==RiftPhase.Preparation?game.PortalBusy?"Открываем порталы…":"ПОДГОТОВКА":game.Core!=null&&game.Core.Health<game.Core.MaxHealth*.25f?"КРИТИЧЕСКОЕ СОСТОЯНИЕ ЯДРА":"");
            Text(buildHint,game.Construction.Hint);
            for(int i=0;i<turretChoices.Length;i++){turretChoices[i].interactable=game.CanSimulate&&game.Energy>=game.Balance.turrets[i].cost;var label=turretChoices[i].GetComponentInChildren<TMP_Text>();Text(label,game.Balance.turrets[i].title+"\n"+game.Balance.turrets[i].cost+" ◇");}
            if(selected!=null&&selected.Entity!=null)
            {
                Text(manageTitle,game.Balance.turrets[selected.Type].title+" · уровень "+selected.Level+" / 3");Text(manageStats,"Здоровье: "+Mathf.CeilToInt(selected.Entity.Health)+" / "+Mathf.CeilToInt(selected.Entity.MaxHealth));
                int upgradeCost=game.Balance.UpgradeCost(selected.Type,selected.Level);int repairCost=game.Balance.RepairCost(selected.Type,selected.Entity.MaxHealth-selected.Entity.Health,selected.Entity.MaxHealth);
                Text(upgrade.GetComponentInChildren<TMP_Text>(),selected.Level>=3?"Максимум":"Улучшить · "+upgradeCost);Text(repair.GetComponentInChildren<TMP_Text>(),"Ремонт · "+repairCost);Text(sell.GetComponentInChildren<TMP_Text>(),"Продать · +"+Mathf.FloorToInt(selected.Invested*.6f));
                upgrade.interactable=game.CanSimulate&&selected.Level<3&&game.Energy>=upgradeCost;repair.interactable=game.CanSimulate&&selected.Entity.Health<selected.Entity.MaxHealth-.01f&&game.Energy>=repairCost;sell.interactable=game.CanSimulate;
            }
            var boss=game.Boss;Show(bossPanel,combat&&boss!=null);if(boss!=null){bossFill.fillAmount=boss.Health/boss.MaxHealth;Text(bossText,"КОМАНДИР РАЗЛОМА  ·  "+Mathf.CeilToInt(boss.Health));}
            if(phase==RiftPhase.Victory||phase==RiftPhase.Defeat)
            {
                Text(resultTitle,phase==RiftPhase.Victory?"РАЗЛОМ ЗАКРЫТ":"ЯДРО УНИЧТОЖЕНО");
                Text(resultStats,"Волн пройдено: "+game.CompletedWaves+" / 5\nРоботов уничтожено: "+game.Kills+"\nТурелей построено: "+game.Built+"\nПопадания: "+game.Hits+" / "+game.Shots+"\nВремя обороны: "+Mathf.FloorToInt(game.Elapsed/60)+" мин "+Mathf.FloorToInt(game.Elapsed%60)+" с");
            }
            Show(hitMarker,combat&&Time.unscaledTime<hitUntil);Show(toastText.gameObject,game.SessionVisible&&Time.unscaledTime<toastUntil&&phase!=RiftPhase.Settings);
            if(damageOverlay!=null){var c=damageOverlay.color;c.a=Mathf.Clamp01((damageUntil-Time.unscaledTime)/.28f)*.2f;damageOverlay.color=c;}
        }
    }
}



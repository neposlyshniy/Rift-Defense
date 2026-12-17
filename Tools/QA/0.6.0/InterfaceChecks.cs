using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RiftDefense.Game;
using RiftDefense.AR;
using KitWright.Editor.Tools.Scripting;
public class InterfaceChecks060:IKitWrightCommand
{
 public void Execute(ExecutionContext ctx){var g=UnityEngine.Object.FindFirstObjectByType<RiftGame>();if(g==null||g.Phase!=RiftPhase.Menu)throw new Exception("Completed suite/menu required");var h=g.HUD;int quality=RiftSettings.Quality;g.HUD.settingsMenu.onClick.Invoke();for(int i=0;i<3;i++){h.qualityChoices[i].onClick.Invoke();if(h.qualityText.text.Contains("FPS")||Application.targetFrameRate!=60||QualitySettings.vSyncCount!=0)throw new Exception("FPS policy regression");}h.qualityChoices[quality].onClick.Invoke();for(int i=0;i<4;i++){h.settingsTabs[i].onClick.Invoke();if(h.settingsPages.Count(p=>p.activeSelf)!=1||!h.settingsPages[i].activeSelf)throw new Exception("Settings category routing failed");}h.backSettings.onClick.Invoke();
 h.quit.onClick.Invoke();if(!h.ModalVisible||g.CanShoot)throw new Exception("Quit confirmation missing");h.cancelModal.onClick.Invoke();if(h.ModalVisible||g.Phase!=RiftPhase.Menu)throw new Exception("Quit cancel failed");
 var safe=h.transform.Find("Safe Area") as RectTransform;if(safe==null)throw new Exception("Safe Area missing");var adapter=safe.GetComponent<ARSafeArea>();var amin=safe.anchorMin;var amax=safe.anchorMax;var omin=safe.offsetMin;var omax=safe.offsetMax;int layouts=0,labels=0,buttons=0;
 var screens=new[]{h.menuPanel,h.difficultyPanel,h.settingsPanel,h.pausePanel,h.resultPanel,h.combatPanel,h.setupPanel};var active=screens.Select(p=>p.activeSelf).ToArray();var failures=new System.Collections.Generic.List<string>();
 try{
 adapter.enabled=false;
 // Real Unity RectTransform/TMP geometry at the usable sizes of 16:9 and both cutout orientations.
 foreach(var usable in new[]{new Vector2(1920,1080),new Vector2(2182.6f,1027.3f),new Vector2(2182.6f,1027.3f),new Vector2(1840,1060)}){
  safe.anchorMin=safe.anchorMax=new(.5f,.5f);safe.sizeDelta=usable;safe.anchoredPosition=Vector2.zero;
  foreach(var panel in screens)panel.SetActive(true);foreach(var page in h.settingsPages)page.SetActive(true);h.buildChoices.SetActive(true);h.buildControls.SetActive(true);h.managePanel.SetActive(true);h.modalPanel.SetActive(true);Canvas.ForceUpdateCanvases();
  foreach(var text in h.GetComponentsInChildren<TMP_Text>(true)){if(string.IsNullOrEmpty(text.text))continue;text.ForceMeshUpdate(true,true);labels++;if(text.isTextOverflowing)failures.Add("overflow "+text.transform.parent.name+"/"+text.name+" @"+usable);}
  foreach(var b in h.GetComponentsInChildren<Button>(true)){var corners=new Vector3[4];(b.transform as RectTransform).GetWorldCorners(corners);foreach(var corner in corners){var local=safe.InverseTransformPoint(corner);if(local.x<safe.rect.xMin-.1f||local.x>safe.rect.xMax+.1f||local.y<safe.rect.yMin-.1f||local.y>safe.rect.yMax+.1f){failures.Add("button outside "+b.name+" @"+usable);break;}}buttons++;}layouts++;
 }
 }finally{safe.anchorMin=amin;safe.anchorMax=amax;safe.offsetMin=omin;safe.offsetMax=omax;adapter.enabled=true;for(int i=0;i<screens.Length;i++)screens[i].SetActive(active[i]);h.modalPanel.SetActive(false);h.OpenSettingsPage(0);h.Refresh();Canvas.ForceUpdateCanvases();}
 if(failures.Count>0)throw new Exception(string.Join("; ",failures.Distinct().Take(20)));
 if(h.coreFill.sprite==null||h.waveFill.sprite==null||h.reloadFill.sprite==null||h.bossFill.sprite==null)throw new Exception("Filled bar Sprite absent");
 ctx.ReturnValue=new{layouts,checkedLabels=labels,checkedButtons=buttons,settingsCategories=4,qualities=3,quitConfirmationAndCancel=true,noTargetFPSLabel=true,target=Application.targetFrameRate,vsync=QualitySettings.vSyncCount,safeAreaTests="Native UI geometry fixtures, not a physical iPhone test",filledBarSprites=true};}
}

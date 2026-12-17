using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using RiftDefense.Game;
using KitWright.Editor.Tools.Scripting;
public class BlasterChecks060:IKitWrightCommand
{
 public void Execute(ExecutionContext ctx){var g=UnityEngine.Object.FindFirstObjectByType<RiftGame>();if(g==null||!g.CanShoot||g.Enemies.Count!=0||g.Ammo!=20)throw new Exception("Clean loaded blaster required");var marker=new GameObject("Rift QA 060 Blaster");ctx.RegisterObjectCreation(marker);var status=new GameObject("Running");status.transform.SetParent(marker.transform,false);int startShots=g.Shots,cycles=0,stage=0,animChecks=0;float reloadStart=0;double start=EditorApplication.timeSinceStartup;var durations=new List<float>();var weapon=g.ARCamera.transform.Find(g.Catalog.blaster.name+"(Clone)");if(weapon==null)throw new Exception("Existing blaster transform missing");Time.timeScale=1;EditorApplication.CallbackFunction tick=null;tick=()=>{try{if(!Application.isPlaying||g==null){EditorApplication.update-=tick;return;}if(EditorApplication.timeSinceStartup-start>35)throw new Exception("Blaster test timeout");if(!g.CanShoot)throw new Exception("Tracking lost during blaster timing");
 if(stage==0){g.HUD.FireHeld=true;if(g.Ammo==0){g.HUD.FireHeld=false;if(g.Shots-startShots!=(cycles+1)*20)throw new Exception("Magazine did not contain exactly 20 shots");g.Reload();if(!g.Reloading)throw new Exception("Empty reload failed");reloadStart=Time.time;var voice=UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).FirstOrDefault(s=>s.clip==g.Catalog.reload&&s.isPlaying);if(voice==null||Mathf.Abs(voice.pitch-4f/3)>.001f)throw new Exception("Reload sound tempo not synchronised");stage=1;}}
 else {g.HUD.FireHeld=false;if(g.Reloading&&g.ReloadProgress>.2f&&g.ReloadProgress<.8f){var expected=Quaternion.Euler(0,180,Mathf.Sin(Mathf.PI*g.ReloadProgress)*22);if(Quaternion.Angle(weapon.localRotation,expected)>4)throw new Exception("Reload animation not synchronised");animChecks++;}if(!g.Reloading){float elapsed=Time.time-reloadStart;if(Mathf.Abs(elapsed-1.2f)>.12f||g.Ammo!=20)throw new Exception("Reload time/ammo mismatch "+elapsed);durations.Add(elapsed);g.HUD.Refresh();if(g.HUD.ammoText.text!="20 / 20")throw new Exception("HUD not refreshed to 20 / 20");cycles++;if(cycles==3){status.name="SUCCESS 60 shots, 3 unlimited reloads, durations="+string.Join(",",durations.Select(x=>x.ToString("F3")))+" animationChecks="+animChecks+" pitch=1.333 HUD=20/20";EditorApplication.update-=tick;return;}stage=0;}}
 status.name="Running magazine="+cycles+" ammo="+g.Ammo+" reload="+g.Reloading;
 }catch(Exception ex){if(g!=null)g.HUD.FireHeld=false;status.name="FAILED "+ex.Message;EditorApplication.update-=tick;}};EditorApplication.update+=tick;ctx.ReturnValue="Actual Fire/Reload loop: three 20-shot magazines, live audio pitch, animation phase and measured reload completion; no reserve ammo injected.";}
}

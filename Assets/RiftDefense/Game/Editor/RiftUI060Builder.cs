using System;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using RiftDefense.AR;
using RiftDefense.Game;
namespace RiftDefense.Editor
{
 public static class RiftUI060Builder
 {
  static TMP_FontAsset font;
  static readonly Vector2 C=new(.5f,.5f),TL=new(0,1),TR=new(1,1),BL=Vector2.zero,BR=new(1,0),TC=new(.5f,1),BC=new(.5f,0);
  static readonly Color Cyan=new(.05f,.95f,1),Muted=new(.61f,.73f,.81f),Ink=new(.017f,.035f,.055f,.93f),Violet=new(.67f,.33f,1),Orange=new(1,.32f,.13f),Green=new(.05f,1,.65f);
  public static RectTransform Rect(Transform p,string n,Vector2 a,Vector2 pos,Vector2 size){var go=new GameObject(n,typeof(RectTransform),typeof(CanvasRenderer));var r=go.GetComponent<RectTransform>();r.SetParent(p,false);r.anchorMin=r.anchorMax=a;r.pivot=C;r.anchoredPosition=pos;r.sizeDelta=size;return r;}
  static RectTransform Full(Transform p,string n){var r=Rect(p,n,BL,Vector2.zero,Vector2.zero);r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
  static Image Flat(RectTransform r,Color color,bool block=false){var v=r.gameObject.AddComponent<Image>();v.color=color;v.raycastTarget=block;return v;}
  static RiftFrameGraphic Plate(RectTransform r,bool block=false,Color? accent=null,bool strong=false,bool round=false){var g=r.gameObject.AddComponent<RiftFrameGraphic>();g.color=Ink;g.accent=accent??Cyan;g.emphasis=strong;g.round=round;g.raycastTarget=block;return g;}
  static TMP_Text Text(Transform p,string n,string text,int size,Vector2 a,Vector2 pos,Vector2 dims,TextAlignmentOptions align=TextAlignmentOptions.Left,Color? color=null){var t=Rect(p,n,a,pos,dims).gameObject.AddComponent<TextMeshProUGUI>();t.font=font;t.text=text;t.fontSize=size;t.color=color??Color.white;t.alignment=align;t.raycastTarget=false;t.textWrappingMode=TextWrappingModes.Normal;return t;}
  static void Glyph(Transform p,RiftGlyphKind kind,Vector2 pos,Vector2 size,Vector2? a=null){var g=Rect(p,"Icon "+kind,a??C,pos,size).gameObject.AddComponent<RiftGlyph>();g.kind=kind;g.color=Cyan;g.raycastTarget=false;}
  static Button Btn(Transform p,string n,string text,Vector2 a,Vector2 pos,Vector2 size,bool primary=false,RiftGlyphKind? icon=null,bool round=false)
  {
   size=new Vector2(Mathf.Max(112,size.x),Mathf.Max(112,size.y));var r=Rect(p,n,a,pos,size);var plate=Plate(r,true,null,primary,round);var b=r.gameObject.AddComponent<Button>();b.targetGraphic=plate;var cs=b.colors;cs.normalColor=Color.white;cs.pressedColor=new(.1f,.85f,.95f);cs.highlightedColor=new(.6f,1,1);cs.disabledColor=new(.35f,.4f,.45f,.65f);cs.fadeDuration=.08f;b.colors=cs;r.gameObject.AddComponent<RiftUIFeedback>();
   if(icon.HasValue)Glyph(r,icon.Value,string.IsNullOrEmpty(text)?Vector2.zero:new Vector2(-size.x*.5f+44,0),string.IsNullOrEmpty(text)?size*.45f:new Vector2(32,32));if(!string.IsNullOrEmpty(text))Text(r,"Label",text,primary?38:25,C,icon.HasValue?new Vector2(12,0):Vector2.zero,size-new Vector2(icon.HasValue?90:28,12),TextAlignmentOptions.Center);return b;
  }
  static Image Bar(Transform p,string n,Vector2 a,Vector2 pos,Vector2 size,Color? color=null){var r=Rect(p,n,a,pos,size);Flat(r,new(.1f,.19f,.24f));var img=Flat(Full(r,"Fill"),color??Cyan);img.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");img.type=Image.Type.Filled;img.fillMethod=Image.FillMethod.Horizontal;return img;}
  static RectTransform Screen(Transform p,string n,string title,bool dim=true)
  {
   var r=Full(p,n);Flat(r,new Color(.006f,.015f,.03f,dim?.93f:.22f),true);var backdrop=Full(r,"Atmosphere").gameObject.AddComponent<RiftBackdropGraphic>();backdrop.raycastTarget=false;r.gameObject.AddComponent<CanvasGroup>();r.gameObject.AddComponent<RiftScreenReveal>();
   var frame=Full(r,"Perimeter");frame.offsetMin=new(16,16);frame.offsetMax=new(-16,-16);var f=Plate(frame);f.frameOnly=true;f.emphasis=false;
   if(!string.IsNullOrEmpty(title)){Text(r,"Brand","RIFT / DEFENSE",26,TL,new(225,-74),new(390,45),color:Muted);Text(r,"Title",title,39,TC,new(0,-75),new(920,66),TextAlignmentOptions.Center);}
   return r;
  }
  static Slider Slider(Transform p,string n,string title,Vector2 pos,out TMP_Text value)
  {
   Text(p,n+" label",title,27,C,pos+new Vector2(-75,98),new(700,42));value=Text(p,n+" value","",25,C,pos+new Vector2(425,0),new(100,50),TextAlignmentOptions.Right,Cyan);
   var r=Rect(p,n,C,pos,new(750,112));Flat(r,new(.02f,.06f,.1f,.02f),true);var s=r.gameObject.AddComponent<Slider>();s.minValue=0;s.maxValue=1;var track=Full(r,"Track");track.offsetMin=new(10,51);track.offsetMax=new(-10,-51);Flat(track,new(.13f,.23f,.3f));var f=Full(track,"Fill");Flat(f,Cyan);s.fillRect=f;var area=Full(r,"Handle area");area.offsetMin=new(10,0);area.offsetMax=new(-10,0);var h=Rect(area,"Handle",BL,Vector2.zero,new(28,-80));var image=Flat(h,Cyan,true);image.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");s.handleRect=h;s.targetGraphic=image;return s;
  }
  static void Picture(Transform parent,string name,string asset,Vector2 pos,Vector2 size)
  {
   var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/RiftDefense/Game/Art/UI060/"+asset+".png");if(sprite==null)throw new Exception("Missing UI thumbnail "+asset);
   var img=Flat(Rect(parent,name,C,pos,size),Color.white);img.sprite=sprite;img.preserveAspect=true;
  }
  public static RiftHUD Build(RiftCatalog catalog)
  {
   if(catalog==null||catalog.font==null)throw new Exception("UI060 catalog or font missing");font=catalog.font;
   var root=new GameObject("Rift Game UI 060",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));root.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;root.GetComponent<Canvas>().sortingOrder=20;
   var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new(1920,1080);scaler.matchWidthOrHeight=1;
   var safe=Full(root.transform,"Safe Area");safe.gameObject.AddComponent<ARSafeArea>();var h=root.AddComponent<RiftHUD>();
   var combat=Full(safe,"Combat HUD");h.combatPanel=combat.gameObject;
   var core=Rect(combat,"Core status",TL,new(205,-71),new(340,105));Plate(core);Glyph(core,RiftGlyphKind.Core,new(-125,0),new(58,58));Text(core,"Caption","ЯДРО",16,C,new(5,28),new(190,25),color:Muted);h.coreText=Text(core,"Health","",25,C,new(22,-6),new(230,40),TextAlignmentOptions.Center);h.coreFill=Bar(core,"Condition",C,new(16,-35),new(230,7));
   var wave=Rect(combat,"Wave status",TC,new(0,-65),new(440,100));Plate(wave);h.waveText=Text(wave,"Wave","",23,C,new(0,15),new(410,40),TextAlignmentOptions.Center);h.waveFill=Bar(wave,"Completed waves",C,new(0,-24),new(315,6));h.stateText=Text(combat,"State","",19,TC,new(0,-145),new(850,45),TextAlignmentOptions.Center,Cyan);
   var energy=Rect(combat,"Energy status",TR,new(-290,-78),new(240,88));Plate(energy);Glyph(energy,RiftGlyphKind.Energy,new(-75,0),new(36,47));h.energyText=Text(energy,"Amount","",36,C,new(26,0),new(150,55),TextAlignmentOptions.Center);
   Glyph(combat,RiftGlyphKind.Target,Vector2.zero,new(28,28));h.hitMarker=Text(combat,"Hit marker","×",38,C,Vector2.zero,new(50,50),TextAlignmentOptions.Center,Cyan).gameObject;
   h.fire=Btn(combat,"Fire","",BR,new(-138,174),new(180,180),true,RiftGlyphKind.Fire,true);h.reload=Btn(combat,"Reload","",BR,new(-138,350),new(100,100),false,RiftGlyphKind.Reload,true);
   var ammo=Rect(combat,"Ammunition",BR,new(-355,75),new(235,65));Plate(ammo);h.ammoText=Text(ammo,"Magazine","20 / 20",28,C,Vector2.zero,new(210,50),TextAlignmentOptions.Center);h.reloadFill=Bar(ammo,"Reload",BC,new(0,7),new(160,4));
   h.buildToggle=Btn(combat,"Build","",BL,new(105,115),new(130,130),false,RiftGlyphKind.Build);Text(combat,"Build caption","ОБОРОНА",18,BL,new(105,32),new(170,30),TextAlignmentOptions.Center,Muted);
   h.startWave=Btn(combat,"Start wave","НАЧАТЬ ВОЛНУ",BC,new(0,75),new(400,80),true,RiftGlyphKind.Chevron);h.startWave.GetComponentInChildren<TMP_Text>().fontSize=26;
   var boss=Rect(combat,"Commander",TC,new(0,-215),new(530,65));Plate(boss,false,Violet);h.bossPanel=boss.gameObject;h.bossText=Text(boss,"Commander name","",19,C,new(0,10),new(490,30),TextAlignmentOptions.Center,Violet);h.bossFill=Bar(boss,"Boss health",C,new(0,-17),new(480,4),Violet);
   var choices=Rect(combat,"Arsenal",BL,new(550,322),new(1010,235));h.buildChoices=choices.gameObject;h.turretChoices=new Button[3];h.turretNames=new TMP_Text[3];h.turretCosts=new TMP_Text[3];h.turretAvailability=new TMP_Text[3];
   for(int i=0;i<3;i++){var b=Btn(choices,"Turret "+i,"",C,new((i-1)*336,0),new(318,235));h.turretChoices[i]=b;h.turretNames[i]=Text(b.transform,"Name","",22,TC,new(0,-28),new(280,40),TextAlignmentOptions.Center);Picture(b.transform,"Model","Turret"+i,new(-83,-8),new(145,130));h.turretAvailability[i]=Text(b.transform,"Availability","",14,C,new(0,-95),new(290,28),TextAlignmentOptions.Center,Muted);h.turretCosts[i]=Text(b.transform,"Cost","",19,C,new(72,20),new(150,35),TextAlignmentOptions.Center,Cyan);Text(b.transform,"Role",new[]{"Быстрая\nстрельба","Точный\nлуч","Урон по\nгруппе"}[i],20,C,new(72,-30),new(150,70),TextAlignmentOptions.Center,Muted);}
   var build=Rect(combat,"Build controls",BC,new(0,120),new(960,210));Plate(build);h.buildControls=build.gameObject;h.buildHint=Text(build,"Reason","",20,TC,new(0,-26),new(890,38),TextAlignmentOptions.Center,Cyan);h.cancelBuild=Btn(build,"Cancel","ОТМЕНА",C,new(-250,-30),new(265,64));h.confirmBuild=Btn(build,"Confirm","УСТАНОВИТЬ",C,new(160,-30),new(390,64),true);
   var manage=Rect(combat,"Turret service",BL,new(340,395),new(590,400));Plate(manage,true);h.managePanel=manage.gameObject;h.manageTitle=Text(manage,"Title","",25,TC,new(0,-33),new(540,45),color:Cyan);h.manageStats=Text(manage,"Condition","",21,TC,new(0,-76),new(540,35),color:Muted);h.upgrade=Btn(manage,"Upgrade"," ",C,new(-140,0),new(265,65));h.repair=Btn(manage,"Repair"," ",C,new(140,0),new(265,65));h.sell=Btn(manage,"Sell"," ",C,new(-140,-125),new(265,65));h.closeManage=Btn(manage,"Close","ЗАКРЫТЬ",C,new(140,-125),new(265,65));
   var setup=Full(safe,"Core placement");h.setupPanel=setup.gameObject;var prompt=Rect(setup,"Placement prompt",TC,new(0,-95),new(1000,125));Plate(prompt);Text(prompt,"Stage","РАЗМЕЩЕНИЕ ЯДРА",20,TC,new(0,-28),new(920,36),TextAlignmentOptions.Center,Cyan);Text(prompt,"Status","Коснитесь пола или стола",26,C,new(0,-18),new(920,65),TextAlignmentOptions.Center);Text(setup,"Counts","",17,TL,new(140,-155),new(250,35),color:Muted);
   h.backCore=Btn(setup,"Back","НАЗАД",TL,new(130,-78),new(175,70));var gestures=Rect(setup,"Gestures",BC,new(0,120),new(1000,210));Plate(gestures);Text(gestures,"Hint","Касание / перетаскивание · два пальца: поворот и масштаб",19,TC,new(0,-28),new(940,36),TextAlignmentOptions.Center,Muted);h.cancelCore=Btn(gestures,"Reset core","ОТМЕНИТЬ",C,new(-290,-30),new(280,65));Btn(gestures,"Confirm core","ПОДТВЕРДИТЬ ЯДРО",C,new(155,-30),new(480,65),true);
   h.pauseGame=Btn(safe,"Pause","",TR,new(-88,-78),new(88,88),false,RiftGlyphKind.Pause);
   h.toastText=Text(safe,"Toast","",23,BC,new(0,220),new(1000,60),TextAlignmentOptions.Center,Cyan);h.damageOverlay=Flat(Full(safe,"Damage tint"),new(1,.08f,.01f,0));
   var menu=Screen(safe,"Main menu","",false);h.menuPanel=menu.gameObject;Text(menu,"Wordmark","RIFT",140,TL,new(460,-210),new(800,180),color:Color.white).fontStyle=FontStyles.Bold|FontStyles.Italic;Text(menu,"Wordmark subtitle","D E F E N S E",49,TL,new(455,-330),new(780,80),color:Cyan).fontStyle=FontStyles.Italic;
   h.start=Btn(menu,"Play","ИГРАТЬ",new(.76f,.47f),Vector2.zero,new(600,135),true,RiftGlyphKind.Chevron);h.settingsMenu=Btn(menu,"Settings","НАСТРОЙКИ",new(.76f,.47f),new(0,-170),new(540,98),false,RiftGlyphKind.Settings);h.quit=Btn(menu,"Quit","ВЫХОД",new(.76f,.47f),new(0,-300),new(260,70));Text(menu,"Version","v0.6.0 (8)",22,TR,new(-175,-65),new(280,40),TextAlignmentOptions.Right,Muted);Text(menu,"Safety","Освободите место для игры. Следите за реальными препятствиями.",19,BC,new(0,48),new(1450,40),TextAlignmentOptions.Center,Muted);
   var difficulty=Screen(safe,"Difficulty selection","ВЫБЕРИТЕ СЛОЖНОСТЬ");h.difficultyPanel=difficulty.gameObject;difficulty.Find("Brand").gameObject.SetActive(false);h.difficultyChoices=new Button[3];h.difficultyChecks=new GameObject[3];
   for(int i=0;i<3;i++){var b=Btn(difficulty,"Difficulty "+i,"",C,new((i-1)*480,10),new(440,610));h.difficultyChoices[i]=b;b.GetComponent<RiftFrameGraphic>().accent=new[]{Green,Cyan,Orange}[i];Picture(b.transform,"Defender","Enemy"+i,new(0,150),new(370,230));Text(b.transform,"Name",new[]{"ЛЕГКО","НОРМАЛЬНО","СЛОЖНО"}[i],37,C,new(0,0),new(410,65),TextAlignmentOptions.Center);for(int k=0;k<3;k++)Flat(Rect(b.transform,"Tier "+k,C,new((k-1)*58,-65),new(48,9)),k<=i?new[]{Green,Cyan,Orange}[i]:new(.14f,.22f,.28f));Text(b.transform,"Description",new[]{"Для знакомства с игрой.\nБольше прочности ядра\nи энергии за победы.","Сбалансированная оборона.\nСтройте, улучшайте турели\nи участвуйте в бою.","Для опытных защитников.\nБыстрые противники,\nкаждый выстрел важен."}[i],24,C,new(0,-165),new(385,150),TextAlignmentOptions.Center,Muted);h.difficultyChecks[i]=Text(b.transform,"Selected","ВЫБРАНО",20,BC,new(0,24),new(300,35),TextAlignmentOptions.Center,Cyan).gameObject;}
   h.difficultyDescription=Text(difficulty,"Current difficulty","",18,BC,new(0,176),new(700,32),TextAlignmentOptions.Center,Muted);h.confirmDifficulty=Btn(difficulty,"Start","ИГРАТЬ",BC,new(0,95),new(600,95),true);h.backDifficulty=Btn(difficulty,"Back","НАЗАД",TL,new(125,-75),new(160,70));
   var settings=Screen(safe,"Settings","НАСТРОЙКИ");h.settingsPanel=settings.gameObject;h.settingsTabs=new Button[4];h.settingsPages=new GameObject[4];string[] categories={"ГРАФИКА","ЗВУК","УПРАВЛЕНИЕ","AR-ДИАГНОСТИКА"};
   for(int i=0;i<4;i++){h.settingsTabs[i]=Btn(settings,"Category "+i,categories[i],new(.14f,.5f),new(0,230-i*124),new(390,98));var page=Rect(settings,"Page "+i,new(.62f,.5f),new(0,20),new(1120,630));Plate(page,true);h.settingsPages[i]=page.gameObject;Text(page,"Heading",categories[i],30,TC,new(0,-52),new(1000,60),color:Cyan);}
   var graphics=h.settingsPages[0].transform;h.qualityText=Text(graphics,"Quality","",27,C,new(0,130),new(1000,50),TextAlignmentOptions.Center);h.qualityChoices=new Button[3];for(int i=0;i<3;i++)h.qualityChoices[i]=Btn(graphics,"Quality "+i,new[]{"Низкое","Среднее","Высокое"}[i],C,new((i-1)*310,30),new(290,85));Text(graphics,"Description","Используется существующий профиль качества.\nНастройки применяются после сохранения.",24,C,new(0,-150),new(960,150),TextAlignmentOptions.Center,Muted);
   var audio=h.settingsPages[1].transform;h.volumeValues=new TMP_Text[3];h.masterSlider=Slider(audio,"Master","Общая громкость",new(-35,110),out h.volumeValues[0]);h.musicSlider=Slider(audio,"Music","Музыка",new(-35,-65),out h.volumeValues[1]);h.effectsSlider=Slider(audio,"Effects","Эффекты",new(-35,-240),out h.volumeValues[2]);
   Text(h.settingsPages[2].transform,"Gestures","Касание — выбрать место или турель\nПеретаскивание — переместить предпросмотр\nДва пальца — повернуть и изменить размер\n\nОбзор — поворот устройства\nКнопка огня — нажать или удерживать",26,C,new(0,-15),new(970,410),TextAlignmentOptions.Left,Muted);
   var diagnostic=h.settingsPages[3].transform;var toggle=Rect(diagnostic,"Diagnostic switch",C,new(0,120),new(960,112));Plate(toggle,true);h.diagnosticsToggle=toggle.gameObject.AddComponent<Toggle>();var box=Rect(toggle,"Check",C,new(395,0),new(48,48));Flat(box,new(.07f,.15f,.2f));h.diagnosticsToggle.graphic=Flat(Full(box,"Selected"),Cyan);h.diagnosticsToggle.targetGraphic=box.GetComponent<Image>();Text(toggle,"Label","Техническая диагностика",26,C,new(-60,0),new(700,60));Text(diagnostic,"Help","Фактические FPS, время кадра, плоскости\nи нативное состояние ARKit / ARCore.\n\nПоиск поверхностей работает в фоне.\nДанные устройства доступны во время AR-сессии.",24,C,new(0,-85),new(950,230),TextAlignmentOptions.Left,Muted);
   Text(settings,"Credits","Музыка: yd, MintoDog, Alex McCulloch (CC0) · Ted Kerr (CC BY 3.0)\nopengameart.org/content/space-scifi-ambient · creativecommons.org/licenses/by/3.0/ · Эффекты: Kenney (CC0)",15,BC,new(0,38),new(1550,50),TextAlignmentOptions.Center,Muted);h.backSettings=Btn(settings,"Save","СОХРАНИТЬ И ВЕРНУТЬСЯ",BC,new(0,125),new(600,82),true);
   var pause=Screen(safe,"Paused","ПАУЗА");h.pausePanel=pause.gameObject;Glyph(pause,RiftGlyphKind.Pause,new(0,220),new(90,90));Text(pause,"Hint","Оборона приостановлена",25,C,new(0,115),new(850,50),TextAlignmentOptions.Center,Muted);h.resume=Btn(pause,"Resume","ПРОДОЛЖИТЬ",C,new(0,0),new(570,92),true,RiftGlyphKind.Chevron);h.settingsPause=Btn(pause,"Settings","НАСТРОЙКИ",C,new(0,-130),new(510,82));h.menuPause=Btn(pause,"Leave","ЗАВЕРШИТЬ СЕССИЮ",C,new(0,-250),new(510,82));
   var result=Screen(safe,"Session result","ИТОГ ОБОРОНЫ");h.resultPanel=result.gameObject;Glyph(result,RiftGlyphKind.Core,new(0,290),new(100,100));h.resultTitle=Text(result,"Result","",52,C,new(0,175),new(1400,90),TextAlignmentOptions.Center,Cyan);h.resultStats=Text(result,"Statistics","",27,C,new(0,-45),new(950,310),TextAlignmentOptions.Center,Muted);h.restart=Btn(result,"Restart","НОВАЯ СЕССИЯ",BC,new(-280,130),new(510,90),true);h.menuResult=Btn(result,"Menu","ГЛАВНОЕ МЕНЮ",BC,new(280,130),new(510,90));
   var modal=Full(safe,"Confirmation");Flat(modal,new(0,.01f,.025f,.85f),true);h.modalPanel=modal.gameObject;var dialog=Rect(modal,"Dialog",C,Vector2.zero,new(900,400));Plate(dialog,true,null,true);h.modalTitle=Text(dialog,"Title","",34,TC,new(0,-65),new(820,65),TextAlignmentOptions.Center);h.modalBody=Text(dialog,"Body","",25,C,new(0,12),new(800,100),TextAlignmentOptions.Center,Muted);h.cancelModal=Btn(dialog,"Cancel","ОТМЕНА",BC,new(-205,75),new(350,78));h.confirmModal=Btn(dialog,"Confirm","ПОДТВЕРДИТЬ",BC,new(205,75),new(350,78),true);
   foreach(var panel in new[]{combat,setup,difficulty,settings,pause,result,modal})panel.gameObject.SetActive(false);return h;
  }
  public static void RenderThumbnails(RiftCatalog catalog)
  {
   string folder="Assets/RiftDefense/Game/Art/UI060";Directory.CreateDirectory(folder);
   for(int i=0;i<6;i++)
   {
    string path=folder+"/"+(i<3?"Turret"+i:"Enemy"+(i-3))+".png";if(File.Exists(path))continue;
    var obj=UnityEngine.Object.Instantiate(i<3?catalog.turrets[i]:catalog.enemies[i-3]);var cameraObject=new GameObject("UI thumbnail camera");var lightObject=new GameObject("UI thumbnail light");var rt=new RenderTexture(512,384,24);var tex=new Texture2D(512,384,TextureFormat.RGBA32,false);
    try{
     foreach(var t in obj.GetComponentsInChildren<Transform>(true))t.gameObject.layer=29;foreach(var m in obj.GetComponentsInChildren<MonoBehaviour>(true))m.enabled=false;foreach(var c in obj.GetComponentsInChildren<Collider>(true))c.enabled=false;
     var e=obj.GetComponent<RiftEntity>();if(e!=null&&e.healthBar!=null)e.healthBar.gameObject.SetActive(false);obj.transform.SetPositionAndRotation(new(1000,1000,1000),Quaternion.Euler(0,155,0));
     var renderers=obj.GetComponentsInChildren<Renderer>();if(renderers.Length==0)throw new Exception("No renderers in thumbnail "+path);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
     var camera=cameraObject.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.clear;camera.cullingMask=1<<29;camera.orthographic=true;camera.orthographicSize=Mathf.Max(bounds.size.y*.65f,bounds.size.x*.53f);camera.nearClipPlane=.01f;camera.farClipPlane=20;camera.targetTexture=rt;camera.transform.position=bounds.center+new Vector3(1,.65f,-2).normalized*Mathf.Max(2,bounds.size.magnitude*3);camera.transform.LookAt(bounds.center);
     var light=lightObject.AddComponent<Light>();light.type=LightType.Directional;light.intensity=2;light.cullingMask=1<<29;light.transform.rotation=Quaternion.Euler(30,-30,0);camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;tex.ReadPixels(new(0,0,512,384),0,0);tex.Apply();RenderTexture.active=previous;File.WriteAllBytes(path,tex.EncodeToPNG());
    }finally{UnityEngine.Object.DestroyImmediate(obj);UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(lightObject);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tex);}
    AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new Exception("Thumbnail import failed "+path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=512;importer.SaveAndReimport();
   }
  }
 }
}

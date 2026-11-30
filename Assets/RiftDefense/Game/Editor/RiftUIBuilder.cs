using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RiftDefense.AR;
using RiftDefense.Game;
namespace RiftDefense.Editor
{
    public static class RiftUIBuilder
    {
        static TMP_FontAsset font;static Sprite whiteSprite;static Color ink=new(.02f,.055f,.085f,.94f),accent=new(.12f,.85f,1,1),muted=new(.55f,.7f,.78f,1);
        public static RectTransform Rect(Transform parent,string name,Vector2 anchor,Vector2 pos,Vector2 size,Vector2? pivot=null)
        {var go=new GameObject(name,typeof(RectTransform));var rt=go.GetComponent<RectTransform>();rt.SetParent(parent,false);rt.anchorMin=rt.anchorMax=anchor;rt.pivot=pivot??new Vector2(.5f,.5f);rt.anchoredPosition=pos;rt.sizeDelta=size;return rt;}
        static RectTransform Full(Transform parent,string name)
        {var r=Rect(parent,name,Vector2.zero,Vector2.zero,Vector2.zero);r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;}
        static Image Image(RectTransform rect,Color color,bool block=true){var img=rect.gameObject.AddComponent<Image>();img.sprite=whiteSprite;img.color=color;img.raycastTarget=block;return img;}
        static TMP_Text Label(Transform parent,string name,string text,int size,Vector2 anchor,Vector2 pos,Vector2 dims,TextAlignmentOptions alignment=TextAlignmentOptions.Left,Color? color=null)
        {var r=Rect(parent,name,anchor,pos,dims);var label=r.gameObject.AddComponent<TextMeshProUGUI>();label.font=font;label.text=text;label.fontSize=size;label.color=color??Color.white;label.alignment=alignment;label.raycastTarget=false;label.textWrappingMode=TextWrappingModes.Normal;return label;}
        static Button Button(Transform parent,string name,string text,Vector2 anchor,Vector2 pos,Vector2 size,bool primary=false)
        {
            var rect=Rect(parent,name,anchor,pos,size);var image=Image(rect,primary?new Color(.025f,.32f,.4f,.98f):ink);var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(.5f,1,1,1);colors.pressedColor=new Color(.18f,.65f,.75f,1);colors.disabledColor=new Color(.3f,.4f,.45f,.55f);colors.fadeDuration=.08f;button.colors=colors;
            var edge=Rect(rect,"Accent",new Vector2(0,.5f),new Vector2(3,0),new Vector2(4,size.y-12));Image(edge,accent,false);
            Label(rect,"Label",text,primary?30:25,new Vector2(.5f,.5f),Vector2.zero,size-new Vector2(24,10),TextAlignmentOptions.Center);return button;
        }
        static Slider Slider(Transform parent,string name,Vector2 position)
        {
            var rect=Rect(parent,name,new Vector2(.5f,.5f),position,new Vector2(650,42));Image(rect,new Color(.04f,.1f,.15f,1));var slider=rect.gameObject.AddComponent<Slider>();slider.minValue=0;slider.maxValue=1;
            var track=Full(rect,"Track");track.offsetMin=new Vector2(15,14);track.offsetMax=new Vector2(-15,-14);Image(track,new Color(.1f,.2f,.25f,1),false);
            var fill=Full(track,"Fill");Image(fill,accent,false);slider.fillRect=fill;
            var handleArea=Full(rect,"Handle area");handleArea.offsetMin=new Vector2(15,0);handleArea.offsetMax=new Vector2(-15,0);
            var handle=Rect(handleArea,"Handle",Vector2.zero,Vector2.zero,new Vector2(28,42));var h=Image(handle,Color.white);slider.handleRect=handle;slider.targetGraphic=h;return slider;
        }
        static Image FillBar(Transform parent,string name,Vector2 pos,Vector2 size)
        {
            var rect=Rect(parent,name,new Vector2(0,1),pos,size,new Vector2(0,1));Image(rect,new Color(.08f,.16f,.19f,1),false);
            var fill=Full(rect,"Fill");var image=Image(fill,accent,false);image.type=UnityEngine.UI.Image.Type.Filled;image.fillMethod=UnityEngine.UI.Image.FillMethod.Horizontal;image.fillOrigin=0;image.fillAmount=1;return image;
        }
        public static RiftHUD Build(RiftCatalog catalog)
        {
            font=catalog.font;var texture=new Texture2D(2,2){name="Rift UI white"};texture.SetPixels(new[]{Color.white,Color.white,Color.white,Color.white});texture.Apply();UnityEditor.AssetDatabase.CreateAsset(texture,RiftArtBuilder.Root+"/Models/UIWhite.asset");
            whiteSprite=Sprite.Create(texture,new Rect(0,0,2,2),new Vector2(.5f,.5f));whiteSprite.name="Rift UI sprite";UnityEditor.AssetDatabase.CreateAsset(whiteSprite,RiftArtBuilder.Root+"/Models/UIWhiteSprite.asset");
            var root=new GameObject("Rift Game UI",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
            var scaler=root.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;scaler.matchWidthOrHeight=1;
            var safe=Full(root.transform,"Safe Area");safe.gameObject.AddComponent<ARSafeArea>();var hud=root.AddComponent<RiftHUD>();
            // Combat controls leave the center and the existing AR diagnostic panel unobstructed.
            var combat=Full(safe,"Combat HUD");hud.combatPanel=combat.gameObject;
            var top=Rect(combat,"Telemetry",new Vector2(0,1),new Vector2(24,-20),new Vector2(1660,90),new Vector2(0,1));top.anchorMax=new Vector2(1,1);top.offsetMax=new Vector2(-200,-20);Image(top,ink,false);
            hud.coreText=Label(top,"Core health","ЯДРО",27,new Vector2(0,1),new Vector2(190,-28),new Vector2(340,42));hud.coreFill=FillBar(top,"Core meter",new Vector2(20,-61),new Vector2(340,8));
            hud.energyText=Label(top,"Energy","ЭНЕРГИЯ",27,new Vector2(0,1),new Vector2(520,-38),new Vector2(280,50),TextAlignmentOptions.Left,accent);
            hud.waveText=Label(top,"Wave","ВОЛНА",26,new Vector2(0,1),new Vector2(1080,-38),new Vector2(700,50));
            hud.stateText=Label(combat,"Instructions","",24,new Vector2(0,1),new Vector2(540,-140),new Vector2(1030,70),TextAlignmentOptions.Left,muted);
            var crossH=Rect(combat,"Reticle horizontal",new Vector2(.5f,.5f),Vector2.zero,new Vector2(26,2));Image(crossH,new Color(.8f,1,1,.8f),false);var crossV=Rect(combat,"Reticle vertical",new Vector2(.5f,.5f),Vector2.zero,new Vector2(2,26));Image(crossV,new Color(.8f,1,1,.8f),false);
            hud.hitMarker=Label(combat,"Hit confirmation","Х",42,new Vector2(.5f,.5f),Vector2.zero,new Vector2(60,60),TextAlignmentOptions.Center,accent).gameObject;
            hud.fire=Button(combat,"Fire","ОГОНЬ",new Vector2(1,0),new Vector2(-135,174),new Vector2(200,170),true);
            hud.reload=Button(combat,"Reload","Перезарядка",new Vector2(1,0),new Vector2(-370,95),new Vector2(220,78));
            hud.ammoText=Label(combat,"Charges","",24,new Vector2(1,0),new Vector2(-230,36),new Vector2(430,46),TextAlignmentOptions.Center,accent);
            hud.buildToggle=Button(combat,"Construction mode","Строительство",new Vector2(0,0),new Vector2(190,68),new Vector2(325,86));
            hud.startWave=Button(combat,"Start wave","Начать волну",new Vector2(.5f,0),new Vector2(0,72),new Vector2(370,86),true);
            var boss=Rect(combat,"Commander",new Vector2(.5f,1),new Vector2(0,-220),new Vector2(560,74));Image(boss,ink,false);hud.bossPanel=boss.gameObject;
            hud.bossText=Label(boss,"Boss health","КОМАНДИР",22,new Vector2(.5f,1),new Vector2(0,-22),new Vector2(530,36),TextAlignmentOptions.Center,new Color(1,.35f,.2f));hud.bossFill=FillBar(boss,"Boss meter",new Vector2(15,-53),new Vector2(530,8));hud.bossFill.color=new Color(1,.25f,.1f);
            var choices=Rect(combat,"Choose turret",new Vector2(0,0),new Vector2(24,140),new Vector2(760,186),new Vector2(0,0));Image(choices,ink);hud.buildChoices=choices.gameObject;
            Label(choices,"Heading","ВЫБЕРИТЕ ТУРЕЛЬ",24,new Vector2(.5f,1),new Vector2(0,-30),new Vector2(700,40),TextAlignmentOptions.Left,accent);hud.turretChoices=new Button[3];for(int i=0;i<3;i++)hud.turretChoices[i]=Button(choices,"Turret "+i,"",new Vector2(0,0),new Vector2(130+i*248,70),new Vector2(230,96));
            var build=Rect(combat,"Placement controls",new Vector2(.5f,0),new Vector2(0,190),new Vector2(1080,270));Image(build,ink);hud.buildControls=build.gameObject;
            hud.buildHint=Label(build,"Placement reason","",24,new Vector2(.5f,1),new Vector2(0,-40),new Vector2(1020,60),TextAlignmentOptions.Center,accent);
            hud.rotateBuildLeft=Button(build,"Rotate left","−15°",new Vector2(.5f,.5f),new Vector2(-400,-5),new Vector2(130,70));hud.rotateBuildRight=Button(build,"Rotate right","+15°",new Vector2(.5f,.5f),new Vector2(-250,-5),new Vector2(130,70));
            hud.scaleBuildDown=Button(build,"Scale down","Меньше",new Vector2(.5f,.5f),new Vector2(-85,-5),new Vector2(150,70));hud.scaleBuildUp=Button(build,"Scale up","Больше",new Vector2(.5f,.5f),new Vector2(85,-5),new Vector2(150,70));
            hud.confirmBuild=Button(build,"Confirm build","Установить",new Vector2(.5f,.5f),new Vector2(350,-2),new Vector2(300,76),true);hud.cancelBuild=Button(build,"Cancel build","Отмена",new Vector2(.5f,.5f),new Vector2(350,-88),new Vector2(300,58));
            var manage=Rect(combat,"Turret management",new Vector2(.5f,0),new Vector2(0,205),new Vector2(1080,270));Image(manage,ink);hud.managePanel=manage.gameObject;
            hud.manageTitle=Label(manage,"Selected turret","",28,new Vector2(.5f,1),new Vector2(0,-36),new Vector2(1020,50),TextAlignmentOptions.Center,accent);hud.manageStats=Label(manage,"Condition","",24,new Vector2(.5f,1),new Vector2(0,-90),new Vector2(1020,44),TextAlignmentOptions.Center);
            hud.upgrade=Button(manage,"Upgrade","Улучшить",new Vector2(.5f,.5f),new Vector2(-390,-55),new Vector2(235,82));hud.repair=Button(manage,"Repair","Ремонт",new Vector2(.5f,.5f),new Vector2(-130,-55),new Vector2(235,82));hud.sell=Button(manage,"Sell","Продать",new Vector2(.5f,.5f),new Vector2(130,-55),new Vector2(235,82));hud.closeManage=Button(manage,"Close","Закрыть",new Vector2(.5f,.5f),new Vector2(390,-55),new Vector2(235,82));
            var setup=Rect(safe,"Core gestures",new Vector2(0,0),new Vector2(370,75),new Vector2(690,100));hud.setupPanel=setup.gameObject;
            hud.rotateCoreLeft=Button(setup,"Core left","−15°",new Vector2(0,.5f),new Vector2(80,0),new Vector2(150,72));hud.rotateCoreRight=Button(setup,"Core right","+15°",new Vector2(0,.5f),new Vector2(250,0),new Vector2(150,72));hud.scaleCoreDown=Button(setup,"Core smaller","Меньше",new Vector2(0,.5f),new Vector2(420,0),new Vector2(150,72));hud.scaleCoreUp=Button(setup,"Core larger","Больше",new Vector2(0,.5f),new Vector2(590,0),new Vector2(150,72));
            hud.pauseGame=Button(safe,"Pause session","Пауза",new Vector2(1,1),new Vector2(-100,-59),new Vector2(152,78));
            hud.toastText=Label(safe,"Event feedback","",25,new Vector2(.5f,0),new Vector2(0,360),new Vector2(920,64),TextAlignmentOptions.Center,accent);
            var flash=Full(safe,"Core damage feedback");hud.damageOverlay=Image(flash,new Color(1,.08f,0,0),false);

            var menu=Full(safe,"Main menu");hud.menuPanel=menu.gameObject;Image(menu,new Color(.012f,.03f,.055f,.28f));
            for(int i=0;i<13;i++){var line=Rect(menu,"Technical grid V "+i,new Vector2(0,0),new Vector2(i*180,540),new Vector2(1,1080));Image(line,new Color(.1f,.7f,.85f,.035f),false);}
            for(int i=0;i<7;i++){var line=Rect(menu,"Technical grid H "+i,new Vector2(0,0),new Vector2(1080,i*180),new Vector2(2160,1));Image(line,new Color(.1f,.7f,.85f,.035f),false);}
            Label(menu,"Protocol","ПРОТОКОЛ ЗАЩИТЫ РЕАЛЬНОСТИ",25,new Vector2(0,1),new Vector2(450,-140),new Vector2(660,48),TextAlignmentOptions.Left,accent);
            var title=Label(menu,"Game title","RIFT\nDEFENSE",112,new Vector2(0,1),new Vector2(460,-345),new Vector2(690,350));title.fontStyle=FontStyles.Bold;title.lineSpacing=-15;
            Label(menu,"Description","Ваша комната. Ваш рубеж.\nЗащитите энергетическое ядро от вторжения.",25,new Vector2(0,1),new Vector2(470,-550),new Vector2(700,100),TextAlignmentOptions.Left,muted);
            hud.start=Button(menu,"Start game","Начать игру",new Vector2(0,1),new Vector2(385,-698),new Vector2(530,90),true);hud.settingsMenu=Button(menu,"Open settings","Настройки",new Vector2(0,1),new Vector2(385,-808),new Vector2(530,90));hud.quit=Button(menu,"Exit application","Выход",new Vector2(0,1),new Vector2(385,-918),new Vector2(530,90));
            Label(menu,"Version","AR / 0.4.0   ·   ANDROID",20,new Vector2(1,1),new Vector2(-230,-54),new Vector2(400,40),TextAlignmentOptions.Right,muted);
            Label(menu,"Core status","ЯДРО ОНЛАЙН\nСИСТЕМА ОБОРОНЫ ГОТОВА",25,new Vector2(.76f,0),new Vector2(0,165),new Vector2(520,90),TextAlignmentOptions.Center,accent);
            Label(menu,"Safety","Играйте в свободном пространстве. Следите за реальными препятствиями.",20,new Vector2(.5f,0),new Vector2(0,40),new Vector2(1600,40),TextAlignmentOptions.Center,muted);
            var settings=Full(safe,"Settings");Image(settings,new Color(.012f,.03f,.05f,.97f));hud.settingsPanel=settings.gameObject;
            Label(settings,"Title","НАСТРОЙКИ",46,new Vector2(.5f,.5f),new Vector2(0,350),new Vector2(800,80),TextAlignmentOptions.Center);
            Label(settings,"Music label","Громкость музыки",27,new Vector2(.5f,.5f),new Vector2(0,230),new Vector2(650,50));hud.musicSlider=Slider(settings,"Music volume",new Vector2(0,165));
            Label(settings,"SFX label","Громкость звуковых эффектов",27,new Vector2(.5f,.5f),new Vector2(0,70),new Vector2(650,50));hud.effectsSlider=Slider(settings,"Effects volume",new Vector2(0,5));
            hud.qualityText=Label(settings,"Quality label","",27,new Vector2(.5f,.5f),new Vector2(0,-100),new Vector2(850,50),TextAlignmentOptions.Center,accent);hud.qualityChoices=new Button[3];string[] qualities={"Низкое","Среднее","Высокое"};for(int i=0;i<3;i++)hud.qualityChoices[i]=Button(settings,"Quality "+i,qualities[i],new Vector2(.5f,.5f),new Vector2((i-1)*250,-180),new Vector2(230,80));
            hud.backSettings=Button(settings,"Save settings","Сохранить и вернуться",new Vector2(.5f,.5f),new Vector2(0,-340),new Vector2(600,86),true);
            var pause=Full(safe,"Paused");Image(pause,new Color(.012f,.03f,.05f,.94f));hud.pausePanel=pause.gameObject;
            Label(pause,"Title","ПАУЗА",54,new Vector2(.5f,.5f),new Vector2(0,260),new Vector2(800,90),TextAlignmentOptions.Center,accent);
            hud.resume=Button(pause,"Resume","Продолжить",new Vector2(.5f,.5f),new Vector2(0,80),new Vector2(620,100),true);hud.settingsPause=Button(pause,"Settings","Настройки",new Vector2(.5f,.5f),new Vector2(0,-60),new Vector2(620,100));hud.menuPause=Button(pause,"Return menu","Выйти в главное меню",new Vector2(.5f,.5f),new Vector2(0,-200),new Vector2(620,100));
            var result=Full(safe,"Session result");Image(result,new Color(.012f,.03f,.05f,.96f));hud.resultPanel=result.gameObject;
            hud.resultTitle=Label(result,"Result","",54,new Vector2(.5f,.5f),new Vector2(0,320),new Vector2(1400,100),TextAlignmentOptions.Center,accent);hud.resultStats=Label(result,"Statistics","",30,new Vector2(.5f,.5f),new Vector2(0,35),new Vector2(900,370),TextAlignmentOptions.Center);
            hud.restart=Button(result,"Restart","Играть снова",new Vector2(.5f,.5f),new Vector2(-250,-290),new Vector2(450,96),true);hud.menuResult=Button(result,"Main menu","Главное меню",new Vector2(.5f,.5f),new Vector2(250,-290),new Vector2(450,96));
            foreach(var panel in new[]{settings,pause,result,combat,setup})panel.gameObject.SetActive(false);
            return hud;
        }
    }
}

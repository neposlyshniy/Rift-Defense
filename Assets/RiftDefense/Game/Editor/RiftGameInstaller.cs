using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using RiftDefense.AR;
using RiftDefense.Game;
namespace RiftDefense.Editor
{
    public static class RiftGameInstaller
    {
        public static GameObject Install(ARPlacementController placement,GameObject rig,ARSession session,GameObject legacyUI,Camera camera,GameObject safe,GameObject scanPanel,Light light)
        {
            if(Application.dataPath.Replace('\\','/')!="C:/Users/andre/Documents/Unity/Rift Defense/Assets"||placement==null||rig==null||session==null||legacyUI==null||camera==null||safe==null||scanPanel==null||light==null)throw new Exception("Rift Defense inspected scene references missing");
            var scene=placement.gameObject.scene;if(scene.path!="Assets/Scenes/SampleScene.unity")throw new Exception("Unexpected scene");
            if(UnityEngine.Object.FindFirstObjectByType<RiftGame>()!=null)throw new Exception("Rift game is already installed; inspect before editing");
            var catalog=RiftArtBuilder.Build();var hud=RiftUIBuilder.Build(catalog);
            var stage=new GameObject("Rift Menu Stage");var preview=(GameObject)PrefabUtility.InstantiatePrefab(catalog.core);preview.name="Menu core display";preview.transform.SetParent(stage.transform,false);preview.transform.position=new Vector3(.52f,.02f,0);preview.transform.localScale=Vector3.one*2.5f;
            var entity=preview.GetComponent<RiftEntity>();entity.healthBar.gameObject.SetActive(false);foreach(var collider in preview.GetComponentsInChildren<Collider>())collider.enabled=false;var display=stage.AddComponent<RiftMenuDisplay>();display.display=preview.transform;
            var menuCameraObject=new GameObject("Menu camera");var menuCamera=menuCameraObject.AddComponent<Camera>();menuCamera.clearFlags=CameraClearFlags.SolidColor;menuCamera.backgroundColor=new Color(.009f,.02f,.04f);menuCamera.nearClipPlane=.05f;menuCamera.farClipPlane=10;menuCamera.fieldOfView=48;
            menuCamera.transform.position=new Vector3(0,.34f,-1.65f);menuCamera.transform.rotation=Quaternion.Euler(0,0,0);menuCamera.allowHDR=false;menuCameraObject.AddComponent<UniversalAdditionalCameraData>();
            if(LayerMask.LayerToName(29)!="")throw new Exception("Inspect layer 29 before using it for menu preview");foreach(var tr in stage.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=29;menuCamera.cullingMask=1<<29;camera.cullingMask&=~(1<<29);
            var root=new GameObject("Rift Defense Game");var game=root.AddComponent<RiftGame>();var serialized=new SerializedObject(game);
            void Reference(string name,UnityEngine.Object value){var property=serialized.FindProperty(name);if(property==null||value==null)throw new Exception("Missing game binding "+name);property.objectReferenceValue=value;}
            Reference("catalog",catalog);Reference("placement",placement);Reference("diagnostics",placement.GetComponent<ARScanDiagnostics>());Reference("arCamera",camera);Reference("menuCamera",menuCamera);Reference("sessionRoot",session.gameObject);Reference("rigRoot",rig);Reference("placementRoot",placement.gameObject);Reference("legacyUI",legacyUI);Reference("scanPanel",scanPanel);Reference("menuStage",stage);Reference("session",session);Reference("planeManager",rig.GetComponent<ARPlaneManager>());Reference("raycastManager",rig.GetComponent<ARRaycastManager>());Reference("anchorManager",rig.GetComponent<ARAnchorManager>());Reference("hud",hud);serialized.ApplyModifiedPropertiesWithoutUndo();
            var pc=new SerializedObject(placement);pc.FindProperty("testObjectPrefab").objectReferenceValue=catalog.core;pc.FindProperty("placementHalfExtent").floatValue=catalog.balance.coreHalfExtent;pc.ApplyModifiedPropertiesWithoutUndo();
            var listener=camera.GetComponent<AudioListener>();if(listener!=null)listener.enabled=false;
            legacyUI.GetComponent<Canvas>().sortingOrder=10;
            var warning=safe.transform.Find("AR Diagnostics");var fps=safe.transform.Find("FPS");
            if(warning==null||fps==null)throw new Exception("Existing diagnostic UI missing");
            var wr=(RectTransform)warning;wr.anchorMin=wr.anchorMax=wr.pivot=new Vector2(1,1);wr.anchoredPosition=new Vector2(-24,-124);wr.sizeDelta=new Vector2(600,144);
            var fr=(RectTransform)fps;fr.anchorMin=fr.anchorMax=fr.pivot=new Vector2(1,1);fr.anchoredPosition=new Vector2(-24,-284);fr.sizeDelta=new Vector2(440,38);fps.GetComponent<TMP_Text>().alignment=TextAlignmentOptions.Right;
            var title=scanPanel.transform.Find("Title");if(title!=null)title.GetComponent<TMP_Text>().text="ПОДГОТОВКА К ОБОРОНЕ";
            var eventSystem=UnityEngine.Object.FindFirstObjectByType<EventSystem>();if(eventSystem==null)throw new Exception("EventSystem missing");foreach(var input in eventSystem.GetComponents<BaseInputModule>())if(input.GetType().Name=="XRUIInputModule")input.enabled=false;
            ConfigureQuality();PlayerSettings.bundleVersion="0.4.0";PlayerSettings.Android.bundleVersionCode=4;
            session.gameObject.SetActive(false);rig.SetActive(false);placement.gameObject.SetActive(false);legacyUI.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();return root;
        }
        static void ConfigureQuality()
        {
            var low=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/URP-Performant.asset");if(low==null)throw new Exception("Missing existing AR pipeline");
            for(int i=0;i<3;i++)
            {
                var pipeline=i==0?low:UnityEngine.Object.Instantiate(low);
                if(i>0)
                {
                    pipeline.name=i==1?"Rift Medium":"Rift High";pipeline.renderScale=i==1?.95f:1;pipeline.msaaSampleCount=i==1?2:4;
                    if(i==2){var settings=new SerializedObject(pipeline);settings.FindProperty("m_MainLightShadowsSupported").boolValue=true;settings.ApplyModifiedPropertiesWithoutUndo();pipeline.shadowDistance=4;}
                    AssetDatabase.CreateAsset(pipeline,RiftArtBuilder.Root+"/Config/"+pipeline.name+".asset");
                }
                QualitySettings.SetQualityLevel(i,false);QualitySettings.renderPipeline=pipeline;QualitySettings.vSyncCount=0;
            }
            QualitySettings.SetQualityLevel(0,true);QualitySettings.vSyncCount=0;Application.targetFrameRate=60;
        }
    }
}

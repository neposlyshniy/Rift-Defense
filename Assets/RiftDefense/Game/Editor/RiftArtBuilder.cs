using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using RiftDefense.Game;
namespace RiftDefense.Editor
{
    public static class RiftArtBuilder
    {
        public const string Root="Assets/RiftDefense/Game";
        static Material metal,lightMetal,enemyMetal,cyan,red,purple,white,beam;
        public static void Folders()
        {foreach(var folder in new[]{"Models","Materials","Prefabs","Config","Audio"})if(!AssetDatabase.IsValidFolder(Root+"/"+folder))AssetDatabase.CreateFolder(Root,folder);}
        static Material Material(string name,string shader,Color color)
        {
            string path=Root+"/Materials/"+name+".mat";var existing=AssetDatabase.LoadAssetAtPath<Material>(path);if(existing!=null)return existing;
            var s=Shader.Find(shader);if(s==null)throw new Exception("Missing shader: "+shader);var m=new Material(s){name=name};m.SetColor("_BaseColor",color);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.35f);AssetDatabase.CreateAsset(m,path);return m;
        }
        public static RiftCatalog Build()
        {
            Folders();metal=Material("Defense metal","Universal Render Pipeline/Simple Lit",new Color(.25f,.34f,.42f));lightMetal=Material("Brushed alloy","Universal Render Pipeline/Simple Lit",new Color(.52f,.64f,.7f));
            enemyMetal=Material("Robot armor","Universal Render Pipeline/Simple Lit",new Color(.17f,.19f,.22f));cyan=Material("Ion cyan","Universal Render Pipeline/Unlit",new Color(.05f,.87f,1));
            red=Material("Hostile red","Universal Render Pipeline/Unlit",new Color(1,.17f,.035f));purple=Material("Rift violet","Universal Render Pipeline/Unlit",new Color(.65f,.15f,1));white=Material("White energy","Universal Render Pipeline/Unlit",new Color(.8f,1,1));
            beam=Material("Energy particles","Rift Defense/Energy FX",Color.white);
            var balance=ScriptableObject.CreateInstance<RiftBalance>();AssetDatabase.CreateAsset(balance,Root+"/Config/RiftBalance.asset");
            var catalog=ScriptableObject.CreateInstance<RiftCatalog>();catalog.balance=balance;
            catalog.validPreview=Material("Build allowed","Universal Render Pipeline/Unlit",new Color(.15f,.95f,.38f));catalog.invalidPreview=Material("Build blocked","Universal Render Pipeline/Unlit",new Color(1,.15f,.1f));
            catalog.font=AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>("Assets/RiftDefense/UI/RiftCyrillicSDF.asset");if(catalog.font==null)throw new Exception("Missing Cyrillic font");
            catalog.core=Core();catalog.enemies=new GameObject[4];for(int i=0;i<4;i++)catalog.enemies[i]=Enemy(i);
            catalog.turrets=new GameObject[3];for(int i=0;i<3;i++)catalog.turrets[i]=Turret(i);
            catalog.blaster=Weapon();catalog.portal=Portal();catalog.effect=Effect();catalog.projectile=Projectile();Audio(catalog);
            AssetDatabase.CreateAsset(catalog,Root+"/Config/RiftCatalog.asset");return catalog;
        }
        static GameObject Source(string name,Material material)
        {
            string dest=Root+"/Models/"+name;var model=AssetDatabase.LoadAssetAtPath<GameObject>(dest+".prefab");
            if(model==null)model=RiftMeshImport.Import("Assets/RiftDefense/ThirdParty/Kenney/SourceModels/"+name+".glb",dest,material);return model;
        }
        static Transform Child(Transform parent,string name,Vector3 position)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;return go.transform;}
        static GameObject Geometry(Transform parent,string name,Mesh mesh,Material material,Vector3 position,Vector3 scale,Quaternion rotation)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;go.transform.localScale=scale;go.transform.localRotation=rotation;go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;return go;
        }
        static Transform Model(Transform parent,string source,Material material,float size,Vector3 position,bool grounded=false)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(Source(source,material));obj.transform.SetParent(parent,false);var mesh=obj.GetComponent<MeshFilter>().sharedMesh;var bounds=mesh.bounds;
            float factor=size/Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);obj.transform.localScale=Vector3.one*factor;
            obj.transform.localPosition=position-(grounded?new Vector3(bounds.center.x,bounds.min.y,bounds.center.z):bounds.center)*factor;obj.GetComponent<MeshRenderer>().sharedMaterial=material;return obj.transform;
        }
        static Mesh MeshAsset(string name,Func<Mesh> create)
        {string path=Root+"/Models/"+name+".asset";var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(mesh!=null)return mesh;mesh=create();mesh.name=name;AssetDatabase.CreateAsset(mesh,path);return mesh;}
        static Mesh Prism()=>MeshAsset("Hexagonal beveled housing",()=>
        {
            var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();
            const int n=8;for(int layer=0;layer<4;layer++)for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n;float r=layer==0||layer==3?.82f:1;float y=layer==0?0:layer==1?.12f:layer==2?.88f:1;vertices.Add(new Vector3(Mathf.Cos(a)*r,y,Mathf.Sin(a)*r));}
            for(int layer=0;layer<3;layer++)for(int i=0;i<n;i++){int a=layer*n+i,b=layer*n+(i+1)%n,c=b+n,d=a+n;triangles.AddRange(new[]{a,c,b,a,d,c});}
            for(int i=1;i<n-1;i++){triangles.AddRange(new[]{0,i,i+1,3*n,3*n+i+1,3*n+i});}
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        });
        static Mesh Ring()=>MeshAsset("Energy annulus",()=>
        {
            var v=new System.Collections.Generic.List<Vector3>();var t=new System.Collections.Generic.List<int>();const int n=48;
            for(int i=0;i<n;i++){float a=i*Mathf.PI*2/n,b=(i+1)*Mathf.PI*2/n;int k=v.Count;v.Add(new Vector3(Mathf.Cos(a),Mathf.Sin(a),0));v.Add(new Vector3(Mathf.Cos(b),Mathf.Sin(b),0));v.Add(new Vector3(Mathf.Cos(a)*.88f,Mathf.Sin(a)*.88f,0));v.Add(new Vector3(Mathf.Cos(b)*.88f,Mathf.Sin(b)*.88f,0));t.AddRange(new[]{k,k+2,k+1,k+1,k+2,k+3,k+1,k+2,k,k+3,k+2,k+1});}
            var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        });
        static Mesh Crystal()=>MeshAsset("Ion crystal",()=>
        {
            var v=new System.Collections.Generic.List<Vector3>();var t=new System.Collections.Generic.List<int>();
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3,b=(i+1)*Mathf.PI/3;int k=v.Count;v.Add(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a)));v.Add(new Vector3(Mathf.Cos(b),0,Mathf.Sin(b)));v.Add(Vector3.up);v.Add(Vector3.down);t.AddRange(new[]{k,k+2,k+1,k,k+1,k+3});}
            var mesh=new Mesh();mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        });
        static RiftEntity Entity(GameObject root,float radius,float height,float barWidth)
        {
            var entity=root.AddComponent<RiftEntity>();entity.radius=radius;entity.aim=Child(root.transform,"Aim",new Vector3(0,height*.5f,0));
            var col=root.AddComponent<CapsuleCollider>();col.radius=radius;col.height=Mathf.Max(radius*2,height);col.center=new Vector3(0,height*.5f,0);
            entity.healthBar=Child(root.transform,"Health",new Vector3(0,height+.05f,0));entity.healthBar.localScale=new Vector3(barWidth,.014f,.002f);
            var back=Geometry(entity.healthBar,"Background",Prism(),enemyMetal,new Vector3(0,-.5f,.01f),new Vector3(.5f,1,1),Quaternion.identity);
            entity.healthFill=Child(entity.healthBar,"Fill",Vector3.zero);Geometry(entity.healthFill,"Energy",Prism(),cyan,new Vector3(0,-.5f,-.01f),new Vector3(.49f,.9f,1),Quaternion.identity);
            return entity;
        }
        static GameObject Save(GameObject root,string name)
        {var prefab=PrefabUtility.SaveAsPrefabAsset(root,Root+"/Prefabs/"+name+".prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;}
        static GameObject Core()
        {
            var root=new GameObject("Энергетическое ядро");var e=Entity(root,.12f,.29f,.28f);
            Geometry(root.transform,"Armored foundation",Prism(),metal,Vector3.zero,new Vector3(.12f,.045f,.12f),Quaternion.identity);
            Geometry(root.transform,"Ion heart",Crystal(),white,new Vector3(0,.15f,0),new Vector3(.055f,.105f,.055f),Quaternion.identity);
            Geometry(root.transform,"Ground conductor",Ring(),cyan,new Vector3(0,.046f,0),Vector3.one*.113f,Quaternion.Euler(90,0,0));
            e.rotor=Child(root.transform,"Magnetic containment rotor",new Vector3(0,.15f,0));
            for(int i=0;i<3;i++)
            {
                float a=i*Mathf.PI*2/3;Vector3 p=new Vector3(Mathf.Cos(a)*.065f,.05f,Mathf.Sin(a)*.065f);
                Model(root.transform,"barrel",lightMetal,.10f,p,true);
                Geometry(root.transform,"Conduit "+i,Prism(),cyan,p+new Vector3(0,.025f,0),new Vector3(.012f,.17f,.012f),Quaternion.identity);
                Geometry(e.rotor,"Gyro "+i,Ring(),cyan,Vector3.zero,Vector3.one*.082f,Quaternion.Euler(65,i*60,0));
            }
            return Save(root,"EnergyCore");
        }
        static GameObject Enemy(int type)
        {
            string[] names={"Scout","Assault","Heavy","RiftCommander"};string[] models={"craft_speederA","craft_speederB","craft_miner","craft_cargoB"};float[] sizes={.24f,.33f,.43f,.78f};
            var root=new GameObject(names[type]);float radius=sizes[type]*.42f;var e=Entity(root,radius,0,sizes[type]);e.aim.localPosition=Vector3.zero;e.healthBar.localPosition=new Vector3(0,sizes[type]*.4f+.05f,0);
            root.GetComponent<CapsuleCollider>().center=Vector3.zero;Model(root.transform,models[type],enemyMetal,sizes[type],Vector3.zero);
            Geometry(root.transform,"Targeting eye",Crystal(),red,new Vector3(0,.025f,sizes[type]*.35f),new Vector3(sizes[type]*.14f,sizes[type]*.1f,sizes[type]*.1f),Quaternion.identity);
            var rotor=Child(root.transform,"Gravitic drive",Vector3.zero);e.rotor=rotor;
            Geometry(rotor,"Red grav ring",Ring(),red,new Vector3(0,-sizes[type]*.13f,0),Vector3.one*sizes[type]*.28f,Quaternion.Euler(90,0,0));
            if(type>=2)for(int i=-1;i<=1;i+=2){var pod=Model(root.transform,"turret_single",enemyMetal,sizes[type]*.3f,new Vector3(i*sizes[type]*.35f,0,0));Geometry(pod,"Hostile emitter",Crystal(),red,new Vector3(0,0,.5f),Vector3.one*.12f,Quaternion.identity);}
            root.AddComponent<RiftEnemy>();return Save(root,names[type]);
        }
        static GameObject Turret(int type)
        {
            string[] names={"MachineTurret","LaserTurret","RocketTurret"};string[] sources={"turret_single","satelliteDish","turret_double"};var root=new GameObject(names[type]);var e=Entity(root,.105f,.24f,.25f);var turret=root.AddComponent<RiftTurret>();
            Geometry(root.transform,"Fixed armored base",Prism(),metal,Vector3.zero,new Vector3(.105f,.05f,.105f),Quaternion.identity);
            Geometry(root.transform,"Power ring",Ring(),cyan,new Vector3(0,.051f,0),Vector3.one*.093f,Quaternion.Euler(90,0,0));
            turret.pivot=Child(root.transform,"Aiming gimbal",new Vector3(0,.12f,0));Model(turret.pivot,sources[type],lightMetal,.19f,Vector3.zero);
            if(type==2)for(int side=-1;side<=1;side+=2)Geometry(turret.pivot,"Rocket pod",Prism(),metal,new Vector3(side*.045f,0,.035f),new Vector3(.027f,.115f,.027f),Quaternion.Euler(90,0,0));
            turret.muzzle=Child(turret.pivot,"Muzzle",new Vector3(0,0,.13f));Geometry(turret.muzzle,"Emitter",Crystal(),cyan,Vector3.zero,Vector3.one*(type==1?.023f:.012f),Quaternion.identity);
            turret.levelIndicators=new GameObject[3];for(int i=0;i<3;i++)turret.levelIndicators[i]=Geometry(root.transform,"Upgrade indicator "+i,Crystal(),cyan,new Vector3((i-1)*.03f,.055f,-.077f),Vector3.one*.008f,Quaternion.identity);
            return Save(root,names[type]);
        }
        static GameObject Weapon()
        {
            var root=new GameObject("Ion Blaster");Model(root.transform,"blaster-e",metal,.30f,Vector3.zero);
            Geometry(root.transform,"Ion cell",Crystal(),cyan,new Vector3(0,.02f,.01f),new Vector3(.015f,.028f,.025f),Quaternion.identity);return Save(root,"IonBlaster");
        }
        static GameObject Portal()
        {
            var root=new GameObject("Пространственный разлом");var p=root.AddComponent<RiftPortal>();p.ring=Child(root.transform,"Outer field",Vector3.zero);p.innerRing=Child(root.transform,"Inner field",Vector3.zero);
            Geometry(p.ring,"Rift frame",Ring(),purple,Vector3.zero,Vector3.one*.29f,Quaternion.identity);Geometry(p.innerRing,"Inner ring",Ring(),white,Vector3.zero,Vector3.one*.22f,Quaternion.identity);
            for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Geometry(p.ring,"Gate node "+i,Crystal(),purple,new Vector3(Mathf.Sin(a)*.27f,Mathf.Cos(a)*.27f,0),new Vector3(.026f,.05f,.02f),Quaternion.Euler(0,0,-i*45));}
            var surface=GameObject.CreatePrimitive(PrimitiveType.Quad);surface.name="Animated rift membrane";UnityEngine.Object.DestroyImmediate(surface.GetComponent<Collider>());surface.transform.SetParent(root.transform,false);surface.transform.localScale=Vector3.one*.53f;surface.GetComponent<Renderer>().sharedMaterial=Material("Rift membrane","Rift Defense/Portal",new Color(.6f,.1f,1,.75f));
            return Save(root,"Portal");
        }
        static GameObject Effect()
        {
            var root=new GameObject("Pooled energy effect");var line=root.AddComponent<LineRenderer>();line.sharedMaterial=beam;line.useWorldSpace=true;line.positionCount=2;line.numCapVertices=2;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            Geometry(root.transform,"Impact crystal",Crystal(),white,Vector3.zero,Vector3.one*.05f,Quaternion.identity);return Save(root,"EnergyEffect");
        }
        static GameObject Projectile()
        {
            var root=new GameObject("Pooled ion projectile");root.AddComponent<RiftProjectile>();Geometry(root.transform,"Warhead",Crystal(),white,Vector3.zero,new Vector3(.012f,.012f,.045f),Quaternion.Euler(90,0,0));return Save(root,"IonProjectile");
        }
        static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/RiftDefense/ThirdParty/Kenney/Audio/"+name+".ogg");
        static void Audio(RiftCatalog c)
        {
            foreach(string guid in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/RiftDefense/ThirdParty/Kenney/Audio"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(guid);var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=true;var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.sampleRateSetting=AudioSampleRateSetting.OverrideSampleRate;settings.sampleRateOverride=22050;importer.defaultSampleSettings=settings;importer.SaveAndReimport();
            }
            c.shot=Clip("lasersmall_000");c.machinegun=Clip("laserretro_000");c.laser=Clip("laserlarge_000");c.rocket=Clip("dooropen_000");c.reload=Clip("doorclose_000");c.impact=Clip("impactmetal_000");c.explosion=Clip("explosioncrunch_000");c.portalOpen=Clip("forcefield_000");c.portalClose=Clip("doorclose_000");c.coreHum=Clip("enginecircular_000");c.coreDamage=Clip("impactmetal_000");c.build=Clip("forcefield_000");c.upgrade=Clip("dooropen_000");
            c.uiClick=Synth("Interface",.09f,0);c.waveStart=Synth("Wave start",.8f,1);c.waveEnd=Synth("Wave complete",1.2f,2);c.victory=Synth("Victory",2.4f,3);c.defeat=Synth("Defeat",2.2f,4);c.menuMusic=Synth("Menu ambient",16,5);c.battleMusic=Synth("Defense pulse",16,6);
            foreach(var clip in new[]{c.shot,c.reload,c.impact,c.explosion,c.portalOpen,c.coreHum})if(clip==null)throw new Exception("Missing required Kenney audio");
        }
        static AudioClip Synth(string name,float seconds,int kind)
        {
            int rate=22050,count=Mathf.RoundToInt(seconds*rate);string path=Root+"/Audio/"+name+".wav";
            using(var stream=new FileStream(path,FileMode.Create))using(var w=new BinaryWriter(stream))
            {
                w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));w.Write(36+count*2);w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write(System.Text.Encoding.ASCII.GetBytes("data"));w.Write(count*2);
                float[] notes={220,261.6256f,329.6276f,440,523.251f,659.255f,440,329.6276f};
                for(int i=0;i<count;i++)
                {
                    float t=(float)i/rate;float edge=Mathf.Min(1,Mathf.Min(t*4,(seconds-t)*4));float value;
                    if(kind>=5){float pulse=.65f+.35f*Mathf.Sin(t*Mathf.PI*2*.5f);float freq=notes[Mathf.FloorToInt(t*2)%notes.Length]*(kind==6?.5f:.25f);value=(Mathf.Sin(2*Mathf.PI*55*t)*.3f+Mathf.Sin(2*Mathf.PI*82.5f*t)*.17f+Mathf.Sin(2*Mathf.PI*freq*t)*.2f*(1-(t*2%1)))*pulse*edge;}
                    else {float freq=kind==0?1200:kind==4?330*(1-t/seconds*.7f):notes[Mathf.Min(notes.Length-1,Mathf.FloorToInt(t/seconds*6))];value=Mathf.Sin(2*Mathf.PI*freq*t)*Mathf.Exp(-t*(kind==0?45:1.6f))*edge;}
                    w.Write((short)(Mathf.Clamp(value,-1,1)*9000));
                }
            }
            AssetDatabase.ImportAsset(path);return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
    }
}

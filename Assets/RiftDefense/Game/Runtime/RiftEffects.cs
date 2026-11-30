using System.Collections.Generic;
using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftEffects
    {
        struct Fx {public GameObject obj;public LineRenderer line;public Transform spark;public Vector3 a,b;public Color color;public float remaining,total,size;public bool beam;}
        readonly List<Fx> active=new(40); readonly RiftGame game;readonly MaterialPropertyBlock block=new();
        public int ActiveCount=>active.Count;
        public RiftEffects(RiftGame game){this.game=game;}
        public void Burst(Vector3 position,Color color,float size)=>Create(position,position,color,size,.3f,false);
        public void Beam(Vector3 a,Vector3 b,Color color,float width=.012f,float duration=.09f)=>Create(a,b,color,width,duration,true);
        void Create(Vector3 a,Vector3 b,Color color,float size,float duration,bool beam)
        {
            if(active.Count>=(RiftSettings.Quality==0?18:RiftSettings.Quality==1?28:40))return;
            var obj=game.Pool.Take(game.Catalog.effect,a,Quaternion.identity);var line=obj.GetComponent<LineRenderer>();var spark=obj.transform.GetChild(0);
            line.enabled=beam;if(beam){line.positionCount=2;line.SetPosition(0,a);line.SetPosition(1,b);line.startWidth=line.endWidth=size;line.startColor=line.endColor=color;}
            spark.position=b;spark.localScale=Vector3.one*(beam?.035f:size*.25f);block.SetColor("_BaseColor",color);spark.GetComponent<Renderer>().SetPropertyBlock(block);
            active.Add(new Fx{obj=obj,line=line,spark=spark,a=a,b=b,color=color,remaining=duration,total=duration,size=size,beam=beam});
        }
        public void Tick(float dt)
        {
            for(int i=active.Count-1;i>=0;i--)
            {
                var fx=active[i];fx.remaining-=dt;if(fx.remaining<=0){game.Pool.Return(fx.obj);active.RemoveAt(i);continue;}
                float t=1-fx.remaining/fx.total;
                fx.spark.localScale=Vector3.one*(fx.beam?.035f:fx.size*(.3f+t));fx.spark.Rotate(new Vector3(90,70,30)*dt);
                if(fx.beam){var color=fx.color;color.a=fx.remaining/fx.total;fx.line.startColor=fx.line.endColor=color;}
                active[i]=fx;
            }
        }
        public void Clear(){foreach(var fx in active)game.Pool.Return(fx.obj);active.Clear();}
    }
}

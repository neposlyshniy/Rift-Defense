using UnityEngine;
using UnityEngine.UI;
namespace RiftDefense.Game
{
    public enum RiftGlyphKind { Core,Energy,Fire,Build,Reload,Pause,Chevron,Target,Settings }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RiftGlyph : MaskableGraphic
    {
        public RiftGlyphKind kind;
        void Line(VertexHelper vh,Vector2 a,Vector2 b,float width=2)
        {var r=rectTransform.rect;float s=Mathf.Min(r.width,r.height)*.45f;a=r.center+a*s;b=r.center+b*s;var n=new Vector2(-(b-a).y,(b-a).x).normalized*width;int k=vh.currentVertCount;vh.AddVert(a+n,color,Vector2.zero);vh.AddVert(b+n,color,Vector2.zero);vh.AddVert(b-n,color,Vector2.zero);vh.AddVert(a-n,color,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
        void Ring(VertexHelper v,float radius,int sides=8,float start=0,float arc=360){for(int i=0;i<sides;i++){float a=(start+arc*i/sides)*Mathf.Deg2Rad,b=(start+arc*(i+1)/sides)*Mathf.Deg2Rad;Line(v,new Vector2(Mathf.Sin(a),Mathf.Cos(a))*radius,new Vector2(Mathf.Sin(b),Mathf.Cos(b))*radius,1.4f);}}
        protected override void OnPopulateMesh(VertexHelper v)
        {
            v.Clear();switch(kind)
            {
                case RiftGlyphKind.Fire:
                    Line(v,new(-.45f,-.7f),new(.45f,-.7f),3);Line(v,new(-.45f,-.5f),new(.45f,-.5f),3);Line(v,new(-.35f,-.5f),new(-.35f,.35f),4);Line(v,new(.35f,-.5f),new(.35f,.35f),4);Line(v,new(-.35f,.35f),new(0,.95f),4);Line(v,new(0,.95f),new(.35f,.35f),4);Line(v,new(-.35f,.35f),new(.35f,.35f),4);break;
                case RiftGlyphKind.Energy:Line(v,new(.25f,1),new(-.5f,-.1f));Line(v,new(-.5f,-.1f),new(.45f,.1f));Line(v,new(.45f,.1f),new(-.25f,-1));break;
                case RiftGlyphKind.Pause:Line(v,new(-.35f,-.7f),new(-.35f,.7f),3);Line(v,new(.35f,-.7f),new(.35f,.7f),3);break;
                case RiftGlyphKind.Chevron:Line(v,new(-.35f,-.7f),new(.35f,0));Line(v,new(.35f,0),new(-.35f,.7f));break;
                case RiftGlyphKind.Build:Ring(v,.85f,6);Line(v,new(-.45f,0),new(.45f,0));Line(v,new(0,-.45f),new(0,.45f));break;
                case RiftGlyphKind.Core:Ring(v,.85f,6);Ring(v,.4f,4);break;
                case RiftGlyphKind.Reload:Ring(v,.75f,22,35,285);Line(v,new(.45f,.7f),new(.9f,.65f));Line(v,new(.9f,.65f),new(.8f,.2f));break;
                case RiftGlyphKind.Settings:Ring(v,.8f,12);Ring(v,.3f,12);break;
                default:Ring(v,.72f,32);Line(v,new(-1,0),new(-.42f,0));Line(v,new(.42f,0),new(1,0));Line(v,new(0,-1),new(0,-.42f));Line(v,new(0,.42f),new(0,1));break;
            }
        }
    }
}

using UnityEngine;
using UnityEngine.UI;
namespace RiftDefense.Game
{
    /// <summary>A clipped military HUD plate. Geometry stays inside the RectTransform.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RiftPanelGraphic : MaskableGraphic
    {
        public Color edge=new(.15f,.85f,.95f,.6f);public float cut=14,stroke=1.2f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;float c=Mathf.Min(cut,Mathf.Min(r.width,r.height)*.25f);
            Vector2[] p={new(r.xMin+c,r.yMin),new(r.xMax,r.yMin),new(r.xMax,r.yMax-c),new(r.xMax-c,r.yMax),new(r.xMin,r.yMax),new(r.xMin,r.yMin+c)};
            vh.AddVert(r.center,color,Vector2.zero);foreach(var v in p)vh.AddVert(v,color,Vector2.zero);
            for(int i=0;i<6;i++)vh.AddTriangle(0,i+1,(i+1)%6+1);
            for(int i=0;i<6;i++){var a=p[i];var b=p[(i+1)%6];var n=(r.center-(a+b)*.5f).normalized*stroke;int k=vh.currentVertCount;vh.AddVert(a,edge,Vector2.zero);vh.AddVert(b,edge,Vector2.zero);vh.AddVert(b+n,edge,Vector2.zero);vh.AddVert(a+n,edge,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
        }
    }
}

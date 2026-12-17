using UnityEngine;
using UnityEngine.UI;
namespace RiftDefense.Game
{
 /// <summary>Lightweight UI geometry: beveled glass plates, circular touch controls and thin energy tracery.</summary>
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RiftFrameGraphic:MaskableGraphic
 {
  public Color accent=new(.03f,.95f,1);public bool emphasis,round,frameOnly;public float cut=22;
  protected override void OnPopulateMesh(VertexHelper vh)
  {
   vh.Clear();var r=rectTransform.rect;int n=round?64:8;var p=new Vector2[n];float c=Mathf.Min(cut,Mathf.Min(r.width,r.height)*.24f);
   if(round)for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;p[i]=r.center+new Vector2(Mathf.Cos(a)*r.width*.5f,Mathf.Sin(a)*r.height*.5f);}
   else p=new[]{new Vector2(r.xMin+c,r.yMin),new Vector2(r.xMax-c,r.yMin),new Vector2(r.xMax,r.yMin+c),new Vector2(r.xMax,r.yMax-c),new Vector2(r.xMax-c,r.yMax),new Vector2(r.xMin+c,r.yMax),new Vector2(r.xMin,r.yMax-c),new Vector2(r.xMin,r.yMin+c)};
   if(!frameOnly){vh.AddVert(r.center,color,Vector2.zero);foreach(var v in p){var gradient=color;gradient.r*=v.y>r.center.y?1.7f:.7f;gradient.g*=v.y>r.center.y?1.7f:.7f;vh.AddVert(v,gradient,Vector2.zero);}for(int i=0;i<n;i++)vh.AddTriangle(0,i+1,(i+1)%n+1);}
   for(int i=0;i<n;i++)
   {
    var a=p[i];var b=p[(i+1)%n];var line=accent;line.a=emphasis?.95f:.38f;Strip(vh,a,b,(r.center-(a+b)*.5f).normalized*(emphasis?2.5f:1.2f),line);
    if((round&&i%16<8)||(!round&&(i==1||i==4||i==7))){var bright=accent;bright.a=emphasis?1:.75f;Strip(vh,Vector2.Lerp(a,b,.12f),Vector2.Lerp(a,b,.72f),(r.center-(a+b)*.5f).normalized*(emphasis?6:3),bright);}
   }
  }
  static void Strip(VertexHelper vh,Vector2 a,Vector2 b,Vector2 inward,Color c){int k=vh.currentVertCount;vh.AddVert(a,c,Vector2.zero);vh.AddVert(b,c,Vector2.zero);vh.AddVert(b+inward,c,Vector2.zero);vh.AddVert(a+inward,c,Vector2.zero);vh.AddTriangle(k,k+1,k+2);vh.AddTriangle(k,k+2,k+3);}
 }
}

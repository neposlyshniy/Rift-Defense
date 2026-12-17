using UnityEngine;
using UnityEngine.UI;
namespace RiftDefense.Game
{
 [RequireComponent(typeof(CanvasRenderer))]
 public sealed class RiftBackdropGraphic:MaskableGraphic
 {
  protected override void OnPopulateMesh(VertexHelper v)
  {
   v.Clear();var r=rectTransform.rect;
   Cloud(v,r,new(.2f,.34f),.65f,new(.01f,.4f,.55f,.26f));Cloud(v,r,new(.87f,.75f),.48f,new(.35f,.04f,.6f,.24f));
   for(int i=0;i<17;i++){float x=r.xMin+r.width*i/16f;Line(v,new(x,r.yMin),new(x+r.width*.16f,r.yMin+r.height*.22f),new(.04f,.6f,.7f,.08f));}
   for(int i=0;i<8;i++){float y=r.yMin+r.height*.22f*i*i/49;Line(v,new(r.xMin,y),new(r.xMax,y),new(.04f,.6f,.7f,.07f));}
   for(int i=0;i<6;i++){float y=r.yMin+r.height*(.26f+i*.105f);Line(v,new(r.xMin+25,y),new(r.xMin+70,y+45),new(.2f,.65f,.7f,.19f));Line(v,new(r.xMax-25,y),new(r.xMax-70,y+45),new(.4f,.2f,.7f,.19f));}
  }
  static void Cloud(VertexHelper v,Rect r,Vector2 position,float radius,Color color)
  {
   var c=new Vector2(r.xMin+r.width*position.x,r.yMin+r.height*position.y);int k=v.currentVertCount;v.AddVert(c,color,Vector2.zero);var edge=color;edge.a=0;
   for(int i=0;i<65;i++){float a=i*2*Mathf.PI/64;v.AddVert(c+new Vector2(Mathf.Cos(a)*r.width*radius,Mathf.Sin(a)*r.height*radius),edge,Vector2.zero);if(i>0)v.AddTriangle(k,k+i,k+i+1);}
  }
  static void Line(VertexHelper v,Vector2 a,Vector2 b,Color c){int k=v.currentVertCount;var n=new Vector2(-(b-a).y,(b-a).x).normalized*.6f;v.AddVert(a+n,c,Vector2.zero);v.AddVert(b+n,c,Vector2.zero);v.AddVert(b-n,c,Vector2.zero);v.AddVert(a-n,c,Vector2.zero);v.AddTriangle(k,k+1,k+2);v.AddTriangle(k,k+2,k+3);}
 }
}

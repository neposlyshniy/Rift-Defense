using UnityEngine;
namespace RiftDefense.Game
{
 [RequireComponent(typeof(CanvasGroup))]
 public sealed class RiftScreenReveal : MonoBehaviour
 {
  CanvasGroup group;float t;
  void OnEnable(){group=GetComponent<CanvasGroup>();t=0;group.alpha=0;}
  void Update(){t+=Time.unscaledDeltaTime;group.alpha=Mathf.SmoothStep(0,1,t/.2f);}
 }
}

using UnityEngine;
namespace RiftDefense.Game
{
 [RequireComponent(typeof(CanvasGroup))]
 public sealed class RiftScreenReveal:MonoBehaviour
 {
  CanvasGroup group;bool visible=true;
  void Awake(){group=GetComponent<CanvasGroup>();}
  void OnEnable(){if(group==null)group=GetComponent<CanvasGroup>();visible=true;group.alpha=0;group.interactable=group.blocksRaycasts=true;}
  public void SetVisible(bool value){if(value){if(!gameObject.activeSelf)gameObject.SetActive(true);visible=true;}else visible=false;if(group==null)group=GetComponent<CanvasGroup>();group.interactable=group.blocksRaycasts=value;}
  void Update(){group.alpha=Mathf.MoveTowards(group.alpha,visible?1:0,Time.unscaledDeltaTime*7);if(!visible&&group.alpha<=0)gameObject.SetActive(false);}
 }
}

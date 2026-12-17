using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Touch=UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase=UnityEngine.InputSystem.TouchPhase;
namespace RiftDefense.AR
{
    /// <summary>Shared, non-allocating gesture state for core placement, construction and selection.</summary>
    public sealed class ARPlacementGestures
    {
        public readonly struct Pointer
        {
            public readonly int id; public readonly Vector2 position; public readonly TouchPhase phase;
            public Pointer(int id,Vector2 position,TouchPhase phase){this.id=id;this.position=position;this.phase=phase;}
        }
        readonly Pointer[] sample=new Pointer[3];readonly List<RaycastResult> uiHits=new();
        int finger=-1;bool suppress,two;Vector2 down,last,aBefore,bBefore;float downAt;
        public void Reset(){finger=-1;suppress=two=false;}
        public bool OverUI(Vector2 point)
        {
            if(EventSystem.current==null)return false;
            uiHits.Clear();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},uiHits);return uiHits.Count>0;
        }
        public void Tick(bool placement,Action<Vector2> move,Action<float,float> adjust,Action<Vector2> tap)
        {
            int count=0;var touches=Touch.activeTouches;
            for(int i=0;i<touches.Count&&count<3;i++){var t=touches[i];sample[count++]=new Pointer(t.touchId,t.screenPosition,t.phase);}
#if UNITY_EDITOR
            if(count==0&&Mouse.current!=null)
            {
                var mouse=Mouse.current;
                if(mouse.leftButton.wasPressedThisFrame)sample[count++]=new Pointer(-10,mouse.position.ReadValue(),TouchPhase.Began);
                else if(mouse.leftButton.wasReleasedThisFrame)sample[count++]=new Pointer(-10,mouse.position.ReadValue(),TouchPhase.Ended);
                else if(mouse.leftButton.isPressed)sample[count++]=new Pointer(-10,mouse.position.ReadValue(),TouchPhase.Moved);
            }
#endif
            Process(sample,count,placement,move,adjust,tap,Time.unscaledTime);
        }
        // Public so editor regression checks can drive the same recognizer without inventing AR planes.
        public void Process(Pointer[] pointers,int count,bool placement,Action<Vector2> move,Action<float,float> adjust,Action<Vector2> tap,float now)
        {
            int live=0;Pointer one=default,second=default;bool ended=false;Vector2 end=last;
            for(int i=0;i<count;i++)
            {
                var p=pointers[i];
                if(p.phase==TouchPhase.Began&&OverUI(p.position))suppress=true;
                if(p.phase==TouchPhase.Canceled){suppress=true;continue;}
                if(p.phase==TouchPhase.Ended){if(p.id==finger){ended=true;end=p.position;}continue;}
                if(live++==0)one=p;else if(live==2)second=p;
            }
            if(live==0)
            {
                float slop=Mathf.Max(18,Mathf.Min(Screen.width,Screen.height)*.025f);
                if(ended&&!placement&&!suppress&&!two&&finger!=-1&&now-downAt<=.6f&&Vector2.Distance(down,end)<=slop&&!OverUI(end))tap?.Invoke(end);
                Reset();return;
            }
            if(live>2){suppress=true;return;}
            if(suppress)return;
            if(live==2)
            {
                if(!placement){suppress=true;return;}
                if(OverUI(one.position)||OverUI(second.position)){suppress=true;return;}
                if(one.id>second.id){var swap=one;one=second;second=swap;}
                if(two)
                {
                    float before=Vector2.Distance(aBefore,bBefore),after=Vector2.Distance(one.position,second.position);
                    if(before>16&&after>16)adjust?.Invoke(Vector2.SignedAngle(bBefore-aBefore,second.position-one.position),Mathf.Clamp(after/before,.7f,1.4f));
                }
                aBefore=one.position;bBefore=second.position;two=true;return;
            }
            // Lifting one finger after a two-finger gesture must not drag the object to the survivor.
            if(two){two=false;suppress=true;return;}
            if(finger==-1)
            {
                if(one.phase!=TouchPhase.Began)return;
                finger=one.id;down=last=one.position;downAt=now;
                if(placement&&!OverUI(one.position))move?.Invoke(one.position);return;
            }
            if(one.id!=finger){suppress=true;return;}
            if(placement&&(one.position-last).sqrMagnitude>=4&&!OverUI(one.position))move?.Invoke(one.position);
            last=one.position;
        }
    }
}

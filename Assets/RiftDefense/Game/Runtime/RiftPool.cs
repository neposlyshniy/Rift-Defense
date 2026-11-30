using System.Collections.Generic;
using UnityEngine;
namespace RiftDefense.Game
{
    public sealed class RiftPool
    {
        readonly Dictionary<GameObject,Stack<GameObject>> free=new();
        readonly Dictionary<GameObject,GameObject> sources=new();
        readonly Transform storage;
        public int Created {get;private set;}
        public RiftPool(Transform storage){this.storage=storage;}
        public GameObject Take(GameObject prefab,Vector3 position,Quaternion rotation)
        {
            if(!free.TryGetValue(prefab,out var stack)){stack=new();free.Add(prefab,stack);}
            GameObject obj=null;while(stack.Count>0&&obj==null)obj=stack.Pop();
            if(obj==null){obj=Object.Instantiate(prefab,storage);sources.Add(obj,prefab);Created++;}
            obj.transform.SetParent(storage,false);obj.transform.SetPositionAndRotation(position,rotation);obj.transform.localScale=prefab.transform.localScale;obj.SetActive(true);return obj;
        }
        public void Return(GameObject obj)
        {
            if(obj==null||!obj.activeSelf)return;obj.SetActive(false);obj.transform.SetParent(storage,false);
            if(sources.TryGetValue(obj,out var prefab))free[prefab].Push(obj);else Object.Destroy(obj);
        }
        public void ClearActive(){foreach(var pair in sources)if(pair.Key!=null&&pair.Key.activeSelf)Return(pair.Key);}
    }
}

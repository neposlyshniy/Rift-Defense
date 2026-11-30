using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
namespace RiftDefense.Editor
{
    // Small, editor-only uncompressed GLB geometry reader. No runtime loader or package dependency.
    public static class RiftMeshImport
    {
        [Serializable] class Gltf {public Node[] nodes;public MeshDef[] meshes;public Accessor[] accessors;public View[] bufferViews;}
        [Serializable] class Node {public int mesh=-1;public int[] children;public float[] translation,rotation,scale,matrix;public string name;}
        [Serializable] class MeshDef {public Primitive[] primitives;}
        [Serializable] class Primitive {public Attributes attributes;public int indices=-1;public int mode=4;}
        [Serializable] class Attributes {public int POSITION=-1,NORMAL=-1,TEXCOORD_0=-1;}
        [Serializable] class Accessor {public int bufferView,byteOffset,componentType,count;public string type;}
        [Serializable] class View {public int byteOffset,byteLength,byteStride;}
        public static GameObject Import(string source,string destination,Material material)
        {
            byte[] file=File.ReadAllBytes(source);if(BitConverter.ToUInt32(file,0)!=0x46546c67)throw new Exception("Not GLB: "+source);
            int jsonLength=BitConverter.ToInt32(file,12);var gltf=JsonUtility.FromJson<Gltf>(Encoding.UTF8.GetString(file,20,jsonLength));int binStart=20+jsonLength+8;
            var vertices=new List<Vector3>();var normals=new List<Vector3>();var indices=new List<int>();
            var childSet=new HashSet<int>();foreach(var node in gltf.nodes)if(node.children!=null)foreach(int child in node.children)childSet.Add(child);
            void Visit(int id,Matrix4x4 parent)
            {
                var node=gltf.nodes[id];Matrix4x4 matrix;
                if(node.matrix!=null&&node.matrix.Length==16){matrix=new Matrix4x4();for(int i=0;i<16;i++)matrix[i%4,i/4]=node.matrix[i];}
                else matrix=Matrix4x4.TRS(node.translation!=null?new Vector3(node.translation[0],node.translation[1],node.translation[2]):Vector3.zero,node.rotation!=null?new Quaternion(node.rotation[0],node.rotation[1],node.rotation[2],node.rotation[3]):Quaternion.identity,node.scale!=null?new Vector3(node.scale[0],node.scale[1],node.scale[2]):Vector3.one);
                matrix=parent*matrix;
                if(node.mesh>=0&&node.mesh<gltf.meshes.Length)
                {
                    foreach(var primitive in gltf.meshes[node.mesh].primitives)
                    {
                        if(primitive.mode!=4)throw new Exception("Only triangle GLB geometry is supported: "+source);
                        var accessor=gltf.accessors[primitive.attributes.POSITION];int offset=vertices.Count;
                        for(int i=0;i<accessor.count;i++)
                        {
                            Vector3 p=ReadVector3(gltf,file,binStart,primitive.attributes.POSITION,i);p=matrix.MultiplyPoint3x4(p);p.z=-p.z;vertices.Add(p);
                            Vector3 n=primitive.attributes.NORMAL>=0?ReadVector3(gltf,file,binStart,primitive.attributes.NORMAL,i):Vector3.up;n=matrix.inverse.transpose.MultiplyVector(n).normalized;n.z=-n.z;normals.Add(n);
                        }
                        int count=primitive.indices>=0?gltf.accessors[primitive.indices].count:accessor.count;
                        for(int i=0;i<count;i+=3)
                        {int a=ReadIndex(gltf,file,binStart,primitive.indices,i),b=ReadIndex(gltf,file,binStart,primitive.indices,i+1),c=ReadIndex(gltf,file,binStart,primitive.indices,i+2);indices.Add(offset+a);indices.Add(offset+c);indices.Add(offset+b);}
                    }
                }
                if(node.children!=null)foreach(int child in node.children)Visit(child,matrix);
            }
            for(int i=0;i<gltf.nodes.Length;i++)if(!childSet.Contains(i))Visit(i,Matrix4x4.identity);
            if(vertices.Count==0)throw new Exception("No GLB geometry: "+source);
            var mesh=new Mesh{name=Path.GetFileNameWithoutExtension(source)};if(vertices.Count>65535)mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetTriangles(indices,0);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,destination+".asset");
            var root=new GameObject(mesh.name);root.AddComponent<MeshFilter>().sharedMesh=mesh;root.AddComponent<MeshRenderer>().sharedMaterial=material;
            var prefab=PrefabUtility.SaveAsPrefabAsset(root,destination+".prefab");UnityEngine.Object.DestroyImmediate(root);return prefab;
        }
        static int Offset(Gltf g,int bin,Accessor a,int index,int size){var view=g.bufferViews[a.bufferView];return bin+view.byteOffset+a.byteOffset+index*(view.byteStride>0?view.byteStride:size);}
        static Vector3 ReadVector3(Gltf g,byte[] bytes,int bin,int id,int index){var a=g.accessors[id];if(a.componentType!=5126)throw new Exception("Expected float positions/normals");int p=Offset(g,bin,a,index,12);return new Vector3(BitConverter.ToSingle(bytes,p),BitConverter.ToSingle(bytes,p+4),BitConverter.ToSingle(bytes,p+8));}
        static int ReadIndex(Gltf g,byte[] bytes,int bin,int id,int index){if(id<0)return index;var a=g.accessors[id];int size=a.componentType==5125?4:a.componentType==5123?2:1;int p=Offset(g,bin,a,index,size);return size==4?(int)BitConverter.ToUInt32(bytes,p):size==2?BitConverter.ToUInt16(bytes,p):bytes[p];}
    }
}

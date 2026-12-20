using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Reader for the specific uncompressed single-skin GLB exported by Art/sculpt.py.
// Convert once at build time. Player builds only load a native Unity prefab.
internal static class StageModel
{
    const string Folder="Assets/Resources/People/";
    [Serializable] class Node { public string name; public float[] translation; public int[] children; }
    [Serializable] class View { public int byteOffset,byteLength; }
    [Serializable] class Skin { public int[] joints; }
    [Serializable] class Model { public Node[] nodes; public View[] bufferViews; public Skin[] skins; }

    internal static void Import()
    {
        ImportCharacter("madk1d","Artist");
        ImportCharacter("host","Host");
    }

    static void ImportCharacter(string source,string name)
    {
        using var reader=new BinaryReader(File.OpenRead("Art/"+source+".glb"));
        if(reader.ReadUInt32()!=0x46546C67 || reader.ReadInt32()!=2) throw new InvalidDataException();
        reader.ReadInt32();
        int len=reader.ReadInt32();
        if(reader.ReadUInt32()!=0x4e4f534a) throw new InvalidDataException();
        var data=JsonUtility.FromJson<Model>(Encoding.UTF8.GetString(reader.ReadBytes(len)));
        reader.ReadInt32();
        if(reader.ReadUInt32()!=0x004e4942) throw new InvalidDataException();
        long offset=reader.BaseStream.Position;
        void Seek(int n) => reader.BaseStream.Position=offset+data.bufferViews[n].byteOffset;
        int count=data.bufferViews[0].byteLength/12;
        Vector3[] Vectors(int n)
        {
            Seek(n);
            var result=new Vector3[count];
            for(int i=0;i<count;i++)
                result[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),-reader.ReadSingle());
            return result;
        }
        var rig=new GameObject("Stage"+name);
        try
        {
            int numBones=data.skins[0].joints.Length;
            var joints=new Transform[numBones];
            var bind=new Matrix4x4[numBones];
            for(int i=0;i<numBones;i++)
            {
                joints[i]=new GameObject(data.nodes[i].name).transform;
                joints[i].SetParent(rig.transform,false);
            }
            for(int i=0;i<numBones;i++)
            {
                Node node=data.nodes[i];
                if(node.children!=null)
                    foreach(int child in node.children) joints[child].SetParent(joints[i],false);
                var t=node.translation;
                joints[i].localPosition=new Vector3(t[0],t[1],-t[2]);
            }
            for(int i=0;i<numBones;i++) bind[i]=joints[i].worldToLocalMatrix;
            var colors=new Color[count];
            Seek(2);
            for(int i=0;i<count;i++) colors[i]=new Color(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            var weights=new BoneWeight[count];
            Seek(3);
            for(int i=0;i<count;i++)
            {
                weights[i].boneIndex0=reader.ReadUInt16();
                weights[i].boneIndex1=reader.ReadUInt16();
                reader.ReadUInt32();
            }
            Seek(4);
            for(int i=0;i<count;i++)
            {
                weights[i].weight0=reader.ReadSingle();
                weights[i].weight1=reader.ReadSingle();
                reader.ReadInt64();
                if(weights[i].weight1>weights[i].weight0)
                {
                    var w=weights[i];
                    (w.weight0,w.weight1)=(w.weight1,w.weight0);
                    (w.boneIndex0,w.boneIndex1)=(w.boneIndex1,w.boneIndex0);
                    weights[i]=w;
                }
            }
            Seek(5);
            int[] indices=new int[data.bufferViews[5].byteLength/4];
            for(int i=0;i<indices.Length;i+=3)
            {
                indices[i]=reader.ReadInt32();
                indices[i+2]=reader.ReadInt32();
                indices[i+1]=reader.ReadInt32();
            }
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+name+".asset");
            if(!mesh)
            {
                mesh=new Mesh();
                AssetDatabase.CreateAsset(mesh,Folder+name+".asset");
            }
            mesh.ClearBlendShapes();
            mesh.Clear();
            mesh.indexFormat=IndexFormat.UInt32;
            mesh.vertices=Vectors(0);
            mesh.normals=Vectors(1);
            mesh.colors=colors;
            mesh.triangles=indices;
            mesh.bindposes=bind;
            mesh.boneWeights=weights;
            if(data.bufferViews.Length>7)
            {
                Seek(7);
                var rest=mesh.vertices;
                var uv=new Vector4[count];
                var blink=new Vector3[count];
                var jaw=new Vector3[count];
                for(int i=0;i<count;i++)
                {
                    float mat=reader.ReadSingle();
                    var p=rest[i];
                    uv[i]=new Vector4(p.x,p.y,p.z,mat);
                    if(mat!=1 || p.y<1.50f || p.z>-.115f) continue;
                    float dx=(Mathf.Abs(p.x)-.030f)/.021f;
                    float dy=(p.y-1.6275f)/.011f;
                    float lid=Mathf.Exp(-dx*dx*dx*dx-dy*dy);
                    blink[i]=new Vector3(0,lid*(dy>0?-.009f:.004f),-.004f*lid);
                    float open=Mathf.SmoothStep(0,1,Mathf.Clamp01((1.558f-p.y)*185));
                    open*=Mathf.Clamp01((.053f-Mathf.Abs(p.x))*42);
                    jaw[i]=new Vector3(0,-open*.009f,open*.002f);
                }
                mesh.SetUVs(0,uv);
                mesh.AddBlendShapeFrame("Blink",100,blink,null,null);
                mesh.AddBlendShapeFrame("Jaw",100,jaw,null,null);
            }
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"Stage.mat");
            if(!material)
            {
                material=new Material(Shader.Find("Podwar/StageSkin"));
                AssetDatabase.CreateAsset(material,Folder+"Stage.mat");
            }
            var renderer=rig.AddComponent<SkinnedMeshRenderer>();
            renderer.sharedMesh=mesh;
            renderer.bones=joints;
            renderer.rootBone=joints[0];
            renderer.localBounds=new Bounds(Vector3.up*.92f,Vector3.one*2.6f);
            renderer.sharedMaterial=material;
            if(!PrefabUtility.SaveAsPrefabAsset(rig,Folder+"Stage"+name+".prefab")) throw new IOException("Cannot save rig");
            AssetDatabase.SaveAssets();
        }
        finally { UnityEngine.Object.DestroyImmediate(rig); }
    }
}

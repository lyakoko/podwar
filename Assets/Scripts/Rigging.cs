using System.Collections.Generic;
using UnityEngine;

public sealed partial class Club
{
    void InstallRig(Shader beam,float roof,int level)
    {
        var alloy=Paint(lit,"CED5DD");
        alloy.SetFloat("_Metallic",.58f);
        alloy.SetFloat("_Smoothness",.68f);
        var gunmetal=Paint(lit,"585961");
        gunmetal.SetFloat("_Metallic",.34f);
        var rubber=Paint(lit,"232229");
        var meshes=new Dictionary<string,Mesh>();
        void Module(string name,Vector3 p,Quaternion q,Vector3 scale,Material light)
        {
            void Layer(string suffix,Material m)
            {
                string key=name+suffix;
                if(!meshes.TryGetValue(key,out var shape))
                {
                    var model=Resources.Load<GameObject>("Rig/"+key);
                    shape=model.GetComponentInChildren<MeshFilter>().sharedMesh;
                    if(!shape.isReadable) throw new System.InvalidOperationException(key+" needs Read/Write enabled");
                    meshes[key]=shape;
                }
                Part(m,p,scale,shape,q);
            }
            Layer("Alloy",alloy);
            Layer("Steel",gunmetal);
            if(name!="Crown") Layer("Black",rubber);
            if(name!="Truss") Layer("Glow",light);
        }
        float top=Mathf.Min(roof-.47f,6.12f);
        var forward=Quaternion.Euler(0,180,0);
        for(int s=-1;s<=1;s+=2)
        {
            for(int j=0;j<2;j++)
            for(int i=0;i<3;i++)
                Module("Truss",new Vector3(s*(j==0?4.7f:5.86f),1.1f+i*(top-1.1f)/3,stage+(j==0?1.12f:3.26f)),
                    Quaternion.identity,new Vector3(1,(top-1.1f)/6,1),null);
            for(int i=0;i<6;i++)
            {
                float t=i/5f;
                Module("Array",new Vector3(s*4.05f,top-.47f-i*.363f,stage+.65f+t*t*.39f),
                    Quaternion.Euler(-t*30,180+s*9,0),Vector3.one,blue);
            }
            for(int j=0;j<2;j++)
                Box(gunmetal,s*(4.05f+(j-.5f)*.7f),top-.18f,stage+.65f,.025f,.43f,.025f);
            for(int i=0;i<3;i++)
            {
                var point=new Vector3(s*(1.55f+i*.91f),1.39f,stage+1.5f-i*.46f);
                Module("Head",point,Quaternion.Euler(18,180+s*(16-i*13),180),Vector3.one,i%2==0?blue:red);
                Lamp(point.x,point.y+.16f,point.z-.45f,theme.Accent(i%2==0?1:0),7,3);
            }
            for(int i=0;i<2;i++)
                Module("Array",new Vector3(s*(1.5f+i*1.25f),1.32f,stage+.14f),Quaternion.Euler(21,180+s*8,0),Vector3.one,red);
        }
        for(int j=0;j<2;j++)
        for(int i=-3;i<3;i++)
            Module("Truss",new Vector3(i*2,top,stage+(j==0?.7f:3.23f)),Quaternion.Euler(0,0,-90),Vector3.one,null);
        for(int i=-5;i<=5;i++)
        {
            float x=i*1.09f;
            Module("Head",new Vector3(x,top-.44f,stage+.7f),Quaternion.Euler(-22,180+i*4,0),Vector3.one,i%2==0?red:blue);
            Shaft(beam,x,top-.57f,stage+.39f,i%2==0);
        }
        Module("Crown",new Vector3(0,3.17f,stage+2.6f),forward,Vector3.one*(level%3==0?.91f:1.04f),red);
        Lamp(0,4.52f,stage+1.45f,theme.Accent(1),16,4);
        for(int i=-6;i<=6;i++)
        {
            float x=i*.89f;
            Box(rubber,x,.58f,stage-.274f,.875f,.97f,.06f);
            Box(gunmetal,x,.15f,stage-.32f,.85f,.038f,.04f);
            for(int j=0;j<8;j++) Box(gunmetal,x,.44f+j*.059f,stage-.315f,.71f,.018f,.031f);
            Box(i%2==0?red:blue,x,.92f,stage-.322f,.23f,.018f,.025f);
        }
    }
}

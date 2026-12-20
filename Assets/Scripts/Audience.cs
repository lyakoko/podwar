using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Club
{
    void Crowd(int level,Shader footprint)
    {
        var face=Resources.Load<GameObject>("People/Head").GetComponentInChildren<MeshFilter>().sharedMesh;
        Mesh Palm(string name)=>Resources.Load<GameObject>("People/"+name+"Palm").GetComponentInChildren<MeshFilter>().sharedMesh;
        var hands=new[]{Palm("Left"),Palm("Right")};
        var detailed=Resources.Load<GameObject>("People/Lead").GetComponentInChildren<MeshFilter>().sharedMesh;
        const int variants=48;
        var models=new Mesh[variants*2];
        for(int i=0;i<models.Length;i++)
        {
            models[i]=new Spectator(i%variants,i<variants?detailed:face,cube,hands,i<variants).Build();
            owned.Add(models[i]);
        }

        // Stagger the rows and keep the path from the door to the stage clear.
        var random=new System.Random(442+level);
        float Range(float min,float max) => Mathf.Lerp(min,max,(float)random.NextDouble());
        int columns=Mathf.FloorToInt((width-1.25f)/.77f);
        int count=132+level*24;
        var audience=Group("Партер");
        for(int i=0;i<count;i++)
        {
            int side=i%2==0?1:-1;
            int row=i/(columns*2);
            float x=side*(.73f+(i/2%columns)*.77f+.24f*(row%2)+Range(-.135f,.135f));
            float z=stage-1.54f-row*1.04f+Range(-.18f,.18f);
            var fan=new GameObject("Зритель");
            var tr=fan.transform;
            tr.SetParent(audience,false);
            tr.localPosition=new Vector3(x,0,z);
            float yaw=Mathf.Atan2(-x,stage-z+1.6f)*Mathf.Rad2Deg;
            tr.localRotation=Quaternion.Euler(0,yaw+Range(-24,24),0);
            float h=Range(.916f,1.077f);
            tr.localScale=new Vector3(Range(.89f,1.13f),h,h);
            int id=(i*17+row*7+level*5)%variants;
            var filter=fan.AddComponent<MeshFilter>();
            filter.sharedMesh=models[id];
            var renderer=fan.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=crowdMaterial;
            var low=new GameObject("Distance");
            low.transform.SetParent(tr,false);
            low.AddComponent<MeshFilter>().sharedMesh=models[id+variants];
            var far=low.AddComponent<MeshRenderer>();
            far.sharedMaterial=crowdMaterial;
            far.shadowCastingMode=ShadowCastingMode.Off;
            far.lightProbeUsage=LightProbeUsage.Off;
            far.reflectionProbeUsage=ReflectionProbeUsage.Off;
            var lod=fan.AddComponent<LODGroup>();
            lod.SetLODs(new[]{new LOD(.32f,new Renderer[]{renderer}),new LOD(.008f,new Renderer[]{far})});
            lod.RecalculateBounds();
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        ContactShadows(audience,footprint);
    }

    void ContactShadows(Transform audience,Shader shader)
    {
        int count=audience.childCount+1;
        var points=new Vector3[count*4];
        var uv=new Vector2[count*4];
        var indices=new int[count*6];
        int[] quad={0,1,2,2,1,3};
        for(int i=0;i<count;i++)
        {
            var origin=i==0?stageRig.Root.localPosition:audience.GetChild(i-1).localPosition;
            for(int j=0;j<4;j++)
            {
                var corner=new Vector2((j&1)*2-1,(j&2)-1);
                uv[i*4+j]=corner;
                points[i*4+j]=origin+new Vector3(corner.x*.53f,.007f,corner.y*.48f);
            }
            for(int j=0;j<6;j++) indices[i*6+j]=i*4+quad[j];
        }
        var mesh=new Mesh {name="Contact shadows",vertices=points,uv=uv,triangles=indices};
        var mat=new Material(shader);
        owned.Add(mesh);
        owned.Add(mat);
        var obj=Group("Contact shadows").gameObject;
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var draw=obj.AddComponent<MeshRenderer>();
        draw.sharedMaterial=mat;
        draw.shadowCastingMode=ShadowCastingMode.Off;
    }
}

// Each style is built once. All wearers share its vertex colours and geometry.
internal sealed class Spectator
{
    readonly List<Vector3> vertices=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> indices=new List<int>();
    readonly Mesh face,cube;
    readonly int style,pose,hair;
    readonly System.Random random;
    readonly Color32 skin,top,pants,locks,trim;
    static readonly Color32 Ink=Tint(0x17171E), Milk=Tint(0xE2DFD1), Chrome=Tint(0xA7ADC2);
    static readonly int[] Fabrics={0x1C1C25,0x443957,0xD5CFC6,0x32353C,0x771C32,0x222836,
        0x4C5844,0x10141D,0x224688,0x983044,0xBAB9AE,0x312F33};
    static readonly int[] Jeans={0x2F3644,0x16161A,0x414B65,0x53504B,0x202126,0x617897};
    static readonly int[] Hairstyles={0x241815,0x141318,0x381F17,0xAB764C,0xD6B38B,0x662432};
    static readonly int[] SkinTones={0xD7A487,0xAF7151,0xE9BC9B,0x955B45,0xE0B095};
    static Color32 Tint(int rgb) => new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    float Range(float lo,float hi) => Mathf.Lerp(lo,hi,(float)random.NextDouble());
    Color32 Pick(int[] palette) => Tint(palette[random.Next(palette.Length)]);

    readonly Mesh[] hands;
    readonly bool near;
    public Spectator(int id,Mesh face,Mesh cube,Mesh[] hands,bool near)
    {
        this.hands=hands;
        this.near=near;
        this.face=face;
        this.cube=cube;
        style=id%6;
        pose=id/6%6;
        hair=(id*5+id/6*3)%7;
        random=new System.Random(812+id*127);
        skin=Pick(SkinTones);
        top=Tint(Fabrics[(id*7+pose*5)%Fabrics.Length]);
        pants=Pick(Jeans);
        locks=Pick(Hairstyles);
        trim=top.r>150?Ink:Milk;
    }

    void Part(Mesh mesh,Vector3 position,Vector3 size,Quaternion rotation,Color32 tint)
    {
        int start=vertices.Count;
        var mat=Matrix4x4.TRS(position,rotation,size);
        foreach(var point in mesh.vertices)
        {
            vertices.Add(mat.MultiplyPoint3x4(point));
            colors.Add(tint);
        }
        foreach(int index in mesh.triangles) indices.Add(start+index);
    }

    void Box(Color32 tint,Vector3 pos,Vector3 size,float roll=0)
        => Part(cube,pos,size,Quaternion.Euler(0,0,roll),tint);

    // Generalised elliptical tube along a chain of points. Radius is stored in w.
    void Tube(Color32 tint,float depth,int sides,params Vector4[] rings)
    {
        int start=vertices.Count;
        Vector3 axis=Vector3.right;
        for(int k=0;k<rings.Length;k++)
        {
            Vector3 center=rings[k];
            Vector3 tangent=((Vector3)rings[Mathf.Min(k+1,rings.Length-1)]-
                (Vector3)rings[Mathf.Max(k-1,0)]).normalized;
            if(Mathf.Abs(Vector3.Dot(axis,tangent))>.97f) axis=Vector3.up;
            Vector3 cross=Vector3.Cross(tangent,axis).normalized;
            axis=Vector3.Cross(cross,tangent);
            for(int i=0;i<sides;i++)
            {
                float a=i*2*Mathf.PI/sides;
                vertices.Add(center+rings[k].w*(axis*Mathf.Cos(a)+depth*cross*Mathf.Sin(a)));
                colors.Add(tint);
                if(k==0) continue;
                int u=start+(k-1)*sides+i,v=start+(k-1)*sides+(i+1)%sides;
                indices.Add(u); indices.Add(v); indices.Add(u+sides);
                indices.Add(v); indices.Add(v+sides); indices.Add(u+sides);
            }
        }
        int last=start+(rings.Length-1)*sides;
        for(int k=1;k<sides-1;k++)
        {
            indices.Add(start); indices.Add(start+k+1); indices.Add(start+k);
            indices.Add(last); indices.Add(last+k); indices.Add(last+k+1);
        }
    }

    static Vector4 Ring(float x,float y,float z,float r) => new Vector4(x,y,z,r);
    static Vector4 At(Vector3 p,float r) => Ring(p.x,p.y,p.z,r);

    void Oval(Color32 tint,Vector3 c,float width,float height,float depth,int sides=10)
    {
        float r=width*.5f;
        Tube(tint,depth/width,sides,At(c-Vector3.up*(height*.49f),r*.17f),
            At(c-Vector3.up*(height*.33f),r*.75f),At(c,r),
            At(c+Vector3.up*(height*.33f),r*.75f),At(c+Vector3.up*(height*.49f),r*.17f));
    }

    // Each garment is cut from a stack of interpolated sections. Creases gather
    // at cuffs and hems. Reduce tessellation on distant instances.
    void Cloth(Color32 dye,float depth,int around,params Vector4[] profile)
    {
        int begin=vertices.Count;
        int steps=near?5:2;
        int n=near?around:12;
        var rows=new Vector4[(profile.Length-1)*steps+1];
        for(int i=0;i<rows.Length;i++){
            int k=Mathf.Min(i/steps,profile.Length-2);
            float t=(float)i/steps-k;
            var a=profile[Mathf.Max(k-1,0)];
            var b=profile[k];
            var c=profile[k+1];
            var d=profile[Mathf.Min(k+2,profile.Length-1)];
            rows[i]=.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(3*b-a-3*c+d)*t*t*t);
        }
        Tube(dye,depth,n,rows);
        for(int i=0;i<rows.Length;i++)
        for(int j=0;j<n;j++)
        {
            int k=begin+i*n+j;
            float t=i/(rows.Length-1f),a=j*6.283185f/n;
            float longFold=Mathf.Sin(9*a+2*t+style)+.55f*Mathf.Sin(14*a-4*t);
            float gather=Mathf.Sin(37*t+2*Mathf.Sin(4*a)+style)*Mathf.Pow(1-t,2);
            float fold=.032f*longFold+.065f*gather;
            var radial=vertices[k]-(Vector3)rows[i];
            vertices[k]+=radial*fold+Vector3.up*(.004f*Mathf.Sin(5*a+3*t));
            bool stripe=style==1 && depth==.685f && ((i>=4 && i<=5) || (i>=7 && i<=8));
            colors[k]=Shade(stripe?trim:dye,.96f+3.5f*fold-.18f*Mathf.Pow(1-t,7));
        }
    }

    static Color32 Shade(Color32 tint,float factor)
    {
        var c=(Color)tint;
        return new Color(c.r*factor,c.g*factor,c.b*factor,1);
    }

    void TailorHead(int first,Vector3 center)
    {
        float jaw=Range(-.16f,.12f),cheek=Range(-.065f,.08f),nose=Range(-.006f,.009f);
        float chin=Range(-.007f,.007f);
        for(int i=first;i<vertices.Count;i++)
        {
            var p=vertices[i]-center;
            float x=Mathf.Abs(p.x), y=p.y;
            float Patch(float u,float v,float w,float h){
                float a=(x-u)/w,b=(y-v)/h;
                return Mathf.Exp(-a*a-b*b)*Mathf.Clamp01((p.z-.03f)*24);
            }
            float lower=Mathf.Clamp01((-y-.028f)*17);
            p.x*=1+jaw*lower+cheek*Patch(.056f,-.028f,.03f,.025f);
            p.y+=chin*lower;
            p.z+=nose*Patch(0,-.038f,.017f,.022f);
            float eye=Patch(.033f,.003f,.025f,.012f);
            var col=Shade(skin,.98f-.38f*eye-.24f*Patch(.007f,-.046f,.008f,.005f)-.15f*lower);
            Color c=Color.Lerp(col,Tint(0xB06458),.25f*Patch(.05f,-.03f,.023f,.019f));
            colors[i]=Color.Lerp(c,Tint(0x873F40),.72f*Patch(0,-.072f,.025f,.009f));
            vertices[i]=center+p;
        }
    }

    void Haircut()
    {
        int strands=near?265:62;
        float length=hair==1?.439f:hair==2?.293f:hair==5?.112f:.19f;
        for(int i=0;i<strands;i++)
        {
            float a=i*2.399963f;
            float x=Mathf.Sin(a),z=Mathf.Cos(a);
            float drop=Mathf.Lerp(length,.079f,Mathf.SmoothStep(0,1,(z-.4f)*2.65f));
            float end=1.744f-drop*Range(.83f,1.18f);
            float reach=(hair==5?.116f:.098f)+Range(-.007f,.009f);
            float shift=Range(-.011f,.011f)+.014f*Mathf.Sin(3*a);
            float w=i<72?.0054f:Range(.001f,.0037f);
            float curl=hair==6?.015f:hair==1?.009f:.005f;
            var rings=new Vector4[near?11:6];
            for(int j=0;j<rings.Length;j++){
                float t=j/(rings.Length-1f);
                float outwards=Mathf.Sin(Mathf.Min(1,t*1.95f)*1.57f);
                float sweep=shift*t+curl*Mathf.Sin(14*t+4*a)*t;
                float y=1.776f-.077f*(1-Mathf.Cos(Mathf.Min(1,2*t)*1.57f))+Mathf.Min(0,1-2*t)*(1.699f-end);
                rings[j]=Ring(x*(reach*outwards+.013f*t*t)+sweep*z,y+.008f*Mathf.Sin(t*5+a*3),
                    .02f+z*(.113f*outwards+.01f*t*t)-sweep*x-Mathf.Max(0,1.58f-y)*.49f,
                    w*(.08f+.9f*Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.58f)));
            }
            int first=vertices.Count;
            var strand=Shade(locks,Range(.62f,1.2f));
            Tube(strand,.45f,near?4:3,rings);
            for(int k=first;k<vertices.Count;k++){
                float h=vertices[k].y;
                colors[k]=Shade(strand,.71f+.33f*Mathf.Sin(Mathf.Clamp01((1.78f-h)*6)*2.65f));
            }
        }
    }

    void Legs()
    {
        Tube(pants,.688f,14,Ring(0,.728f,0,.165f),Ring(0,.817f,0,.187f),
            Ring(0,.935f,0,.171f),Ring(0,1.01f,0,.161f));
        for(int s=-1;s<=1;s+=2)
        {
            float x=s*Range(.112f,.168f);
            float z=Range(-.084f,.09f);
            float w=style==3?.082f:.105f;
            Cloth(pants,1.09f,22,Ring(x,.073f,z,w),Ring(x,.135f,z,w+.007f),Ring(x,.165f,z,w-.012f),
                Ring(x,.21f,z,w),Ring(x,.44f,z*.6f+.035f,w-.009f),Ring(x,.495f,z*.55f+.04f,w),
                Ring(s*.097f,.76f,.005f,.099f),Ring(s*.075f,.9f,0,.084f));
            Tube(Ink,1.79f,10,Ring(x,.015f,z+.061f,.081f),Ring(x,.069f,z+.061f,.078f),
                Ring(x,.098f,z+.046f,.075f),Ring(x,.14f,z,.062f));
            Tube(style==0?Ink:Milk,1.8f,10,Ring(x,.001f,z+.06f,.082f),Ring(x,.035f,z+.06f,.083f));
            for(int lace=0;lace<3;lace++)
                Box(trim,new Vector3(x,.097f+lace*.01f,z+.166f-lace*.022f),new Vector3(.086f,.008f,.016f));
            if(style==0 || style==4)
            {
                Box(pants,new Vector3(x+s*.092f,.646f,z*.4f),new Vector3(.067f,.175f,.17f));
                Box(Ink,new Vector3(x+s*.11f,.703f,z*.4f),new Vector3(.056f,.032f,.181f));
            }
        }
    }

    void Shirt()
    {
        float hem=style==3?.934f:style==2?.736f:.828f;
        float w=style==3?.202f:.237f;
        Cloth(top,.685f,36,Ring(0,hem,0,w),Ring(0,hem+.04f,0,w+.006f),
            Ring(0,hem+.083f,.005f,w-.003f),Ring(0,1.126f,0,w-.017f),
            Ring(0,1.29f,.009f,.207f),Ring(0,1.389f,0,.233f),
            Ring(0,1.442f,0,.202f),Ring(0,1.493f,.006f,.095f));
        Tube(Shade(top,.66f),.96f,24,Ring(0,1.479f,.006f,.095f),Ring(0,1.5f,.006f,.083f));
        if(style==2 || style==3 || style==1){
            var necklace=new Vector4[33];
            for(int i=0;i<33;i++){
                float a=i*Mathf.PI/16;
                necklace[i]=Ring(.121f*Mathf.Sin(a),1.475f-.134f*Mathf.Pow(Mathf.Max(0,Mathf.Cos(a)),3),.012f+.17f*Mathf.Cos(a),.0025f);
            }
            Tube(Chrome,1,6,necklace);
            Box(Chrome,new Vector3(0,1.326f,.182f),new Vector3(.012f,.026f,.004f));
        }
        Tube(skin,.94f,12,Ring(0,1.422f,0,.074f),Ring(0,1.55f,.015f,.063f),Ring(0,1.611f,.025f,.074f));
        if(style==0 || style==4)
        {
            Cloth(top,.71f,26,Ring(0,1.178f,-.161f,.063f),Ring(0,1.284f,-.144f,.166f),
                Ring(0,1.411f,-.12f,.189f),Ring(0,1.501f,-.066f,.153f),Ring(0,1.531f,-.044f,.122f));
            Tube(top,1,14,Ring(0,1.422f,.002f,.121f),Ring(0,1.507f,.002f,.109f));
            for(int s=-1;s<=1;s+=2)
                Tube(Chrome,1,5,Ring(.066f*s,1.491f,.093f,.005f),Ring(.073f*s,1.34f,.153f,.005f),
                    Ring(.055f*s,1.2f,.15f,.005f));
        }
        if(style==1)
        {
            // Athletic back print and piping.
            const string print="1110111"+"1010001"+"1010010"+"1010010"+"1010100"+"1110100";
            for(int k=0;k<print.Length;k++)
                if(print[k]=='1') Box(trim,new Vector3(.099f-k%7*.033f,1.35f-.032f*(k/7),-.159f),
                    new Vector3(.034f,.033f,.006f));
        }
        if(style==2 || style==3)
        {
            Tube(Ink,.21f,8,Ring(-.18f,1.46f,-.07f,.029f),Ring(-.105f,1.38f,-.145f,.029f),
                Ring(.068f,1.191f,-.15f,.029f),Ring(.172f,1.063f,-.092f,.029f));
            Box(Ink,new Vector3(.052f,1.144f,-.159f),new Vector3(.202f,.155f,.078f),-22);
            Box(Chrome,new Vector3(.049f,1.173f,-.201f),new Vector3(.161f,.006f,.008f),-22);
        }
        if(style==5)
        {
            for(int k=0;k<4;k++)
            {
                float y=.87f+k*.139f;
                Cloth(top,.74f,26,Ring(0,y,0,.221f),Ring(0,y+.045f,0,.244f),
                    Ring(0,y+.113f,0,.24f),Ring(0,y+.139f,0,.222f));
            }
            Tube(Ink,.95f,14,Ring(0,1.422f,0,.138f),Ring(0,1.543f,0,.127f));
        }
        if(style==0 || style==5 || style==4)
        {
            float front=style==5?.185f:.158f;
            Box(Ink,new Vector3(0,1.158f,front),new Vector3(.013f,.594f,.007f));
            if(near){
                for(int k=0;k<36;k++) Box(Chrome,new Vector3(0,1.02f+k*.009f,front+.004f),new Vector3(.009f,.003f,.002f));
                Box(Chrome,new Vector3(0,1.32f,front+.008f),new Vector3(.008f,.034f,.003f));
                for(int side=-1;side<=1;side+=2)
                    Tube(Shade(top,1.65f),1,6,Ring(.042f*side,1.01f,front,.004f),Ring(.156f*side,1.14f,front*.74f,.004f));
            }
            if(style==4)
            {
                for(int s=-1;s<=1;s+=2)
                    Box(trim,new Vector3(.078f*s,1.102f,-.161f),new Vector3(.028f,.176f,.006f),s*44);
            }
        }
    }

    void Head()
    {
        int start=vertices.Count;
        var center=new Vector3(0,1.637f,.032f);
        Quaternion rotation=Quaternion.Euler(-6,Range(-17,17),Range(-5,5));
        var orientation=face.bounds.center.z<0?Quaternion.Euler(0,180,0):Quaternion.identity;
        Part(face,center,new Vector3(Range(.93f,1.05f),1,1),orientation,skin);
        TailorHead(start,center);
        for(int s=-1;s<=1;s+=2)
        {
            Oval(Tint(0xAC9486),center+new Vector3(.033f*s,0,.076f),.034f,.025f,.03f);
            Oval(Tint(0x382824),center+new Vector3(.033f*s,.001f,.091f),.013f,.013f,.003f);
            Oval(Ink,center+new Vector3(.033f*s,.001f,.092f),.007f,.007f,.002f);
            if(near) Tube(Shade(locks,.42f),1,5,At(center+new Vector3(.02f*s,0,.088f),.0008f),
                At(center+new Vector3(.034f*s,.005f,.093f),.0011f),At(center+new Vector3(.047f*s,.002f,.086f),.0006f));
            Oval(Milk,center+new Vector3(.033f*s-.002f,.003f,.093f),.003f,.002f,.002f,6);
            Tube(locks,1,6,At(center+new Vector3(.015f*s,.017f,.097f),.002f),At(center+new Vector3(.034f*s,.021f,.095f),.004f),
                At(center+new Vector3(.055f*s,.018f,.086f),.001f));
            if((style==3 && pose%2==0) || (style==0 && pose==4))
            {
                Oval(Ink,center+new Vector3(s*.039f,.001f,.104f),.081f,.041f,.016f);
                Oval(Tint(0x453850),center+new Vector3(s*.039f,.001f,.111f),.067f,.032f,.009f);
                Box(Ink,center+new Vector3(0,.007f,.104f),new Vector3(.023f,.006f,.009f));
                Box(Ink,center+new Vector3(s*.074f,.004f,.055f),new Vector3(.009f,.01f,.103f));
                Oval(Chrome,center+new Vector3(s*.084f,-.044f,.004f),.008f,.029f,.008f);
            }
        }
        Oval(Tint(0x814F44),center+new Vector3(0,-.074f,.107f),.043f,.009f,.006f);
        Tube(locks,1.11f,14,Ring(0,1.566f,-.018f,.066f),Ring(0,1.641f,-.008f,.093f),
            Ring(0,1.693f,.026f,.097f),Ring(0,1.753f,.025f,.074f),Ring(0,1.777f,.02f,.025f));
        if(hair==0 || hair==3)
        {
            var hat=hair==0?Ink:trim;
            Tube(hat,1.12f,14,Ring(0,1.659f,.024f,.103f),Ring(0,1.687f,.024f,.11f),
                Ring(0,1.742f,.025f,.104f),Ring(0,1.783f,.025f,.077f),Ring(0,1.798f,.026f,.034f));
            if(hair==0)
            {
                Tube(hat,1,14,Ring(0,1.679f,.136f,.09f),Ring(0,1.692f,.136f,.09f));
                Box(Chrome,new Vector3(0,1.682f,-.096f),new Vector3(.048f,.014f,.01f));
            }
            else Tube(hat,1.14f,16,Ring(0,1.649f,.02f,.112f),Ring(0,1.705f,.02f,.113f));
        }
        else
        {
            Haircut();
        }
        for(int i=start;i<vertices.Count;i++) vertices[i]=center+rotation*(vertices[i]-center);
    }

    void Arm(int side)
    {
        bool phone=pose==2 && side==1;
        bool raised=phone || pose==4 || (pose==1 && side==-1) || (pose==3 && side==1);
        bool shortSleeves=style==1 || style==2 || style==3;
        Vector3 shoulder=new Vector3(.201f*side,1.379f,0);
        Vector3 elbow=raised?new Vector3(.323f*side,1.596f,.158f):
            new Vector3(.273f*side,1.104f,.047f);
        Vector3 wrist=raised?new Vector3(side*(phone?.178f:.276f),1.868f,phone?.252f:.225f):
            new Vector3(.21f*side,.923f,pose==5?.236f:.128f);
        Oval(top,shoulder,.151f,.15f,.161f,16);
        Oval(shortSleeves?skin:top,elbow,.114f,.127f,.119f,16);
        var axis=(wrist-elbow).normalized;
        Cloth(top,1,22,At(shoulder-(elbow-shoulder)*.13f,.051f),At(shoulder,.083f),
            At(Vector3.Lerp(shoulder,elbow,.43f),.089f),At(elbow,.074f));
        var sleeve=shortSleeves?skin:top;
        if(shortSleeves) Tube(skin,.91f,16,At(elbow-axis*.046f,.054f),At(elbow,.059f),At(Vector3.Lerp(elbow,wrist,.3f),.052f),At(Vector3.Lerp(elbow,wrist,.76f),.035f),At(wrist,.03f));
        else Cloth(sleeve,1,18,At(elbow-axis*.046f,.059f),At(elbow,.067f),
            At(Vector3.Lerp(elbow,wrist,.3f),shortSleeves?.052f:.079f),
            At(Vector3.Lerp(elbow,wrist,.85f),shortSleeves?.034f:.064f),At(wrist,shortSleeves?.029f:.054f));
        if(style==1 || style==4)
            Tube(trim,1,20,At(Vector3.Lerp(shoulder,elbow,.68f),.094f),
                At(Vector3.Lerp(shoulder,elbow,.78f),.092f));
        if(!shortSleeves)
            Tube(Shade(top,.73f),1,16,At(wrist-axis*.046f,.059f),At(wrist-axis*.004f,.048f),At(wrist,.043f));
        if(pose%2==0)
            Tube(Chrome,1,14,At(wrist+axis*.006f,.04f),At(wrist+axis*.016f,.04f));
        // Cover the wrist opening throughout the palm rotation.
        Tube(skin,.88f,16,At(wrist-axis*.038f,.032f),At(wrist,.034f),At(wrist+axis*.029f,.034f),At(wrist+axis*.046f,.024f));
        if(near && !phone && (!raised || pose==4))
        {
            var q=Quaternion.FromToRotation(Vector3.up,axis)*Quaternion.Euler(0,side*(raised?14:72),0);
            Part(hands[side<0?0:1],wrist-axis*.003f,Vector3.one,q,skin);
            return;
        }
        var palm=wrist+axis*.072f;
        Tube(skin,.69f,8,At(wrist-axis*.016f,.034f),At(wrist+axis*.047f,.047f),At(palm,.044f));
        for(int k=0;k<4;k++)
        {
            Vector3 finger=palm+new Vector3((k-1.5f)*.018f,0,0);
            bool straight=raised && !phone && (pose==4 || k==0 || k==3);
            float extension=(k==3?.059f:k==1?.081f:.073f)*(straight?1:.74f);
            var curve=(phone?Vector3.right*-side:Vector3.forward)*(straight?.006f:.029f);
            var knuckle=finger+axis*extension*.45f+curve*.19f;
            var tip=finger+axis*extension+curve+Vector3.right*(k-1.5f)*(straight?.012f:.002f);
            Tube(skin,1,7,At(finger-axis*.012f,.011f),At(knuckle,.0098f),At(Vector3.Lerp(knuckle,tip,.6f),.0085f),At(tip,.0076f),At(tip+axis*.006f,.003f));
        }
        Tube(skin,1,5,At(palm-axis*.033f,.017f),At(palm+new Vector3(-.052f*side,0,.032f),.012f));
        if(phone)
        {
            Vector3 pos=palm+new Vector3(0,.036f,.025f);
            Box(Ink,pos,new Vector3(.09f,.171f,.019f));
            Box(Tint(0x464552),pos+new Vector3(-.022f,.055f,.011f),new Vector3(.036f,.043f,.005f));
            for(int lens=0;lens<2;lens++)
                Oval(Ink,pos+new Vector3(-.022f,.045f+.019f*lens,.016f),.016f,.016f,.004f);
            Box(new Color32(143,123,246,0),pos-Vector3.forward*.011f,new Vector3(.077f,.15f,.003f));
            Box(new Color32(253,243,235,0),pos+new Vector3(0,-.055f,-.015f),new Vector3(.016f,.016f,.003f));
        }
    }

    public Mesh Build()
    {
        Legs();
        Shirt();
        int head=vertices.Count;
        Head();
        int left=vertices.Count;
        Arm(-1);
        int right=vertices.Count;
        Arm(1);
        var joints=new List<Vector2>(vertices.Count);
        for(int i=0;i<vertices.Count;i++){
            Vector3 p=vertices[i];
            float side=i<left?0:i<right?-1:1;
            float amount=side==0?0:Mathf.Clamp01((Vector3.Distance(p,new Vector3(side*.201f,1.379f,0))-.04f)*5);
            joints.Add(new Vector2(side*amount,i>=head && i<left?1:0));
        }
        var mesh=new Mesh{name="Зритель "+style+" / "+pose};
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetUVs(0,joints);
        mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        mesh.bounds=new Bounds(Vector3.up*1.1f,new Vector3(1.5f,2.4f,1.4f));
        mesh.UploadMeshData(true);
        return mesh;
    }
}

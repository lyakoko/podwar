using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class Club
{
    Transform performer, shoulders, head, gesture, microphone, glasses;
    Light keyLight;
    Mesh torsoMesh, detail;
    bool mad, preview;
    float turn;
    Material skinTone, jacket, shirt, metal, boots, blonde, accent;
    bool PortraitLoaded { get; set; }
    public bool Shades => glasses.gameObject.activeSelf;

    Mesh HeadMesh(bool high)
    {
        var asset=Resources.Load<GameObject>(high?"People/Lead":"People/Head");
        var mesh=Object.Instantiate(asset.GetComponentInChildren<MeshFilter>().sharedMesh);
        owned.Add(mesh);
        var points=mesh.vertices;
        var uv=new Vector2[points.Length];
        // The pitch and roll of the fifth portrait are baked into the UV coordinates.
        bool reverse=mesh.bounds.center.z<0;
        for(int i=0;i<points.Length;i++)
        {
            Vector3 p=points[i];
            if(reverse){ p.z=-p.z; p.x=-p.x; }
            if(high && mad)
            {
                p.x*=1+.15f*Mathf.Clamp01(-p.y*12);
                p.y*=.95f;
                p.z-=.006f*Mathf.Clamp01((p.z-.085f)*30);
            }
            points[i]=p;
            uv[i]=PortraitUV(p);
            if(p.z<-.01f) uv[i]=new Vector2(.44f,.701f);
        }
        mesh.vertices=points;
        mesh.uv=uv;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Vector2 PortraitUV(Vector3 p)
    {
        float x=-p.x*1.36f;
        float y=-p.y*1.18f;
        float nose=Mathf.Exp(-Mathf.Pow((p.y+.039f)/.023f,2));
        float lips=Mathf.SmoothStep(0,1,(-p.y-.04f)/.03f);
        float u=.594f+.918f*x+.396f*y-.013f*nose-.012f*lips;
        float v=.323f-(.396f-.115f*lips)*x+.918f*y+.004f*lips;
        return new Vector2(u/1.28f,1-v/1.28f);
    }

    void Eyelid(int side,Material mat)
    {
        var eye=Object.Instantiate(sphere);
        owned.Add(eye);
        Vector3[] points=eye.vertices;
        Vector2[] uv=new Vector2[points.Length];
        for(int i=0;i<points.Length;i++)
        {
            points[i]=Vector3.Scale(points[i],new Vector3(.041f,.029f,.034f))
                +new Vector3(side*.033f,.001f,.076f);
            uv[i]=PortraitUV(points[i]);
        }
        eye.vertices=points;
        eye.uv=uv;
        eye.RecalculateBounds();
        Part(mat,Vector3.zero,Vector3.one,eye,Quaternion.identity);
    }

    // Cross sections are height, half-width, half-depth and forward displacement.
    Mesh Loft(int sides,params Vector4[] rings)
    {
        var vertices=new List<Vector3>();
        var triangles=new List<int>();
        for(int i=0;i<rings.Length;i++)
        {
            var r=rings[i];
            for(int j=0;j<sides;j++)
            {
                float a=j*Mathf.PI*2/sides;
                vertices.Add(new Vector3(r.y*Mathf.Sin(a),r.x,r.w+r.z*Mathf.Cos(a)));
                if(i==0) continue;
                int a0=(i-1)*sides+j, a1=(i-1)*sides+(j+1)%sides;
                triangles.AddRange(new[]{a0,a1,a0+sides,a1,a1+sides,a0+sides});
            }
        }
        int last=(rings.Length-1)*sides;
        for(int j=1;j<sides-1;j++)
            triangles.AddRange(new[]{0,j+1,j,last,last+j,last+j+1});
        var mesh=new Mesh();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();
        owned.Add(mesh);
        return mesh;
    }

    Transform Pivot(Transform parent,string name,Vector3 position)
    {
        var pivot=Group(name);
        pivot.SetParent(parent,false);
        pivot.localPosition=position;
        return pivot;
    }

    void Round(Material mat,Vector3 p,float w,float h,float d,float roll=0)
    {
        Part(mat,p,new Vector3(w,h,d),detail,Quaternion.Euler(0,0,roll));
    }

    void Link(Material mat,Vector3 from,Vector3 to,float diameter)
    {
        Vector3 delta=to-from;
        Part(mat,(from+to)*.5f,new Vector3(diameter,delta.magnitude*.5f,diameter),
            cylinder,Quaternion.FromToRotation(Vector3.up,delta));
    }

    void CreateArtist(bool featured)
    {
        mad=featured;
        torsoMesh=Loft(16,new Vector4(0,.204f,.144f,0),new Vector4(.04f,.217f,.15f,0),
            new Vector4(.1f,.209f,.142f,.002f),new Vector4(.18f,.222f,.151f,0),
            new Vector4(.33f,.203f,.133f,0),new Vector4(.49f,.23f,.147f,.012f),
            new Vector4(.568f,.245f,.134f,0),new Vector4(.623f,.211f,.107f,0),
            new Vector4(.676f,.091f,.081f,0));
        detail=Loft(12,new Vector4(-.5f,.03f,.03f,0),new Vector4(-.35f,.36f,.36f,0),
            new Vector4(0,.5f,.5f,0),new Vector4(.35f,.36f,.36f,0),new Vector4(.5f,.03f,.03f,0));
        performer=Pivot(root,mad?"madk1d":"Ведущий",new Vector3(0,1.1f,stage+.32f));
        performer.localRotation=Quaternion.Euler(0,180,0);
        shoulders=Pivot(performer,"Торс",new Vector3(0,.87f,0));
        head=Pivot(shoulders,"Голова",new Vector3(0,.824f,.026f));
        gesture=Pivot(shoulders,"Жест",new Vector3(-.232f,.55f,0));
        microphone=Pivot(shoulders,"Микрофон",new Vector3(.232f,.55f,0));
        glasses=Pivot(head,"Очки",Vector3.zero);
        skinTone=Paint(lit,mad?"E9B299":"A5674D");
        shirt=Paint(lit,"F7F1E9");
        metal=Paint(lit,"D4D3D7");
        metal.SetFloat("_Metallic",.46f);
        metal.SetFloat("_Smoothness",.84f);
        jacket=Paint(lit,mad?"24222B":"87203B");
        jacket.SetFloat("_Smoothness",.53f);
        boots=Paint(lit,"1E1A20");
        blonde=Paint(lit,mad?"EEDCB9":"201D24");
        accent=Paint(lit,mad?"DC627B":"302B32");
        Legs();
        Costume();
        Portrait();
        Arms();
        keyLight=Lamp(0,3.8f,stage-1.6f,new Color(1,.86f,.75f),4,4);
    }

    void Legs()
    {
        var denim=Paint(lit,"2B2C37");
        var leg=Loft(14,new Vector4(.11f,.087f,.09f,0),new Vector4(.19f,.104f,.104f,0),
            new Vector4(.21f,.09f,.09f,0),new Vector4(.245f,.098f,.088f,.01f),
            new Vector4(.38f,.085f,.088f,.02f),new Vector4(.47f,.094f,.107f,.035f),
            new Vector4(.5f,.088f,.092f,.021f),new Vector4(.54f,.096f,.104f,.023f),
            new Vector4(.76f,.113f,.13f,0),new Vector4(.93f,.11f,.138f,0));
        var shoe=Loft(14,new Vector4(.022f,.071f,.156f,.068f),new Vector4(.075f,.072f,.154f,.068f),
            new Vector4(.095f,.07f,.145f,.065f),new Vector4(.155f,.068f,.088f,.002f),
            new Vector4(.21f,.069f,.08f,0));
        for(int side=-1;side<=1;side+=2)
        {
            var foot=new Vector3(.179f*side,0,.052f*side);
            Part(denim,foot,Vector3.one,leg,Quaternion.Euler(3*side,0,5*side));
            Part(boots,foot,Vector3.one,shoe,Quaternion.identity);
            Part(black,foot+new Vector3(0,.023f,.069f),new Vector3(.152f,.022f,.325f),cylinder,Quaternion.identity);
            for(int j=0;j<4;j++)
                Link(steel,foot+new Vector3(-.04f,.105f+j*.013f,.135f-j*.014f),
                    foot+new Vector3(.04f,.105f+j*.013f,.135f-j*.014f),.006f);
            Box(black,.183f*side,.662f,.012f,.081f,.18f,.184f);
            Box(denim,.187f*side,.73f,.012f,.09f,.055f,.19f);
        }
        Round(denim,new Vector3(0,.88f,0),.43f,.27f,.3f);
        Merge(performer);
    }

    void Costume()
    {
        Part(jacket,Vector3.zero,Vector3.one,torsoMesh,Quaternion.identity);
        Link(skinTone,new Vector3(0,.622f,0),new Vector3(0,.791f,.015f),.112f);
        if(mad)
        {
            var panel=Loft(18,new Vector4(-.065f,.099f,.017f,.149f),
                new Vector4(.01f,.105f,.023f,.155f),new Vector4(.26f,.091f,.024f,.15f),
                new Vector4(.48f,.093f,.021f,.164f),new Vector4(.61f,.101f,.027f,.137f),
                new Vector4(.654f,.066f,.024f,.073f));
            Part(shirt,Vector3.zero,Vector3.one,panel,Quaternion.identity);
            for(int s=-1;s<=1;s+=2)
            {
                Part(shirt,new Vector3(.055f*s,.608f,.155f),new Vector3(.058f,.109f,.018f),
                    cube,Quaternion.Euler(0,0,-27*s));
                Link(steel,new Vector3(.1f*s,.005f,.162f),new Vector3(.094f*s,.558f,.164f),.005f);
                for(int k=0;k<5;k++) Round(metal,new Vector3(.14f*s,.098f+.104f*k,.129f),.015f,.015f,.011f);
            }
            var tie=Loft(8,new Vector4(.038f,.003f,.006f,0),new Vector4(.076f,.041f,.008f,0),
                new Vector4(.35f,.029f,.008f,0),new Vector4(.536f,.017f,.011f,0),
                new Vector4(.562f,.038f,.016f,0),new Vector4(.594f,.032f,.012f,0));
            Part(accent,new Vector3(.032f,0,.194f),Vector3.one,tie,Quaternion.Euler(0,0,3));
            for(int i=0;i<14;i++)
            {
                float y=.095f+i*.031f, x=.032f-y*.052f, w=.036f-y*.037f;
                Link(shirt,new Vector3(x-w,y,.202f),new Vector3(x+w,y+.02f,.202f),.0025f);
            }
        }
        else
        {
            Round(jacket,new Vector3(0,.606f,-.078f),.4f,.22f,.26f);
            for(int i=0;i<24;i++)
            {
                float a=i*Mathf.PI/23;
                Round(metal,new Vector3(.125f*Mathf.Cos(a),.602f-.21f*Mathf.Sin(a),.148f+.023f*Mathf.Sin(a)),.021f,.031f,.013f);
            }
        }
        Merge(shoulders);
    }

    void Portrait()
    {
        Material face=skinTone;
        string path=Path.Combine(Application.persistentDataPath,"madk1d-portrait.jpg");
        if(mad && File.Exists(path))
        {
            var photo=new Texture2D(2,2);
            owned.Add(photo);
            try
            {
                if(photo.LoadImage(File.ReadAllBytes(path),true))
                {
                    face=Paint(lit,"FFFFFF");
                    face.SetTexture("_BaseMap",photo);
                    face.SetFloat("_Smoothness",.13f);
                    PortraitLoaded=true;
                }
            }
            catch(IOException ex){Debug.LogWarning(ex.Message);}
            catch(System.UnauthorizedAccessException ex){Debug.LogWarning(ex.Message);}
        }
        Part(face,Vector3.zero,Vector3.one,HeadMesh(true),Quaternion.identity);
        if(mad)
        {
            Hair();
            for(int i=0;!PortraitLoaded && i<15;i++)
            {
                float a=i*.257f-.23f;
                Round(metal,new Vector3(.008f*Mathf.Cos(a),-.045f-.009f*Mathf.Sin(a),.115f),.0037f,.0037f,.0037f);
            }
        }
        else
        {
            Round(black,new Vector3(0,.054f,-.015f),.202f,.2f,.223f);
            Round(jacket,new Vector3(0,.045f,.084f),.18f,.016f,.169f);
            Round(black,new Vector3(0,-.061f,.037f),.175f,.138f,.165f);
        }
        var iris=Paint(lit,"403129");
        for(int s=-1;s<=1;s+=2)
        {
            if(PortraitLoaded){Eyelid(s,face); continue;}
            var eye=new Vector3(s*.033f,.001f,.076f);
            Round(shirt,eye,.034f,.028f,.03f);
            Round(iris,eye+Vector3.forward*.014f,.014f,.014f,.004f);
            Round(black,eye+Vector3.forward*.016f,.007f,.007f,.002f);
            Round(shirt,eye+new Vector3(.002f,.003f,.017f),.002f,.002f,.001f);
        }
        Merge(head);
        var amber=Paint(lit,mad?"733B0B":"292739");
        amber.SetFloat("_Smoothness",.91f);
        for(int s=-1;s<=1;s+=2)
        {
            Vector3 center=new Vector3(s*.042f,0,.104f);
            Part(black,center,new Vector3(.088f,.063f,.026f),sphere,Quaternion.Euler(0,0,-8*s));
            Part(amber,center+Vector3.forward*.009f,new Vector3(.078f,.052f,.014f),sphere,Quaternion.Euler(0,0,-8*s));
            Link(black,new Vector3(s*.077f,.01f,.104f),new Vector3(s*.089f,.008f,0),.011f);
            Round(metal,new Vector3(s*.078f,.01f,.112f),.005f,.005f,.004f);
        }
        Link(black,new Vector3(-.017f,.012f,.114f),new Vector3(.017f,.012f,.114f),.009f);
        Merge(glasses);
    }

    void Hair()
    {
        Round(blonde,new Vector3(0,.072f,-.021f),.216f,.162f,.225f);
        Round(blonde,new Vector3(0,.027f,-.065f),.208f,.24f,.112f);
        var dark=Paint(lit,"B39772");
        var light=Paint(lit,"FFF2D6");
        var random=new System.Random(812);
        float Rand() => (float)random.NextDouble();
        var lockMesh=Loft(7,new Vector4(0,.001f,.002f,.011f),new Vector4(.048f,.012f,.009f,0),
            new Vector4(.094f,.019f,.013f,-.009f),new Vector4(.148f,.017f,.01f,-.033f),
            new Vector4(.18f,.002f,.003f,-.079f));
        for(int i=0;i<320;i++)
        {
            float angle=i*137.5f;
            var rotation=Quaternion.Euler(0,angle,0);
            float front=Vector3.Dot(rotation*Vector3.forward,Vector3.forward);
            float length=front>.63f?.51f+Rand()*.19f:.96f+Rand()*.39f-.25f*front;
            float radius=.102f+Rand()*.012f;
            if(i>=125) radius+=.009f;
            var pos=rotation*new Vector3(0,.147f-.18f*length,radius);
            float width=i<125?.43f+Rand()*.32f:.05f+Rand()*.13f;
            Part(i%6==0?dark:i%4==0?light:blonde,pos,new Vector3(width,length,1),
                lockMesh,rotation*Quaternion.Euler(2+Rand()*5,0,Rand()*21-10+Mathf.Sin(angle*Mathf.Deg2Rad)*7));
        }
    }

    void Sleeve(Vector3 shoulder,Vector3 elbow,Vector3 wrist)
    {
        void Section(Vector3 a,Vector3 b,float size)
        {
            var direction=b-a;
            Part(jacket,(a+b)*.5f,new Vector3(size,direction.magnitude*1.35f,size),sphere,
                Quaternion.FromToRotation(Vector3.up,direction));
        }
        Section(shoulder,elbow,.159f);
        Part(jacket,shoulder,new Vector3(.172f,.155f,.177f),sphere,Quaternion.identity);
        Link(jacket,shoulder,Vector3.Lerp(shoulder,elbow,.7f),.151f);
        Part(jacket,elbow,new Vector3(.139f,.14f,.14f),sphere,Quaternion.identity);
        Section(elbow,wrist,.14f);
        Link(boots,Vector3.Lerp(elbow,wrist,.8f),wrist,.112f);
    }

    void Arms()
    {
        var grip=new Vector3(-.12f,.09f,.27f);
        Sleeve(Vector3.zero,new Vector3(.077f,-.144f,.177f),grip);
        Round(skinTone,grip+new Vector3(0,0,.017f),.099f,.102f,.086f);
        var mic=new Vector3(-.223f,.202f,.18f);
        Link(black,new Vector3(-.008f,-.033f,.37f),mic,.045f);
        Round(steel,mic,.068f,.068f,.068f);
        Link(metal,Vector3.Lerp(grip,mic,.66f),Vector3.Lerp(grip,mic,.75f),.052f);
        for(int i=0;i<4;i++)
            Round(skinTone,grip+new Vector3(-.027f,.035f-i*.018f,.012f+i*.009f),.063f,.02f,.035f);
        Merge(microphone);
        var wrist=new Vector3(-.27f,-.18f,.36f);
        Sleeve(Vector3.zero,new Vector3(-.158f,-.221f,.094f),wrist);
        Round(skinTone,wrist+Vector3.forward*.039f,.089f,.056f,.124f);
        for(int i=0;i<4;i++)
        {
            var joint=wrist+new Vector3(-.03f+.019f*i,0,.071f);
            Link(skinTone,joint,joint+new Vector3((i-1)*.012f,.019f,.071f-.007f*i),.017f);
        }
        Link(skinTone,wrist+Vector3.forward*.03f,wrist+new Vector3(.07f,.03f,.083f),.024f);
        Merge(gesture);
    }

    public void ShowPortrait(bool enabled)
    {
        preview=enabled;
        turn=0;
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            if(!renderer.transform.IsChildOf(performer)) renderer.enabled=!enabled;
        foreach(var light in root.GetComponentsInChildren<Light>(true))
            light.enabled=!enabled || light==keyLight;
        keyLight.intensity=enabled?3.6f:4;
        if(!enabled) glasses.gameObject.SetActive(true);
    }

    public void Rotate(float degrees) => turn=Mathf.Clamp(turn+degrees,-95,95);
    public void ToggleShades() => glasses.gameObject.SetActive(!Shades);

    void AnimateArtist(float beat,float hype)
    {
        float bounce=preview?0:Mathf.Sin(beat*Mathf.PI*2);
        float sway=preview?0:Mathf.Sin(beat*1.8f);
        performer.localRotation=Quaternion.Euler(0,180+turn,0);
        shoulders.localRotation=Quaternion.Euler(2+bounce*(2+hype*3),sway*10,sway*3);
        head.localRotation=Quaternion.Euler(3+bounce*5,-sway*13,-sway*4);
        gesture.localRotation=Quaternion.Euler(preview?40:-25-38*sway,6,-14*bounce);
        microphone.localRotation=Quaternion.Euler(preview?64:3+bounce*6,0,0);
    }
}

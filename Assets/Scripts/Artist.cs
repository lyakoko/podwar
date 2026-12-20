using System.Collections.Generic;

using UnityEngine;

public sealed partial class Club
{
    Transform performer, shoulders, head, gesture, microphone, glasses;
    Light keyLight;
    Mesh torsoMesh, detail;
    bool mad, preview;
    float turn;
    Material skinTone, jacket, shirt, metal, boots;
    StageRig stageRig;
    public bool Shades => mad ? stageRig.Shades : glasses.gameObject.activeSelf;

    Mesh HeadMesh(bool high)
    {
        var asset=Resources.Load<GameObject>(high?"People/Lead":"People/Head");
        var mesh=Object.Instantiate(asset.GetComponentInChildren<MeshFilter>().sharedMesh);
        owned.Add(mesh);
        var points=mesh.vertices;
        if(mesh.bounds.center.z<0)
        {
            for(int i=0;i<points.Length;i++) points[i]=Quaternion.Euler(0,180,0)*points[i];
            mesh.vertices=points;
            mesh.RecalculateNormals();
        }
        return mesh;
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
        if(featured)
        {
            stageRig=new StageRig(root,stage);
            performer=stageRig.Root;
            return;
        }
        performer=Pivot(root,mad?"madk1d":"Ведущий",new Vector3(0,1.1f,stage+.32f));
        performer.localRotation=Quaternion.Euler(0,180,0);
        shoulders=Pivot(performer,"Торс",new Vector3(0,.87f,0));
        head=Pivot(shoulders,"Голова",new Vector3(0,.824f,.026f));
        gesture=Pivot(shoulders,"Жест",new Vector3(-.232f,.55f,0));
        microphone=Pivot(shoulders,"Микрофон",new Vector3(.232f,.55f,0));
        glasses=Pivot(head,"Очки",Vector3.zero);
        skinTone=Paint(lit,"A5674D");
        shirt=Paint(lit,"F7F1E9");
        metal=Paint(lit,"D4D3D7");
        metal.SetFloat("_Metallic",.46f);
        metal.SetFloat("_Smoothness",.84f);
        jacket=Paint(lit,"87203B");
        jacket.SetFloat("_Smoothness",.53f);
        boots=Paint(lit,"1E1A20");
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
        Part(skinTone,Vector3.zero,Vector3.one,HeadMesh(true),Quaternion.identity);
        {
            Round(black,new Vector3(0,.054f,-.015f),.202f,.2f,.223f);
            Round(jacket,new Vector3(0,.045f,.084f),.18f,.016f,.169f);
            Round(black,new Vector3(0,-.061f,.037f),.175f,.138f,.165f);
        }
        var iris=Paint(lit,"403129");
        for(int s=-1;s<=1;s+=2)
        {
            var eye=new Vector3(s*.033f,.001f,.076f);
            Round(shirt,eye,.034f,.028f,.03f);
            Round(iris,eye+Vector3.forward*.014f,.014f,.014f,.004f);
            Round(black,eye+Vector3.forward*.016f,.007f,.007f,.002f);
            Round(shirt,eye+new Vector3(.002f,.003f,.017f),.002f,.002f,.001f);
        }
        Merge(head);
        var amber=Paint(lit,"292739");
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
        if(mad) { stageRig.SetPreview(enabled); return; }
        keyLight.intensity=enabled?3.6f:4;
        if(!enabled) glasses.gameObject.SetActive(true);
    }

    public void Rotate(float degrees) => turn=Mathf.Clamp(turn+degrees,-95,95);
    public void ToggleShades() => stageRig.ToggleGlasses();

    void AnimateArtist(float beat,float hype)
    {
        if(mad){ stageRig.Animate(beat,hype,turn); return; }
        float bounce=preview?0:Mathf.Sin(beat*Mathf.PI*2);
        float sway=preview?0:Mathf.Sin(beat*1.8f);
        performer.localRotation=Quaternion.Euler(0,180+turn,0);
        shoulders.localRotation=Quaternion.Euler(2+bounce*(2+hype*3),sway*10,sway*3);
        head.localRotation=Quaternion.Euler(3+bounce*5,-sway*13,-sway*4);
        gesture.localRotation=Quaternion.Euler(preview?40:-25-38*sway,6,-14*bounce);
        microphone.localRotation=Quaternion.Euler(preview?64:3+bounce*6,0,0);
    }
}

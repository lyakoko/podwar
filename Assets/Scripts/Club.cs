using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class Club
{
    readonly Transform root;
    readonly Dictionary<Material,List<CombineInstance>> batches = new Dictionary<Material,List<CombineInstance>>();
    readonly List<Object> owned = new List<Object>();
    readonly List<Transform> fans = new List<Transform>();
    readonly List<Transform> shafts = new List<Transform>();
    readonly Shader lit, flat;
    readonly Mesh cube, sphere, cylinder;
    readonly Material steel, wall, red, blue, sign, black;
    readonly Light pulse;
    readonly Transform performer;
    readonly Transform arm;
    public readonly float width, stage;
    public const float Gate=-11;

    Mesh Shape(PrimitiveType type)
    {
        var go=GameObject.CreatePrimitive(type);
        var mesh=go.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(go);
        return mesh;
    }

    Material Paint(Shader shader,string hex)
    {
        ColorUtility.TryParseHtmlString("#"+hex,out Color color);
        var mat=new Material(shader){color=color};
        owned.Add(mat);
        return mat;
    }

    void Part(Material mat,Vector3 position,Vector3 size,Mesh mesh,Quaternion rotation)
    {
        if(!batches.TryGetValue(mat,out var list)) batches[mat]=list=new List<CombineInstance>();
        list.Add(new CombineInstance{mesh=mesh,transform=Matrix4x4.TRS(position,rotation,size)});
    }

    void Box(Material mat,float x,float y,float z,float w,float h,float d)
    {
        Part(mat,new Vector3(x,y,z),new Vector3(w,h,d),cube,Quaternion.identity);
    }

    Transform Group(string name)
    {
        var group=new GameObject(name).transform;
        group.SetParent(root,false);
        return group;
    }

    void Merge(Transform parent)
    {
        foreach(var pair in batches)
        {
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};
            mesh.CombineMeshes(pair.Value.ToArray());
            owned.Add(mesh);
            var go=new GameObject("Batch");
            go.transform.SetParent(parent,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
        }
        batches.Clear();
    }

    void Label(string value,float x,float y,float z,float maxWidth,float height)
    {
        var tr=Group("Sign");
        tr.position=new Vector3(x,y,z);
        var text=tr.gameObject.AddComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tr.GetComponent<MeshRenderer>().sharedMaterial=text.font.material;
        text.anchor=TextAnchor.MiddleCenter;
        text.fontSize=96;
        text.characterSize=height/9;
        text.text=value;
        float widthNow=tr.GetComponent<Renderer>().bounds.size.x;
        if(widthNow>maxWidth) tr.localScale=Vector3.one*(maxWidth/widthNow);
    }

    Light Lamp(float x,float y,float z,Color color,float power,float range)
    {
        var tr=Group("Spot");
        tr.position=new Vector3(x,y,z);
        var light=tr.gameObject.AddComponent<Light>();
        light.type=LightType.Point;
        light.color=color;
        light.intensity=power;
        light.range=range;
        return light;
    }

    public Club(Tour game,int level)
    {
        root=new GameObject("Venue").transform;
        lit=game.lit;
        flat=game.flat;
        cube=Shape(PrimitiveType.Cube);
        sphere=Shape(PrimitiveType.Sphere);
        cylinder=Shape(PrimitiveType.Cylinder);
        var show=Show.All[level];
        float expansion=Mathf.Max(0,level-2);
        width=9+expansion;
        stage=8+expansion*1.6f;
        float roof=6+expansion;
        steel=Paint(lit,"45444B");
        black=Paint(lit,"15141D");
        wall=Paint(lit,"604942");
        var concrete=Paint(lit,"555462");
        red=Paint(flat,level%2==0?"FF244D":"FF702E");
        blue=Paint(flat,level%2==0?"435AFF":"C536FF");
        sign=Paint(flat,"E9FF7B");
        var window=Paint(flat,"B78355");
        var floor=Paint(lit,"383744");
        floor.SetFloat("_Smoothness",.68f);
        Box(floor,0,-.1f,0,width*2,.2f,60+stage);
        Box(black,0,roof,(stage-5)/2,width*2,.3f,stage+17);
        Box(wall,0,roof/2,stage+5,width*2,roof,.45f);
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*width;
            Box(wall,x,roof/2,0,.4f,roof,60);
            Box(wall,side*(width+2)/2,6,Gate,width-2,12,.5f);
            Box(steel,side*2,1.7f,Gate,.18f,3.4f,1);
            Box(red,side*1.9f,1.6f,Gate-.54f,.06f,3.2f,.05f);
            for(int row=0;row<3;row++)
            for(float pos=3.1f;pos<width;pos+=2.15f)
            {
                float y=2+row*3.65f;
                Box(black,pos*side,y,Gate-.28f,1.7f,2.6f,.06f);
                for(int k=0;k<6;k++)
                    Box((k+row)%4==0?window:steel,pos*side+(k%2-.5f)*.7f,y+(k/2-1)*.76f,Gate-.33f,.64f,.7f,.06f);
            }
            for(float z=-9;z<stage+4;z+=3)
            {
                Box(steel,x-side*.32f,roof/2,z,.36f,roof,.4f);
                Box(blue,x-side*.52f,2.2f,z,.08f,3.8f,.08f);
                Box(steel,0,roof-.25f,z,2*width,.25f,.2f);
                Box(black,x*.84f,roof-.55f,z,.25f,.25f,3.05f);
            }
            if(level>4)
            {
                Box(black,x-side*1.6f,4,0,3,.4f,20);
                Box(red,x-side*3.12f,4,0,.05f,.09f,20);
                for(int i=-10;i<11;i++) Box(steel,x-side*3,4.6f,i,.05f,1,.05f);
                Box(steel,x-side*3,5.1f,0,.07f,.07f,20);
            }
            for(int i=0;i<4;i++)
            {
                float sx=side*(width-1.6f);
                Box(black,sx,1.5f+i*.91f,stage+.65f,1.5f,.88f,1.25f);
                Part(steel,new Vector3(sx,1.5f+i*.91f,stage),new Vector3(.74f,.06f,.74f),cylinder,Quaternion.Euler(90,0,0));
                Part(black,new Vector3(sx,1.5f+i*.91f,stage-.06f),new Vector3(.46f,.04f,.46f),cylinder,Quaternion.Euler(90,0,0));
            }
        }
        Box(wall,0,7.7f,Gate,4,8.7f,.5f);
        Box(black,0,4.45f,Gate-.45f,6,1.7f,.5f);
        Label(show.venue.ToUpperInvariant(),0,4.5f,Gate-.74f,5.7f,1);
        Box(red,0,3.45f,Gate-.55f,4,.09f,.1f);
        Box(black,0,2,-23,width*2,4,.3f);
        for(int i=-8;i<=8;i++)
        {
            Box(steel,i,.52f,-16,.04f,1,.04f);
            if(Mathf.Abs(i)<=2) continue;
            Box(steel,i,1,-16,1,.04f,.04f);
        }
        // Courtyard access and main stage.
        Box(black,0,.55f,stage+2,width*2,1.1f,4.5f);
        Box(red,0,1.08f,stage-.29f,width*2,.06f,.07f);
        Box(black,0,roof*.53f,stage+4,width*1.6f,roof*.85f,.2f);
        Label(show.artist.ToUpperInvariant(),0,roof*.61f,stage+3.8f,width*1.26f,roof*.34f);
        for(int i=-16;i<=16;i++)
        {
            float h=.25f+.75f*Mathf.Abs(Mathf.Sin(i*2.7f));
            Box(i%3==0?red:blue,i*width*.043f,1.22f+h/2,stage+3.82f,width*.028f,h,.03f);
        }
        for(int i=0;i<5;i++)
        {
            Box(red,0,roof-.6f-i*.11f,stage+3.5f,width*1.52f,.045f,.055f);
            Box(blue,0,.18f,-8+i*.18f,.035f,.025f,.08f);
        }
        Box(black,0,1.56f,stage+1.6f,3,.94f,1.2f);
        Box(blue,0,1.91f,stage+.98f,3,.06f,.07f);
        Label("LIVE",0,1.53f,stage+.95f,1.6f,.44f);
        for(int i=-3;i<=3;i++)
        {
            float x=i*width/4;
            Box(steel,x,roof-.88f,stage,.55f,.5f,.52f);
            Box(i%2==0?red:blue,x,roof-.88f,stage-.28f,.42f,.34f,.06f);
            Shaft(game.beam,x,roof-1,stage-.3f,i%2==0);
        }
        Lamp(0,4,-15,new Color(1,.32f,.16f),22,13);
        Lamp(-4,3,-4,new Color(.16f,.19f,1),30,14);
        Lamp(4,4,stage-3,new Color(1,.035f,.11f),45,17);
        pulse=Lamp(-3,4,stage-2,new Color(.1f,.26f,1),55,18);
        Merge(root);
        // A fictional masked host, separate from the music credits.
        performer=Group("Host");
        performer.position=new Vector3(0,1.1f,stage+.32f);
        var jacket=Paint(lit,"BB2537");
        for(int side=-1;side<=1;side+=2)
        {
            Part(black,new Vector3(.16f*side,.48f,0),new Vector3(.24f,.46f,.25f),cylinder,Quaternion.Euler(0,0,side*7));
            Box(steel,.21f*side,.075f,-.05f,.24f,.15f,.38f);
        }
        Part(jacket,new Vector3(0,1.21f,0),new Vector3(.67f,.98f,.48f),sphere,Quaternion.identity);
        Part(black,new Vector3(0,1.79f,0),new Vector3(.37f,.46f,.39f),sphere,Quaternion.identity);
        Box(sign,0,1.82f,-.19f,.26f,.035f,.023f);
        Part(jacket,new Vector3(-.32f,1.41f,-.16f),new Vector3(.21f,.31f,.22f),cylinder,Quaternion.Euler(68,0,0));
        Part(black,new Vector3(-.12f,1.61f,-.35f),new Vector3(.07f,.22f,.07f),cylinder,Quaternion.Euler(0,0,-40));
        Part(steel,new Vector3(0,1.74f,-.35f),Vector3.one*.12f,sphere,Quaternion.identity);
        Merge(performer);
        arm=Group("Wave");
        arm.SetParent(performer,false);
        arm.localPosition=new Vector3(.26f,1.49f,0);
        Part(jacket,new Vector3(0,.32f,0),new Vector3(.2f,.37f,.2f),cylinder,Quaternion.identity);
        Part(black,new Vector3(0,.74f,0),Vector3.one*.18f,sphere,Quaternion.identity);
        Merge(arm);
        Crowd(level);
    }

    void Shaft(Shader shader,float x,float y,float z,bool warm)
    {
        var tr=Group("Beam");
        tr.position=new Vector3(x,y,z);
        var mesh=new Mesh();
        mesh.vertices=new[]{new Vector3(-.12f,0,0),new Vector3(.12f,0,0),
            new Vector3(-3,-y,-9),new Vector3(3,-y,-9)};
        mesh.uv=new[]{Vector2.zero,Vector2.right,Vector2.up,Vector2.one};
        mesh.triangles=new[]{0,2,1,1,2,3};
        owned.Add(mesh);
        tr.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(shader,warm?"FF1445":"4854FF");
        shafts.Add(tr);
    }

    void Crowd(int level)
    {
        var skin=Paint(lit,"C99075");
        var fabric=Paint(lit,"3B3547");
        var pale=Paint(lit,"BFB6AE");
        var rng=new System.Random(442+level);
        float Random01() => (float)rng.NextDouble();
        for(int batch=0;batch<6;batch++)
        {
            int count=22+level*4;
            for(int i=0;i<count;i++)
            {
                float x=(1.15f+Random01()*(width-2.1f))*(i%2==0?-1:1);
                float z=-5+Random01()*(stage+4);
                float h=.87f+Random01()*.18f;
                var coat=i%7==0?pale:i%3==0?fabric:black;
                Vector3 Point(float dx,float y,float dz=0) => new Vector3(x+dx,y*h,z+dz);
                Part(coat,Point(0,1.15f),new Vector3(.54f,.87f*h,.37f),sphere,Quaternion.identity);
                Part(skin,Point(0,1.61f),new Vector3(.23f,.31f,.255f),sphere,Quaternion.identity);
                Part(black,Point(0,1.68f,-.04f),new Vector3(.26f,.23f,.27f),sphere,Quaternion.identity);
                for(int side=-1;side<=1;side+=2)
                {
                    Part(black,Point(.11f*side,.44f),new Vector3(.18f,.44f*h,.19f),cylinder,Quaternion.identity);
                    bool up=side==1 && i%3==0;
                    Part(coat,Point(.28f*side,up?1.66f:1.13f),new Vector3(.14f,.34f*h,.16f),cylinder,Quaternion.Euler(0,0,up?-17:8*side));
                    Part(skin,Point(.36f*side,up?2:.8f),Vector3.one*.13f,sphere,Quaternion.identity);
                    if(up && i%2==0) Box(sign,x+.36f,2.08f*h,z,.095f,.17f,.025f);
                }
            }
            var tr=Group("Audience");
            Merge(tr);
            fans.Add(tr);
        }
    }

    public void Animate(float beat,float hype)
    {
        float bounce=Mathf.Sin(beat*Mathf.PI*2);
        performer.localPosition=new Vector3(.8f*Mathf.Sin(beat*.41f),1.1f+Mathf.Max(0,bounce)*.09f,stage+.32f);
        arm.localRotation=Quaternion.Euler(-22,0,-45+bounce*24);
        for(int i=0;i<fans.Count;i++)
            fans[i].localPosition=Vector3.up*(.035f+hype*.15f)*Mathf.Max(0,Mathf.Sin((beat+i*.075f)*Mathf.PI*2));
        for(int i=0;i<shafts.Count;i++)
            shafts[i].localRotation=Quaternion.Euler(0,28*Mathf.Sin(beat*.41f+i),0);
        pulse.intensity=32+Mathf.Pow(1-Mathf.Repeat(beat,1),3)*(30+60*hype);
    }

    public void Dispose()
    {
        Object.Destroy(root.gameObject);
        foreach(var obj in owned) Object.Destroy(obj);
    }
}

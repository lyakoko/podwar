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
    readonly Transform[] meters=new Transform[33];
    readonly float[] spectrum=new float[256];
    float energy;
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

    void Masonry(Material mat)
    {
        const int size=512;
        var noise=new System.Random(147);
        var image=new Texture2D(size,size,TextureFormat.RGBA32,true);
        var pixels=new Color32[size*size];
        for(int y=0;y<size;y++)
        for(int x=0;x<size;x++)
        {
            int row=y/32;
            int u=(x+row%2*32)%size;
            bool joint=u%64<2 || y%32<2;
            int tone=joint?100:180+(row*31+u/64*17)%47;
            byte value=(byte)(tone+noise.Next(-22,22));
            pixels[y*size+x]=new Color32(value,value,value,255);
        }
        image.SetPixels32(pixels);
        image.Apply(true,true);
        owned.Add(image);
        mat.SetTexture("_BaseMap",image);
        mat.SetTextureScale("_BaseMap",new Vector2(6,4));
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
        wall=Paint(lit,"875B4B");
        Masonry(wall);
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
        Label(show.artist.ToUpperInvariant(),0,Mathf.Min(roof*.68f,6.45f),stage+3.8f,
            Mathf.Min(width*1.26f,12f),Mathf.Min(roof*.24f,1.8f));
        var barMesh=new Mesh();
        barMesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.right+Vector3.up};
        barMesh.triangles=new[]{0,2,1,1,2,3};
        barMesh.RecalculateBounds();
        owned.Add(barMesh);
        for(int i=-16;i<=16;i++)
        {
            var meter=Group("LED");
            meter.localPosition=new Vector3(i*width*.043f-width*.017f,1.22f,stage+3.82f);
            meter.gameObject.AddComponent<MeshFilter>().sharedMesh=barMesh;
            meter.gameObject.AddComponent<MeshRenderer>().sharedMaterial=i%3==0?red:blue;
            meters[i+16]=meter;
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
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<5;i++)
            {
                float x=(3.2f+.88f*i)*side;
                Box(steel,x,1.25f,stage-.45f,.045f,.85f,.045f);
                Box(black,x,1.67f,stage-.45f,.84f,.06f,.06f);
                Box(steel,x,1.33f,stage-.45f,.84f,.04f,.04f);
            }
            for(int i=0;i<6;i++)
            {
                float x=side*(width-1.6f-i*.24f);
                Box(i%2==0?blue:red,x,roof*.52f,stage+2,.065f,roof*.66f,.06f);
            }
        }
        Label((level+1).ToString("00")+"    /    LIVE  SET",0,3.54f,Gate+1,3.5f,.38f);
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
        Part(jacket,new Vector3(0,1.21f,0),new Vector3(.62f,.35f,.4f),cylinder,Quaternion.identity);
        Part(jacket,new Vector3(0,1.52f,0),new Vector3(.68f,.29f,.42f),sphere,Quaternion.identity);
        Part(black,new Vector3(0,1.01f,0),new Vector3(.63f,.05f,.41f),cylinder,Quaternion.identity);
        Box(steel,0,1.26f,-.21f,.018f,.58f,.02f);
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
        var denim=Paint(lit,"36435A");
        var wine=Paint(lit,"632038");
        var hair=Paint(lit,"664536");
        var clothes=new[]{black,denim,fabric,black,wine,black,pale};
        var rng=new System.Random(442+level);
        float Random01() => (float)rng.NextDouble();
        for(int batch=0;batch<6;batch++)
        {
            int count=22+level*4;
            for(int i=0;i<count;i++)
            {
                int slot=i*6+batch;
                int columns=Mathf.FloorToInt((width-1.2f)/.77f);
                int row=slot/(columns*2);
                float x=(.89f+(slot/2%columns)*.77f+Random01()*.18f)*(slot%2==0?-1:1);
                float z=stage-1.25f-row*1.15f-Random01()*.55f;
                float h=.87f+Random01()*.18f;
                var coat=clothes[rng.Next(clothes.Length)];
                var jeans=Random01()<.35f?denim:black;
                var haircut=Random01()<.24f?hair:black;
                Vector3 Point(float dx,float y,float dz=0) => new Vector3(x+dx,y*h,z+dz);
                Part(coat,Point(0,1.13f),new Vector3(.49f,.31f*h,.32f),cylinder,Quaternion.identity);
                Part(coat,Point(0,1.39f),new Vector3(.55f,.26f*h,.33f),sphere,Quaternion.identity);
                Part(skin,Point(0,1.49f),new Vector3(.145f,.12f*h,.145f),cylinder,Quaternion.identity);
                Part(skin,Point(0,1.61f),new Vector3(.23f,.31f,.255f),sphere,Quaternion.identity);
                Part(haircut,Point(0,1.68f,-.04f),new Vector3(.26f,.23f,.27f),sphere,Quaternion.identity);
                if(slot%3==0)
                {
                    Part(coat,Point(0,1.42f,-.105f),new Vector3(.41f,.25f,.31f),sphere,Quaternion.identity);
                    Part(coat,Point(0,1.72f),new Vector3(.28f,.06f,.3f),cylinder,Quaternion.identity);
                    Box(coat,x,1.69f*h,z+.14f,.22f,.03f,.23f);
                }
                else if(slot%4==0)
                    Part(haircut,Point(0,1.52f,-.1f),new Vector3(.29f,.44f,.22f),sphere,Quaternion.identity);
                if(slot%5==1)
                    for(int stripe=0;stripe<3;stripe++)
                        Box(coat==pale?black:pale,x,(1.27f-stripe*.058f)*h,z-.163f,.21f-.04f*stripe,.029f,.015f);
                for(int side=-1;side<=1;side+=2)
                {
                    Part(jeans,Point(.11f*side,.48f),new Vector3(.2f,.41f*h,.22f),cylinder,Quaternion.identity);
                    Box(i%3==0?pale:steel,x+.11f*side,.074f,z+.038f,.19f,.15f,.31f);
                    bool up=side==1 && i%3==0 || side==-1 && i%7==0;
                    Part(coat,Point(.28f*side,up?1.66f:1.13f),new Vector3(.14f,.34f*h,.16f),cylinder,Quaternion.Euler(0,0,up?-17*side:8*side));
                    Part(skin,Point(.36f*side,up?2:.8f),Vector3.one*.13f,sphere,Quaternion.identity);
                    if(up && i%2==0) Box(sign,x+.36f*side,2.08f*h,z,.095f,.17f,.025f);
                }
            }
            var tr=Group("Audience");
            Merge(tr);
            fans.Add(tr);
        }
    }

    public void Animate(float beat,float hype,AudioSource audio)
    {
        bool live=audio.isPlaying;
        if(live) audio.GetSpectrumData(spectrum,0,FFTWindow.BlackmanHarris);
        float bass=live?Mathf.Clamp01((spectrum[1]+spectrum[2])*9):0;
        energy=Mathf.Lerp(energy,bass,Time.deltaTime*14);
        for(int i=0;i<meters.Length;i++)
        {
            int bin=1+Mathf.Abs(i-16)*3;
            float value=live?Mathf.Clamp01(Mathf.Sqrt(spectrum[bin])*6):.3f+.2f*Mathf.Sin(beat*2+i);
            var scale=meters[i].localScale;
            meters[i].localScale=new Vector3(width*.034f,Mathf.Lerp(scale.y,.12f+value*1.85f,Time.deltaTime*18),1);
        }
        float bounce=Mathf.Sin(beat*Mathf.PI*2);
        performer.localPosition=new Vector3(.8f*Mathf.Sin(beat*.41f),1.1f+Mathf.Max(0,bounce)*.09f,stage+.32f);
        arm.localRotation=Quaternion.Euler(-22,0,-45+bounce*24);
        for(int i=0;i<fans.Count;i++)
            fans[i].localPosition=Vector3.up*(.035f+hype*.15f)*Mathf.Max(0,Mathf.Sin((beat+i*.075f)*Mathf.PI*2));
        for(int i=0;i<shafts.Count;i++)
            shafts[i].localRotation=Quaternion.Euler(0,28*Mathf.Sin(beat*.41f+i),0);
        pulse.intensity=26+(live?energy:Mathf.Pow(1-Mathf.Repeat(beat,1),3))*(42+60*hype);
    }

    public void Dispose()
    {
        Object.Destroy(root.gameObject);
        foreach(var obj in owned) Object.Destroy(obj);
    }
}

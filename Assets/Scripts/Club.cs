using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.Rendering;

public sealed partial class Club
{
    readonly Transform root;
    readonly Dictionary<Material,List<CombineInstance>> batches = new Dictionary<Material,List<CombineInstance>>();
    readonly List<Object> owned = new List<Object>();
    readonly Material crowdMaterial;
    readonly List<Transform> shafts = new List<Transform>();
    readonly Shader lit, flat;
    readonly Mesh cube, sphere, cylinder;
    readonly Material steel, wall, red, blue, sign, black;
    readonly Light pulse;
    readonly Transform[] meters=new Transform[33];
    readonly float[] spectrum=new float[256];
    float energy;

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
        if(shader==lit) mat.SetFloat("_Smoothness",.36f);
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

    void Label(Shader shader,string value,float x,float y,float z,float maxWidth,float height)
    {
        var tr=Group("Sign");
        tr.position=new Vector3(x,y,z);
        var text=tr.gameObject.AddComponent<TextMesh>();
        text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        text.anchor=TextAnchor.MiddleCenter;
        text.fontSize=96;
        text.characterSize=height/9;
        text.text=value;
        var material=new Material(shader){mainTexture=text.font.material.mainTexture};
        owned.Add(material);
        tr.GetComponent<MeshRenderer>().sharedMaterial=material;
        float widthNow=tr.GetComponent<Renderer>().bounds.size.x;
        if(widthNow>maxWidth) tr.localScale=Vector3.one*(maxWidth/widthNow);
    }

    Light Lamp(float x,float y,float z,Color color,float power,float range)
    {
        var tr=Group("Spot");
        tr.position=new Vector3(x,y,z);
        var light=tr.gameObject.AddComponent<Light>();
        light.type=LightType.Point;
        tr.gameObject.AddComponent<HDAdditionalLightData>();
        light.lightUnit=LightUnit.Candela;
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
        wall=Paint(lit,"423637");
        Masonry(wall);
        var concrete=Paint(lit,"292832");
        theme=show;
        red=Paint(flat,show.Hue(0));
        blue=Paint(flat,show.Hue(1));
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
        Label(game.sign,show.venue.ToUpperInvariant(),0,4.5f,Gate-.74f,5.7f,1);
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
        red.color*=2.6f;
        blue.color*=1.8f;
        backdrop=Paint(game.wallArt,"FFFFFF");
        backdrop.SetColor("_Tint",show.Accent(0));
        backdrop.mainTexture=Resources.Load<Texture2D>("Visions");
        Box(backdrop,0,3.54f,stage+3.68f,11.3f,4.96f,.06f);
        var barMesh=new Mesh();
        barMesh.vertices=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.right+Vector3.up};
        barMesh.triangles=new[]{0,2,1,1,2,3};
        barMesh.RecalculateBounds();
        owned.Add(barMesh);
        for(int i=-16;i<=16;i++)
        {
            var meter=Group("LED");
            meter.localPosition=new Vector3(i*width*.043f-width*.017f,1.22f,stage+3.52f);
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
        Lamp(0,4,-15,new Color(1,.32f,.16f),22,13);
        Lamp(-4,3,-4,new Color(.16f,.19f,1),30,14);
        Lamp(4,4,stage-3,show.Accent(0),23,17);
        pulse=Lamp(-3,4,stage-2,show.Accent(1),55,18);
        Lamp(0,3.8f,stage-1.6f,new Color(1,.79f,.64f),11,4);
        for(int side=-1;side<=1;side+=2)
        {
            Lamp(side*4.4f,3.8f,stage+1,show.Accent(side>0?0:1),48,8);
            Lamp(side*5.5f,4,stage-7,show.Accent(side>0?1:0),26,9);
        }
        Merge(root);
        stageRig=new StageRig(root,stage,level==11);
        crowdMaterial=new Material(game.audience){enableInstancing=true};
        crowdMaterial.SetColor("_Warm",show.Accent(0));
        crowdMaterial.SetColor("_Cold",show.Accent(1));
        owned.Add(crowdMaterial);
        Crowd(level,game.footprint);
    }

    readonly Show theme;
    Material backdrop;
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
        tr.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Paint(shader,theme.Hue(warm?0:1));
        shafts.Add(tr);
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
            meters[i].localScale=new Vector3(width*.009f,Mathf.Lerp(scale.y,.12f+value*.46f,Time.deltaTime*18),1);
        }
        backdrop.color=Color.white*(.54f+energy*.92f);
        stageRig.Animate(beat,hype,turn);
        crowdMaterial.SetVector("_Rhythm",new Vector4(beat,hype,energy,live?1:0));
        for(int i=0;i<shafts.Count;i++)
            shafts[i].localRotation=Quaternion.Euler(0,42*Mathf.Sin(beat*.56f+i),12*Mathf.Cos(beat*.37f+i));
        pulse.intensity=12+(live?energy:Mathf.Pow(1-Mathf.Repeat(beat,1),3))*(42+60*hype);
    }

    public void Dispose()
    {
        Object.Destroy(root.gameObject);
        foreach(var obj in owned) Object.Destroy(obj);
    }
}

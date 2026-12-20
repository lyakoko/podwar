using UnityEngine;

internal sealed class StageRig
{
    public readonly Transform Root;
    readonly Transform chest, neck, head, rightArm, rightElbow, leftArm, leftElbow, glasses;
    readonly SkinnedMeshRenderer renderer;
    readonly MaterialPropertyBlock parameters=new MaterialPropertyBlock();
    bool preview;
    float nod,lean,voice;
    readonly Vector3 chestRest;
    public bool Shades {get; private set;}=true;

    public StageRig(Transform parent,float stage,bool featured)
    {
        Root=Object.Instantiate(Resources.Load<GameObject>(featured?"People/StageArtist":"People/StageHost"),parent).transform;
        Root.localPosition=new Vector3(0,1.1f,stage+.32f);
        renderer=Root.GetComponent<SkinnedMeshRenderer>();
        Transform Bone(string name) => System.Array.Find(renderer.bones,t=>t.name==name);
        chest=Bone("Chest");
        chestRest=chest.localPosition;
        neck=Bone("Neck");
        head=Bone("Head");
        rightArm=Bone("RightArm");
        rightElbow=Bone("RightElbow");
        leftArm=Bone("LeftArm");
        leftElbow=Bone("LeftElbow");
        glasses=Bone("Glasses");
    }

    public void ToggleGlasses()
    {
        Shades=!Shades;
        glasses.localScale=Vector3.one*(Shades?1:.0001f);
    }

    public void SetPreview(bool enabled)
    {
        preview=enabled;
        if(!enabled && !Shades) ToggleGlasses();
    }

    public void Animate(float beat,float hype,float angle)
    {
        Root.localRotation=Quaternion.Euler(0,angle,0);
        float pulse=preview?0:Mathf.Sin(beat*2*Mathf.PI);
        float wave=preview?0:Mathf.Sin(beat*1.57f);
        float breath=preview?0:Mathf.Sin(beat*.72f);
        float now=Time.time;
        float dt=1-Mathf.Exp(-Time.deltaTime*14);
        float drive=preview?0:.45f+.55f*hype;
        nod=Mathf.Lerp(nod,drive*Mathf.Pow(1-Mathf.Repeat(beat,1),2),dt);
        lean=Mathf.Lerp(lean,drive*(.68f*wave+.32f*Mathf.Sin(beat*2.35f)),dt);
        chest.localPosition=chestRest+new Vector3(.028f*lean,.003f*Mathf.Sin(now*2.7f)-.025f*nod,.012f*nod);
        chest.localRotation=Quaternion.Euler(-2*wave-6*nod,6*breath+6*lean,4*lean);
        if(renderer.sharedMesh.blendShapeCount==2)
        {
            float cycle=Mathf.Repeat(now,7.83f);
            float blink=Mathf.Min(Mathf.Abs(cycle-2.27f),Mathf.Abs(cycle-6.86f));
            renderer.SetBlendShapeWeight(0,100*Mathf.Clamp01(1-blink/.094f));
            voice=Mathf.Lerp(voice,drive*Mathf.Max(0,Mathf.Sin(beat*12.566f)+.41f*Mathf.Sin(beat*19)),dt);
            renderer.SetBlendShapeWeight(1,Mathf.Min(88,voice*88));
        }
        neck.localRotation=Quaternion.Euler(-pulse*3,0,0);
        head.localRotation=Quaternion.Euler(-pulse*3-8*nod,7*wave+5*lean,2*breath+2*lean);
        rightArm.localRotation=Quaternion.Euler(preview?0:24+wave*3+nod*4,0,preview?0:8);
        rightElbow.localRotation=Quaternion.Euler(preview?0:-17,0,preview?0:-22+pulse*4);
        leftArm.localRotation=Quaternion.Euler(preview?0:28+wave*(22+hype*18),-5,preview?0:-22-lean*15);
        leftElbow.localRotation=Quaternion.Euler(preview?0:20+pulse*4,0,0);
        parameters.SetFloat("_Stage",preview?0:.72f+.24f*pulse);
        renderer.SetPropertyBlock(parameters);
    }
}

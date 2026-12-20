using UnityEngine;

internal sealed class StageRig
{
    public readonly Transform Root;
    readonly Transform chest, neck, head, rightArm, rightElbow, leftArm, leftElbow, glasses;
    readonly SkinnedMeshRenderer renderer;
    readonly MaterialPropertyBlock parameters=new MaterialPropertyBlock();
    bool preview;
    public bool Shades {get; private set;}=true;

    public StageRig(Transform parent,float stage,bool featured)
    {
        Root=Object.Instantiate(Resources.Load<GameObject>(featured?"People/StageArtist":"People/StageHost"),parent).transform;
        Root.localPosition=new Vector3(0,1.1f,stage+.32f);
        renderer=Root.GetComponent<SkinnedMeshRenderer>();
        Transform Bone(string name) => System.Array.Find(renderer.bones,t=>t.name==name);
        chest=Bone("Chest");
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
        chest.localRotation=Quaternion.Euler(-2*wave,6*breath,2*wave);
        neck.localRotation=Quaternion.Euler(-pulse*3,0,0);
        head.localRotation=Quaternion.Euler(-pulse*3,7*wave,2*breath);
        rightArm.localRotation=Quaternion.Euler(preview?0:24+wave*3,0,preview?0:8);
        rightElbow.localRotation=Quaternion.Euler(preview?0:-17,0,preview?0:-22+pulse*4);
        leftArm.localRotation=Quaternion.Euler(preview?0:28+wave*(22+hype*18),-5,preview?0:-22);
        leftElbow.localRotation=Quaternion.Euler(preview?0:20+pulse*4,0,0);
        parameters.SetFloat("_Stage",preview?0:.72f+.24f*pulse);
        renderer.SetPropertyBlock(parameters);
    }
}

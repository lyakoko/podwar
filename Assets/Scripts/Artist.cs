using UnityEngine;

public sealed partial class Club
{
    readonly StageRig stageRig;
    float turn;
    public bool Shades => stageRig.Shades;

    public void ShowPortrait(bool enabled)
    {
        turn=0;
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            if(!renderer.transform.IsChildOf(stageRig.Root)) renderer.enabled=!enabled;
        foreach(var light in root.GetComponentsInChildren<Light>(true))
            light.enabled=!enabled;
        stageRig.SetPreview(enabled);
    }

    public void Rotate(float degrees) => turn=Mathf.Clamp(turn+degrees,-95,95);
    public void ToggleShades() => stageRig.ToggleGlasses();
}

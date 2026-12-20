using UnityEditor;

internal sealed class HandImport : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if(assetPath=="Assets/Resources/People/LeftPalm.obj" || assetPath=="Assets/Resources/People/RightPalm.obj")
        {
            var model=(ModelImporter)assetImporter;
            model.isReadable=true;
            model.importNormals=ModelImporterNormals.Calculate;
            model.normalSmoothingAngle=115f;
        }
    }
}

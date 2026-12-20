using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

public static class WindowsBuild
{
    [MenuItem("Podwar/Build Windows")]
    public static void Build()
    {
        const string path="Assets/ConcertHDRP.asset";
        var pipeline=AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
        if(!pipeline){
            pipeline=ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
            AssetDatabase.CreateAsset(pipeline,path);
        }
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        PlayerSettings.companyName = "Podwar";
        PlayerSettings.productName = "ПОДШАР";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        StageModel.Import();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var root = new GameObject("Podwar").AddComponent<Tour>();
        root.lit = Shader.Find("HDRP/Lit");
        root.flat = Shader.Find("HDRP/Unlit");
        root.beam = Shader.Find("Podwar/LightShaft");
        root.audience=Shader.Find("Podwar/Audience");
        root.footprint=Shader.Find("Podwar/Footprint");
        root.sign=Shader.Find("Podwar/Sign");
        root.wallArt=Shader.Find("Podwar/TourWall");
        if (!root.wallArt || !root.sign || !root.footprint || !root.audience || !root.beam || !root.lit || !root.flat) throw new Exception("Missing HDRP shaders");
        EditorSceneManager.SaveScene(scene, "Assets/Club.unity");
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[]{"Assets/Club.unity"}, Environment.GetEnvironmentVariable("PODWAR_LIVE")=="1"?"BuildHDR/Podwar.exe":"Build/Podwar.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed");
    }
}

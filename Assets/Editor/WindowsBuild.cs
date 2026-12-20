using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class WindowsBuild
{
    [MenuItem("Podwar/Build Windows")]
    public static void Build()
    {
        const string pipelinePath = "Assets/ClubPipeline.asset";
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
        if (!pipeline)
        {
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, "Assets/ClubRenderer.asset");
            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            AssetDatabase.CreateAsset(pipeline, pipelinePath);
        }
        var data=AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/ClubRenderer.asset");
        data.postProcessData=AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
        EditorUtility.SetDirty(data);
        EditorUtility.SetDirty(pipeline);
        pipeline.supportsHDR=true;
        pipeline.msaaSampleCount=4;
        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = pipeline;
        PlayerSettings.companyName = "Podwar";
        PlayerSettings.productName = "ПОДШАР";
        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        StageModel.Import();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        var root = new GameObject("Podwar").AddComponent<Tour>();
        root.lit = Shader.Find("Universal Render Pipeline/Lit");
        root.flat = Shader.Find("Universal Render Pipeline/Unlit");
        root.beam = Shader.Find("Podwar/LightShaft");
        root.audience=Shader.Find("Podwar/Audience");
        root.footprint=Shader.Find("Podwar/Footprint");
        root.sign=Shader.Find("Podwar/Sign");
        if (!root.sign || !root.footprint || !root.audience || !root.beam || !root.lit || !root.flat) throw new Exception("Missing URP shaders");
        EditorSceneManager.SaveScene(scene, "Assets/Club.unity");
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[]{"Assets/Club.unity"}, Environment.GetEnvironmentVariable("PODWAR_LIVE")=="1"?"BuildLive/Podwar.exe":"Build/Podwar.exe",
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded) throw new Exception("Build failed");
    }
}

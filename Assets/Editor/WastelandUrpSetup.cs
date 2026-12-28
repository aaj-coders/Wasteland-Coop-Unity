using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Creates and assigns a real URP asset for the project on first Editor load.
// Safe to run repeatedly: existing project pipeline assets are preserved.
[InitializeOnLoad]
public static class WastelandUrpSetup
{
    const string Folder = "Assets/Settings";
    const string RendererPath = Folder + "/Wasteland_UniversalRenderer.asset";
    const string PipelinePath = Folder + "/Wasteland_MobileURP.asset";

    static WastelandUrpSetup()
    {
        EditorApplication.delayCall += EnsurePipeline;
    }

    [MenuItem("WASTELAND/Configure Mobile URP")]
    static void EnsurePipeline()
    {
        if (!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets", "Settings");

        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.name = "Wasteland Universal Renderer";
                AssetDatabase.CreateAsset(renderer, RendererPath);
            }

            pipeline = UniversalRenderPipelineAsset.Create(renderer);
            pipeline.name = "Wasteland Mobile URP";
            pipeline.renderScale = 0.9f;
            pipeline.shadowDistance = 45f;
            pipeline.shadowCascadeCount = 2;
            pipeline.useSRPBatcher = true;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }

        GraphicsSettings.defaultRenderPipeline = pipeline;
        QualitySettings.renderPipeline = null;
        EditorUtility.SetDirty(pipeline);
        AssetDatabase.SaveAssets();
        Debug.Log("WASTELAND: Mobile URP pipeline is assigned.");
    }
}

using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Authoritative URP asset creator. The hand-written YAML in Assets/Settings/
/// is best-effort: the UniversalRendererData script GUID cannot be verified
/// without a Unity install, and URP 14 renamed ForwardRendererData to
/// UniversalRendererData. If Unity reports either Settings asset as broken,
/// run: Desi Drift &gt; Create URP Assets
/// Then assign Assets/Settings/UniversalRenderPipelineAsset.asset in
/// Project Settings &gt; Graphics &gt; Scriptable Render Pipeline Settings.
/// </summary>
public static class CreateUrpAssets
{
    [MenuItem("Desi Drift/Create URP Assets (if hand-written YAML failed)")]
    public static void CreateAssets()
    {
        var rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
        AssetDatabase.CreateAsset(rendererData, "Assets/Settings/UniversalRenderer.asset");
        var pipeline = ScriptableObject.CreateInstance<UniversalRenderPipelineAsset>();
        AssetDatabase.CreateAsset(pipeline, "Assets/Settings/UniversalRenderPipelineAsset.asset");
        var so = new SerializedObject(pipeline);
        var list = so.FindProperty("m_RendererDataList");
        list.arraySize = 1;
        list.GetArrayElementAtIndex(0).objectReferenceValue = rendererData;
        so.ApplyModifiedProperties();
        GraphicsSettings.renderPipelineAsset = pipeline;
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[CreateUrpAssets] URP assets created and assigned as the active render pipeline.");
    }
}

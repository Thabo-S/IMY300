#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class Level2LightingBakeTool
{
    private const string ScenePath = "Assets/Levels/Level 2/Level 2.unity";

    [MenuItem("Tools/Lighting/Clear and Bake Level 2")]
    public static void ClearAndBakeLevel2()
    {
        Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        Lightmapping.giWorkflowMode = Lightmapping.GIWorkflowMode.OnDemand;
        Lightmapping.Clear();
        Lightmapping.ClearLightingDataAsset();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();

        Debug.Log("Cleared Level 2 baked lighting data. Starting a fresh lighting bake.");
        if (!Lightmapping.Bake())
            throw new System.Exception("Level 2 lighting bake did not complete successfully.");

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Level 2 lighting bake completed and the scene was saved.");
    }
}
#endif

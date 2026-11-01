using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Saved opt-in assessment cheats configured by the three Main Menu toggles.</summary>
public static class AssessmentCheats
{
    private const string UnlockLevelsKey = "assessment.cheats.unlockAllLevels";
    private const string UnlockStoreKey = "assessment.cheats.unlockAllStoreItems";
    private const string InvincibleKey = "assessment.cheats.invincible";

    public static bool AllLevelsUnlocked => PlayerPrefs.GetInt(UnlockLevelsKey, 0) == 1;
    public static bool AllStoreItemsUnlocked => PlayerPrefs.GetInt(UnlockStoreKey, 0) == 1;
    public static bool Invincible => PlayerPrefs.GetInt(InvincibleKey, 0) == 1;
    public static bool Enabled => AllLevelsUnlocked || AllStoreItemsUnlocked || Invincible;

    public static void SetAllLevelsUnlocked(bool enabled) => Set(UnlockLevelsKey, enabled);
    public static void SetAllStoreItemsUnlocked(bool enabled) => Set(UnlockStoreKey, enabled);
    public static void SetInvincible(bool enabled) => Set(InvincibleKey, enabled);

    private static void Set(string key, bool enabled)
    {
        PlayerPrefs.SetInt(key, enabled ? 1 : 0);
        PlayerPrefs.Save();
    }
}

/// <summary>Connects the pre-authored Cheats tab to the existing settings tabs.</summary>
public class AssessmentCheatsRuntime : MonoBehaviour
{
    private static AssessmentCheatsRuntime instance;
    private SettingsTabController installedController;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        new GameObject("AssessmentCheatsRuntime").AddComponent<AssessmentCheatsRuntime>();
    }

    private void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
    private void Start() => TryRegisterTab();

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        installedController = null;
        TryRegisterTab();
    }

    private void TryRegisterTab()
    {
        Scene activeScene = SceneManager.GetActiveScene();
        if (activeScene.name != "Main Menu") return;
        foreach (SettingsTabController controller in Resources.FindObjectsOfTypeAll<SettingsTabController>())
        {
            if (controller == null || controller.gameObject.scene != activeScene) continue;
            if (installedController == controller) return;
            Transform root = controller.transform.root;
            Transform tabTransform = FindChild(root, "Cheats");
            Transform panel = FindChild(root, "CheatsPanel");
            Button tab = tabTransform != null ? tabTransform.GetComponent<Button>() : null;
            if (tab == null || panel == null) return;
            controller.RegisterTab(tab, panel.gameObject);
            installedController = controller;
            return;
        }
    }

    private static Transform FindChild(Transform root, string objectName)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == objectName) return child;
        return null;
    }
}

#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class AssessmentCheatsPanelBuilder
{
    private const string PrefabPath = "Assets/Levels/Main Menu/Canvas.prefab";

    static AssessmentCheatsPanelBuilder()
    {
        EditorApplication.delayCall += BuildIfNeeded;
    }

    private static void BuildIfNeeded()
    {
        GameObject contents = PrefabUtility.LoadPrefabContents(PrefabPath);
        bool done;
        try { done = Find(contents.transform, "Cheat_AllLevels") != null; }
        finally { PrefabUtility.UnloadPrefabContents(contents); }
        if (!done) Build();
    }

    [MenuItem("Tools/Assessment Cheats/Build Static Checkboxes")]
    public static void Build()
    {
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform panel = Find(root.transform, "CheatsPanel");
            Transform cheatsTab = Find(root.transform, "Cheats");
            if (panel == null || cheatsTab == null) throw new System.InvalidOperationException("Cheats tab or panel was not found in the Canvas prefab.");
            TMP_Text template = cheatsTab.GetComponentInChildren<TMP_Text>(true);
            foreach (Transform child in panel) Object.DestroyImmediate(child.gameObject);
            var controller = panel.GetComponent<AssessmentCheatsPanelController>();
            if (controller == null) controller = panel.gameObject.AddComponent<AssessmentCheatsPanelController>();

            GameObject content = new GameObject("CheatsContent", typeof(RectTransform), typeof(VerticalLayoutGroup));
            content.transform.SetParent(panel, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = Vector2.zero;
            contentRect.anchorMax = Vector2.one;
            contentRect.offsetMin = new Vector2(100f, 65f);
            contentRect.offsetMax = new Vector2(-100f, -65f);
            VerticalLayoutGroup layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 22f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;

            AddToggle(content.transform, "Cheat_AllLevels", "Unlock All Levels", template);
            AddToggle(content.transform, "Cheat_AllStoreItems", "Unlock All Store Items", template);
            AddToggle(content.transform, "Cheat_Invincible", "Invincible", template);
            EditorUtility.SetDirty(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            AssetDatabase.SaveAssets();
            Debug.Log("Built the three static Cheats checkboxes in the Main Menu Canvas prefab.");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    private static void AddToggle(Transform parent, string objectName, string labelText, TMP_Text template)
    {
        GameObject row = new GameObject(objectName, typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(LayoutElement));
        row.transform.SetParent(parent, false);
        LayoutElement rowLayout = row.GetComponent<LayoutElement>();
        rowLayout.minHeight = 72f;
        rowLayout.preferredHeight = 72f;
        HorizontalLayoutGroup rowGroup = row.GetComponent<HorizontalLayoutGroup>();
        rowGroup.spacing = 20f;
        rowGroup.childAlignment = TextAnchor.MiddleCenter;
        rowGroup.childControlWidth = false;
        rowGroup.childControlHeight = false;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;

        GameObject box = new GameObject("Checkbox", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Toggle), typeof(LayoutElement));
        box.transform.SetParent(row.transform, false);
        RectTransform boxRect = box.GetComponent<RectTransform>();
        boxRect.sizeDelta = new Vector2(42f, 42f);
        LayoutElement boxLayout = box.GetComponent<LayoutElement>();
        boxLayout.minWidth = boxLayout.preferredWidth = 42f;
        boxLayout.minHeight = boxLayout.preferredHeight = 42f;
        Image background = box.GetComponent<Image>();
        background.color = new Color32(255, 255, 255, 255);

        GameObject check = new GameObject("Checkmark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        check.transform.SetParent(box.transform, false);
        RectTransform checkRect = check.GetComponent<RectTransform>();
        checkRect.anchorMin = new Vector2(0.2f, 0.2f);
        checkRect.anchorMax = new Vector2(0.8f, 0.8f);
        checkRect.offsetMin = checkRect.offsetMax = Vector2.zero;
        Image checkImage = check.GetComponent<Image>();
        checkImage.color = new Color32(255, 166, 46, 255);
        Toggle toggle = box.GetComponent<Toggle>();
        toggle.targetGraphic = background;
        toggle.graphic = checkImage;
        toggle.isOn = false;
        ColorBlock colors = toggle.colors;
        colors.normalColor = new Color32(255, 255, 255, 255);
        colors.highlightedColor = new Color32(240, 240, 240, 255);
        colors.pressedColor = new Color32(220, 220, 220, 255);
        toggle.colors = colors;

        GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI), typeof(LayoutElement));
        labelObject.transform.SetParent(row.transform, false);
        LayoutElement labelLayout = labelObject.GetComponent<LayoutElement>();
        labelLayout.minWidth = 520f;
        labelLayout.preferredWidth = 520f;
        labelLayout.minHeight = labelLayout.preferredHeight = 52f;
        TMP_Text label = labelObject.GetComponent<TMP_Text>();
        if (template != null)
        {
            label.font = template.font;
            label.fontSharedMaterial = template.fontSharedMaterial;
            label.fontSize = template.fontSize > 0 ? template.fontSize : 32f;
            label.color = Color.white;
            label.fontStyle = template.fontStyle;
        }
        else label.fontSize = 32f;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.text = labelText;
        label.raycastTarget = false;
    }

    private static Transform Find(Transform root, string name)
    {
        foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
            if (child.name == name) return child;
        return null;
    }
}
#endif



using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class SettingsTabController : MonoBehaviour
{
    [System.Serializable]
    public class Tab
    {
        public Button button;
        public GameObject panel;
    }

    [Header("Tabs")]
    [SerializeField] private List<Tab> tabs = new List<Tab>();

    [Header("Colors")]
    [SerializeField] private Color normalColor = new Color32(0x94, 0x6A, 0x00, 0xFF);   // Gold inactive tabs
    [SerializeField] private Color selectedColor = new Color32(0xB8, 0xE6, 0xFF, 0xFF); // Light blue selected tab

    [Header("Default")]
    [SerializeField] private int defaultTabIndex = 0;

    private int selectedIndex = -1;

    private void Awake()
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            if (tabs[i].button == null) continue;
            ConfigureButton(tabs[i].button);
            tabs[i].button.onClick.AddListener(() => SelectTab(index));
        }
    }

    private void OnEnable()
    {
        SelectTab(defaultTabIndex);
    }

    public int TabCount => tabs.Count;

    public Button GetTabButton(int index) => index >= 0 && index < tabs.Count ? tabs[index].button : null;
    public GameObject GetTabPanel(int index) => index >= 0 && index < tabs.Count ? tabs[index].panel : null;

    public void RegisterTab(Button button, GameObject panel)
    {
        if (button == null || panel == null) return;
        foreach (Tab existing in tabs)
            if (existing.button == button || existing.panel == panel) return;

        ConfigureButton(button);
        int index = tabs.Count;
        tabs.Add(new Tab { button = button, panel = panel });
        button.onClick.AddListener(() => SelectTab(index));

        if (selectedIndex >= 0)
            SelectTab(selectedIndex);
        else
        {
            panel.SetActive(false);
            SetButtonColor(button, normalColor);
        }
    }

    public void SelectTab(int index)
    {
        if (index < 0 || index >= tabs.Count) return;
        selectedIndex = index;
        for (int i = 0; i < tabs.Count; i++)
        {
            bool isSelected = i == selectedIndex;
            if (tabs[i].panel != null) tabs[i].panel.SetActive(isSelected);
            if (tabs[i].button != null)
            {
                ConfigureButton(tabs[i].button);
                SetButtonColor(tabs[i].button, isSelected ? selectedColor : normalColor);
            }
        }
    }

    private void ConfigureButton(Button button)
    {
        // Button tint/selection states were overriding the tab colors differently per button.
        button.transition = Selectable.Transition.None;
    }

    private static void SetButtonColor(Button button, Color color)
    {
        Graphic graphic = button.targetGraphic != null ? button.targetGraphic : button.GetComponent<Image>();
        if (graphic != null) graphic.color = color;
    }
}

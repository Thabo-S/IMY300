using UnityEngine;
using UnityEngine.UI;

/// <summary>Connects the authored Main Menu toggles to saved cheat settings.</summary>
public class AssessmentCheatsPanelController : MonoBehaviour
{
    [SerializeField] private Toggle unlockLevelsToggle;
    [SerializeField] private Toggle unlockStoreToggle;
    [SerializeField] private Toggle invincibleToggle;

    private void Awake()
    {
        if (unlockLevelsToggle == null) unlockLevelsToggle = FindToggle("Cheat_AllLevels");
        if (unlockStoreToggle == null) unlockStoreToggle = FindToggle("Cheat_AllStoreItems");
        if (invincibleToggle == null) invincibleToggle = FindToggle("Cheat_Invincible");
        Bind(unlockLevelsToggle, AssessmentCheats.AllLevelsUnlocked, AssessmentCheats.SetAllLevelsUnlocked);
        Bind(unlockStoreToggle, AssessmentCheats.AllStoreItemsUnlocked, AssessmentCheats.SetAllStoreItemsUnlocked);
        Bind(invincibleToggle, AssessmentCheats.Invincible, AssessmentCheats.SetInvincible);
    }

    private Toggle FindToggle(string objectName)
    {
        Transform found = transform.Find("CheatsContent/" + objectName);
        return found != null ? found.GetComponent<Toggle>() : null;
    }

    private static void Bind(Toggle toggle, bool value, UnityEngine.Events.UnityAction<bool> changed)
    {
        if (toggle == null)
        {
            Debug.LogError("A required Cheats checkbox is missing from the Main Menu Cheats panel.");
            return;
        }
        toggle.SetIsOnWithoutNotify(value);
        toggle.onValueChanged.RemoveListener(changed);
        toggle.onValueChanged.AddListener(changed);
    }
}

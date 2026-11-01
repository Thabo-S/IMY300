using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering.PostProcessing;
using UnityEngine.UI;
using TMPro;

public class Player : MonoBehaviour
{
    public static Player Instance { get; private set; }

    private static AudioClip cachedDamageClip;
    private static AudioClip cachedDeathClip;

    public TextMeshProUGUI interactionTextUI;

    [Header("Health Variables")]
    public Slider HealthBarSlider;
    public float MaxHealth = 100;
    public float PlayerHealth;
    public Gradient gradient;
    public Image fill;
    public GameObject deathUI;

    [Header("Stamina Variables")]
    public Slider staminaBarSlider;
    public float MaxStamina = 100;
    public float PlayerStamina;
    public Image staminaFill;

    [Header("Stamina Settings")]
    [Tooltip("Stamina drained per second while sprinting normally (100 / this = seconds to empty).")]
    public float staminaDrainRate = 20f; // ~5s to empty
    [Tooltip("Multiplier applied to drain rate while ANY guard currently sees the player.")]
    public float detectedDrainMultiplier = 1.75f;
    [Tooltip("Stamina regained per second while not sprinting.")]
    public float staminaRegenRate = 12.5f; // ~8s to refill from empty
    [Tooltip("Delay after releasing sprint before regen starts.")]
    public float regenDelay = 1f;
    [Tooltip("Speed multiplier applied when stamina is empty (0.7 = 70% of normal move speed, not a hard walk-lock).")]
    public float emptyStaminaSpeedMultiplier = 0.7f;
    [Tooltip("Extra stamina lost per hit taken - punishes getting shot while fleeing.")]
    public float damageStaminaPenalty = 15f;

    private float regenTimer = 0f;
    public bool IsSprinting { get; private set; }
    public float SpeedMultiplier { get; private set; } = 1f;

    [Header("Footstep Audio")]
    public AudioSource footstepAudioScource;
    public AudioClip footstepClip;

    [Header("Interaction Sound")]
    public AudioSource interaction;
    [SerializeField] private float minPitch = 0.9f;
    [SerializeField] private float maxPitch = 1.1f;

    [Header("Damage Audio")]
    public AudioSource damageAudioSource;
    private AudioClip damageClip;
    private AudioClip deathClip;

    [Header("Toggle Controls")]
    [SerializeField] private GameObject ControlsPanel;
    [SerializeField] private GameObject ObjectivesPanel;

    [Header("Damage Overlay")]
    public Image damageOverlay;
    public float flashInAlpha = 0.5f;
    public float flashInTime = 1f;
    public float fadeOutTime = 1f;

    private Coroutine damageFlashCoroutine;

        private PlayerMovement playerMovement;
    private PlayerLookAround playerLookAround;
    private InputMananger inputMananger;
    private TutorialManager cachedTutorialManager;
    // Performance: Cache guard sight detection to avoid raycasts every frame

    private bool isDead;
    private bool isTemporarilyInvulnerable;
    private Coroutine invulnerabilityRoutine;

    [Header("Death Sequence")]
    public float deathScreenDelay = 1.5f;
    public float deathFadeTime = 0.6f;
    private bool tutorialStep5Shown;
    private bool tutorialStep6Shown;
    private float sightCheckCooldown = 0.1f;  // Check sight every 100ms instead of every frame
    private float sightCheckTimer = 0f;
    private bool cachedIsDetected = false;

    private Camera cam;
    public List<Slot> hotbarSlots;

    private GameObject currentHighlightedItem;
    private GameObject currentHighlightedDoor;

    public float pickUpRange = 3f;

    [Tooltip("Radius of the SphereCast used for item/door detection.")]
    public float detectionSphereRadius = 0.4f;

    [Header("Navigation Buttons")]
    public Button PauseMenuRestart;
    public Button PauseMenuLobby; 
    public Button DeathUILobby; 
    public Button DeathUILRestart; 
    public Button DeathUIStore;


    //================= List Of PlayerPrefs ===================
    // LevelIndex : Used to determine game level
    // currentLevelPrefKey : Used for the currentlevel being played
    // MobDebtRemaining : Used for debt being owed
    // PlayerCurrency : Used for how much a player has
    // BestMoney : Most loot collectied in a run
    // FastestTime : Fastest time to complete a level
    //=========================================================

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        // LevelIndex stores the highest unlocked level; level 5 is index 5.
        if (AssessmentCheats.AllLevelsUnlocked)
        {
            PlayerPrefs.SetInt("LevelIndex", 5);
            PlayerPrefs.Save();
        }

        cam = Camera.main;

        PlayerHealth = MaxHealth;

        HealthBarSlider.maxValue = MaxHealth;

        HealthBarSlider.value = MaxHealth;

        fill.color = gradient.Evaluate(1f);

        PlayerStamina = MaxStamina;

        if (staminaBarSlider != null)
        {
            staminaBarSlider.maxValue = MaxStamina;
            staminaBarSlider.value = MaxStamina;
        }
        AudioSource[] audioSources = GetComponents<AudioSource>();

        if (audioSources.Length >= 3)
        {
            footstepAudioScource = audioSources[0];
            interaction = audioSources[1];
            damageAudioSource = audioSources[2];
        }
        else
        {
            Debug.LogError($"[Player] Expected 3 AudioSource components (footstep, interaction, damage) " +
                            $"but found {audioSources.Length}. Add AudioSource components until there are 3, " +
                            $"in that order, in the Inspector.");
        }

        hotbarSlots = FindAnyObjectByType<Inventory>().hotbarSlots;

        playerMovement = GetComponent<PlayerMovement>();

        playerLookAround = GetComponent<PlayerLookAround>();

        inputMananger = GetComponent<InputMananger>();

        //deathUI = GameObject.FindGameObjectWithTag("DeathUI");

        if (cachedDamageClip == null)
                    cachedDamageClip = Resources.Load<AudioClip>("Audio/SFX/PlayerAudio/damage_grunt_male");
                damageClip = cachedDamageClip;

        if (cachedDeathClip == null)
                    cachedDeathClip = Resources.Load<AudioClip>("Audio/SFX/PlayerAudio/death_groan_male");
                deathClip = cachedDeathClip;

        cachedTutorialManager = Object.FindAnyObjectByType<TutorialManager>();

        WireNavigationButtons();
    }

    void Update()
    {
        if (!QteState.IsActive)
            PerformContinuousDetection();
        UpdateStamina();

        if (Input.GetKeyDown(KeyCode.H) && !PauseMenu.isGamePause && !QteState.IsActive)
        {
            ControlsPanel.SetActive(!ControlsPanel.activeSelf);
        }

        if (Input.GetKeyDown(KeyCode.T) && !PauseMenu.isGamePause && !QteState.IsActive)
        {
            ObjectivesPanel.SetActive(!ObjectivesPanel.activeSelf);
        }
    }

    public bool CloseOpenPanels()
    {
        bool closedAny = false;

        if (ControlsPanel != null && ControlsPanel.activeSelf)
        {
            ControlsPanel.SetActive(false);
            closedAny = true;
        }

        if (ObjectivesPanel != null && ObjectivesPanel.activeSelf)
        {
            ObjectivesPanel.SetActive(false);
            closedAny = true;
        }

        return closedAny;
    }

    private void WireNavigationButtons()
    {
        BindButton(PauseMenuRestart, bridge => bridge.RestartLevel());
        BindButton(PauseMenuLobby, bridge => bridge.GoToLobby());
        BindButton(DeathUILobby, bridge => bridge.GoToLobby());
        BindButton(DeathUILRestart, bridge => bridge.RestartLevel());
        BindButton(DeathUIStore, bridge => bridge.GoToStore());
    }

    private void BindButton(Button button, System.Action<SceneButtonBridge> action)
    {
        if (button == null) return;

        SceneButtonBridge bridge = button.GetComponent<SceneButtonBridge>();
        if (bridge == null)
            bridge = button.gameObject.AddComponent<SceneButtonBridge>();

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => action(bridge));
    }
    //public void TakeDamage(int damage)
    //{
    //    if (isDead) return;

    //    PlayerHealth -= damage;

    //    HealthBarSlider.value = PlayerHealth;

    //    fill.color = gradient.Evaluate(HealthBarSlider.normalizedValue);

    //    Debug.Log("Player took damage: " + PlayerHealth);

    //    AudioClip clipToPlay = (PlayerHealth > 0) ? damageClip : deathClip;

    //    if (damageAudioSource != null && clipToPlay != null)
    //    {
    //        damageAudioSource.PlayOneShot(clipToPlay);
    //    }

    //    PlayerStamina = Mathf.Clamp(PlayerStamina - damageStaminaPenalty, 0f, MaxStamina);
    //    UpdateStaminaUI();

    //    if (damageOverlay != null)
    //    {
    //        if (damageFlashCoroutine != null)
    //            StopCoroutine(damageFlashCoroutine);

    //        damageFlashCoroutine = StartCoroutine(DamageFlash());
    //    }

    //            if (PlayerPrefs.GetInt("currentLevelPrefKey") == 0 && PlayerHealth < 60)
    //    {
    //        if (cachedTutorialManager != null)
    //            cachedTutorialManager.StartStep5();
    //    }

    //    if (PlayerHealth <= 0)
    //    {
    //        deathUI.SetActive(true);

    //        if (playerMovement != null) playerMovement.enabled = false;

    //        if (playerLookAround != null) playerLookAround.enabled = false;

    //        if (inputMananger != null) inputMananger.enabled = false;

    //                    if (CursorManager.instance != null) CursorManager.instance.UnlockCursor();

    //        foreach (Guard guard in Guard.AllGuards)
    //        {
    //            if (guard != null)
    //            {
    //                guard.gameObject.SetActive(false);
    //            }
    //        }

    //        AudioSource[] allPlayerAudio = GetComponents<AudioSource>();
    //        foreach (AudioSource source in allPlayerAudio)
    //        {
    //            source.Stop();
    //            source.enabled = false;
    //        }
    //    }
    //}

    public void ApplyTemporaryInvulnerability(float duration)
    {
        if (duration <= 0f)
            return;

        if (invulnerabilityRoutine != null)
            StopCoroutine(invulnerabilityRoutine);

        invulnerabilityRoutine = StartCoroutine(TemporaryInvulnerabilityRoutine(duration));
    }

    private IEnumerator TemporaryInvulnerabilityRoutine(float duration)
    {
        isTemporarilyInvulnerable = true;
        yield return new WaitForSeconds(duration);
        isTemporarilyInvulnerable = false;
        invulnerabilityRoutine = null;
    }
    public void TakeDamage(int damage)
    {
        if (isDead || isTemporarilyInvulnerable || AssessmentCheats.Invincible) return;

        PlayerHealth -= damage;

        HealthBarSlider.value = PlayerHealth;

        fill.color = gradient.Evaluate(HealthBarSlider.normalizedValue);

        Debug.Log("Player took damage: " + PlayerHealth);

        AudioClip clipToPlay = (PlayerHealth > 0) ? damageClip : deathClip;

        if (damageAudioSource != null && clipToPlay != null)
        {
            damageAudioSource.PlayOneShot(clipToPlay);
        }

        PlayerStamina = Mathf.Clamp(PlayerStamina - damageStaminaPenalty, 0f, MaxStamina);
        UpdateStaminaUI();

        if (damageOverlay != null)
        {
            if (damageFlashCoroutine != null)
                StopCoroutine(damageFlashCoroutine);

            damageFlashCoroutine = StartCoroutine(DamageFlash());
        }

        // Tutorial step 5 only shows once, and never on the killing blow
        if (!tutorialStep5Shown && PlayerHealth > 0 && PlayerPrefs.GetInt("currentLevelPrefKey") == 0 && PlayerHealth < 60)
        {
            if (cachedTutorialManager != null)
            {
                tutorialStep5Shown = true;
                cachedTutorialManager.StartStep5();
            }
        }

        if (PlayerHealth <= 0 && !isDead)
        {
            isDead = true;
            StartCoroutine(DeathSequence());
        }
    }

    private IEnumerator DeathSequence()
    {
        if (playerMovement != null) playerMovement.enabled = false;
        if (playerLookAround != null) playerLookAround.enabled = false;
        if (inputMananger != null) inputMananger.enabled = false;

        yield return new WaitForSecondsRealtime(deathScreenDelay);

        if (CursorManager.instance != null) CursorManager.instance.UnlockCursor();

        foreach (Guard guard in Guard.AllGuards)
        {
            if (guard != null)
            {
                guard.gameObject.SetActive(false);
            }
        }

        AudioSource[] allPlayerAudio = GetComponents<AudioSource>();
        foreach (AudioSource source in allPlayerAudio)
        {
            source.Stop();
            source.enabled = false;
        }

        if (deathUI != null)
        {
            CanvasGroup group = deathUI.GetComponent<CanvasGroup>();
            if (group == null) group = deathUI.AddComponent<CanvasGroup>();

            group.alpha = 0f;
            deathUI.SetActive(true);

            float t = 0f;
            while (t < deathFadeTime)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(t / deathFadeTime);
                yield return null;
            }

            group.alpha = 1f;
        }
    }

    //public void RecoupHealth(int increaseHealtj)
    //{
    //    PlayerHealth += increaseHealtj;

    //    if (PlayerHealth > 100)
    //        PlayerHealth = 100;

    //    HealthBarSlider.value = PlayerHealth;

    //    fill.color = gradient.Evaluate(HealthBarSlider.normalizedValue);

    //    Debug.Log("Player health increased: " + PlayerHealth);

    //            if (PlayerPrefs.GetInt("currentLevelPrefKey", 0) == 0)
    //    {
    //        if (cachedTutorialManager != null)
    //            cachedTutorialManager.StartStep6();
    //    }
    //}

    public void RecoupHealth(int increaseHealtj)
    {
        PlayerHealth += increaseHealtj;

        if (PlayerHealth > 100)
            PlayerHealth = 100;

        HealthBarSlider.value = PlayerHealth;

        fill.color = gradient.Evaluate(HealthBarSlider.normalizedValue);

        Debug.Log("Player health increased: " + PlayerHealth);

        // Tutorial step 6 (keypad) only starts once, not on every heal
        if (!tutorialStep6Shown && PlayerPrefs.GetInt("currentLevelPrefKey", 0) == 0)
        {
            if (cachedTutorialManager != null)
            {
                tutorialStep6Shown = true;
                cachedTutorialManager.StartStep6();
            }
        }
    }

    private IEnumerator DamageFlash()
    {
        Color c = damageOverlay.color;

        c.a = flashInAlpha;
        damageOverlay.color = c;

        float elapsed = 0f;
        while (elapsed < fadeOutTime)
        {
            elapsed += Time.deltaTime;
            c.a = Mathf.Lerp(flashInAlpha, 0f, elapsed / fadeOutTime);
            damageOverlay.color = c;
            yield return null;
        }

        c.a = 0f;
        damageOverlay.color = c;
    }

    public void OnFootstep()
    {
        footstepAudioScource.pitch = Random.Range(minPitch, maxPitch);
        footstepAudioScource.PlayOneShot(footstepClip);
    }

    public void Heal(float amount)
    {
        PlayerHealth = Mathf.Clamp(PlayerHealth + amount, 0, MaxHealth);

        HealthBarSlider.value = PlayerHealth;

        fill.color = gradient.Evaluate(HealthBarSlider.normalizedValue);

        Debug.Log("Player healed: " + PlayerHealth);
    }

    public void PlaytInteraction()
    {
        interaction.pitch = UnityEngine.Random.Range(minPitch, maxPitch);
        interaction.Play();
    }

    // ---------------- STAMINA ----------------

    /// <summary>
    /// Checked every frame - true if ANY guard currently has direct sight
    /// of the player, regardless of state (Patrol spotting, Attack, etc.).
    /// </summary>
        private bool IsSeenByAnyGuard()
    {
        Vector3 playerPos = transform.position;
        foreach (Guard g in Guard.AllGuards)
        {
            if (g == null) continue;
            
            // Quick distance check BEFORE expensive raycast to skip far guards
            float distance = Vector3.Distance(g.transform.position, playerPos);
            if (distance > g.sightDistance) continue;  // Skip guards outside sight range
            
            if (g.CanSeePlayer()) return true;
        }
        return false;
    }

        private void UpdateStamina()
    {
        bool sprintKeyHeld = Input.GetKey(KeyCode.LeftShift);
        
        // Performance optimization: Only recheck sight every 0.1 seconds instead of every frame
        // Reduces raycasts from 60/sec to 10/sec (~83% reduction)
        sightCheckTimer -= Time.deltaTime;
        if (sightCheckTimer <= 0f)
        {
            cachedIsDetected = IsSeenByAnyGuard();
            sightCheckTimer = sightCheckCooldown;
        }
        
        bool detected = cachedIsDetected;

        bool currentlyCrouching = playerMovement != null && playerMovement.isCrouching;

        if (sprintKeyHeld && !currentlyCrouching && PlayerStamina > 0f)
        {
            IsSprinting = true;

            float drain = staminaDrainRate * (detected ? detectedDrainMultiplier : 1f);
            PlayerStamina = Mathf.Clamp(PlayerStamina - drain * Time.deltaTime, 0f, MaxStamina);

            regenTimer = regenDelay; // reset regen delay while actively sprinting
        }
        else
        {
            IsSprinting = false;

            if (regenTimer > 0f)
            {
                regenTimer -= Time.deltaTime;
            }
            else
            {
                PlayerStamina = Mathf.Clamp(PlayerStamina + staminaRegenRate * Time.deltaTime, 0f, MaxStamina);
            }
        }

        SpeedMultiplier = PlayerStamina <= 0f ? emptyStaminaSpeedMultiplier : 1f;

        UpdateStaminaUI();
    }
    private void UpdateStaminaUI()
    {
        if (staminaBarSlider != null)
            staminaBarSlider.value = PlayerStamina;

        if (staminaFill != null)
            staminaFill.fillAmount = PlayerStamina / MaxStamina;
    }

    // ====================== DO NOT TOUCH ======================
    // ==========================================================
    // ======== ONLY REFERENCE THE CODE ,DON'T MODIFY ===========

    private void PerformContinuousDetection()
    {
        RaycastHit hit;

        Debug.DrawRay(cam.transform.position, cam.transform.forward * pickUpRange, Color.red);

        if (Physics.Raycast(cam.transform.position, cam.transform.forward, out hit, pickUpRange))
        {
            GameObject hitObject = hit.transform.gameObject;
            float distance = hit.distance;

                        if (hitObject.CompareTag("Door"))
            {
                if (hitObject != currentHighlightedDoor)
                {
                    interactionTextUI.text = "[E] Open Door";
                    ClearDoorHighlight();
                    currentHighlightedDoor = hitObject;
                    ApplyDoorHighlight(currentHighlightedDoor);
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    doorMovement doorScript = hitObject.GetComponent<doorMovement>();
                    if (doorScript != null)
                        doorScript.ToggleDoor();
                }
            }
                        else if (hitObject.CompareTag("Door_Keycard"))
            {
                if (hitObject != currentHighlightedDoor)
                {
                    interactionTextUI.text = "[E] Use Keycard";
                    ClearDoorHighlight();
                    currentHighlightedDoor = hitObject;
                    ApplyDoorHighlight(currentHighlightedDoor);
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    bool hasKeycard = false;

                    foreach (Slot item in hotbarSlots)
                    {
                        if (item != null && item.heldItem != null && item.heldItem.itemName == "Keycard")
                        {
                            hasKeycard = true;
                            break;
                        }
                    }

                    if (hasKeycard)
                    {
                        doorMovement doorScript = hitObject.GetComponent<doorMovement>();
                        if (doorScript != null)
                        {
                            doorScript.ToggleKeycardDoor();
                            doorScript.RemoveKeycardRequirement();

                                                    RemoveKeycardFromSlots();

                            Debug.Log("KEYCARD found — opening door");
                        }
                    }
                    else
                    {
                        doorMovement doorScript = hitObject.GetComponent<doorMovement>();
                        if (doorScript != null)
                            doorScript.showErrorMessage();
                    }
                }
            }
            else if (hitObject.CompareTag("KeyPad"))
            {
                if (hitObject != currentHighlightedDoor)
                {
                    interactionTextUI.text = "[E] Hack Keypad";
                    ClearItemHighlight();
                    currentHighlightedDoor = hitObject;
                    ApplyItemHighlight(currentHighlightedDoor);
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    KeypadDoorInteractable keypadInteractable = hitObject.GetComponent<KeypadDoorInteractable>();



                    if (keypadInteractable != null)
                    {
                        keypadInteractable.Interact();
                    }
                }
            }
            else if (hitObject.CompareTag("LockedDoor"))
            {
                if (hitObject != currentHighlightedDoor)
                {
                    interactionTextUI.text = "[E] Pick Lock";
                    ClearItemHighlight();
                    currentHighlightedDoor = hitObject;
                    ApplyItemHighlight(currentHighlightedDoor);
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    LockDoorQte doorQte = hitObject.GetComponent<LockDoorQte>();

                    if (doorQte != null)
                    {
                        doorQte.StartQte();
                        Debug.Log("[Player] Starting lock QTE.");
                    }
                }
            }
            else if (hitObject.CompareTag("Lever"))
            {
                if (hitObject != currentHighlightedDoor)
                {
                    interactionTextUI.text = "[E] Disable Security";
                    ClearItemHighlight();
                    currentHighlightedDoor = hitObject;
                    ApplyItemHighlight(currentHighlightedDoor);
                }

                if (Input.GetKeyDown(KeyCode.E))
                {
                    hitObject.GetComponent<laser_security_switch>().ToggleSwitch();
                }
            }
            else if (hitObject.GetComponentInParent<Item>() != null)
            {
                Item item = hitObject.GetComponentInParent<Item>();

                if (hitObject != currentHighlightedDoor)
                {
                    ClearDoorHighlight();
                    currentHighlightedDoor = hitObject;
                    ApplyDoorHighlight(currentHighlightedDoor);
                }

                if (hitObject.CompareTag("Cash"))
                {
                    interactionTextUI.text = "[E] Pick up Cash $1 000";
                }
                else
                { 
                    string cleanName = item.name.Split('(')[0].Trim();
                    interactionTextUI.text = "[E] Pick up " + cleanName;
                }

                Inventory.instance.SetLookedAtItem(item);

                if (Input.GetKeyDown(KeyCode.E))
                {
                    Inventory.instance.TryPickupItem();
                }
            }
            else if (currentHighlightedDoor != null)
            {
                interactionTextUI.text = "";
                ClearDoorHighlight();
            }
        }
        else
        {
            interactionTextUI.text = "";
            ClearItemHighlight();
            ClearDoorHighlight();
        }
    }

    private void RemoveKeycardFromSlots()
    {
        foreach (Slot item in hotbarSlots)
        {
            if (item != null && item.heldItem != null && item.heldItem.itemName == "Keycard")
            {
                item.RemoveAmount(1);

                GameObject inventory = GameObject.FindGameObjectWithTag("Inventory");

                inventory.GetComponent<Inventory>().EquipHandItem();

                break;
            }
        }
    }

    private void ApplyItemHighlight(GameObject obj)
    {
        var outline = obj.GetComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = true;
        }
    }

    private void ClearItemHighlight()
    {
        if (currentHighlightedItem != null)
        {
            var outline = currentHighlightedItem.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            currentHighlightedItem = null;
        }
    }

    private void ApplyDoorHighlight(GameObject obj)
    {
        var outline = obj.GetComponent<Outline>();
        if (outline != null)
        {
            outline.enabled = true;
        }
    }

    private void ClearDoorHighlight()
    {
        if (currentHighlightedDoor != null)
        {
            var outline = currentHighlightedDoor.GetComponent<Outline>();
            if (outline != null) outline.enabled = false;
            currentHighlightedDoor = null;
        }
    }
}


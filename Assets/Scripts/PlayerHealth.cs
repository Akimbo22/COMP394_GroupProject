using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(AudioSource))]
public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [Min(1)]
    [SerializeField] private int maxHealth = 100;

    [SerializeField] private bool startAtFullHealth = true;

    [Min(0)]
    [SerializeField] private int startingHealth = 100;

    [Header("Health Bar UI")]
    [SerializeField] private Slider healthBar;
    [SerializeField] private TMP_Text healthText;
    [SerializeField] private Image healthFillImage;

    [Tooltip("Hide the entire health slider at zero HP.")]
    [SerializeField] private bool hideHealthBarAtZero = true;

    [Tooltip("Optional: restrict automatic HUD lookup to this gameplay Canvas or panel.")]
    [SerializeField] private Transform healthUIRoot;

    [Tooltip("Look for a uniquely named player health Slider if the reference is missing.")]
    [SerializeField] private bool autoBindHealthUI = true;

    [Header("Health Bar Colors")]
    [SerializeField]
    private Color fullHealthColor =
        new Color(0.86f, 0.19f, 0.23f, 1f);

    [SerializeField]
    private Color lowHealthColor =
        new Color(0.55f, 0.07f, 0.11f, 1f);

    [Header("Audio")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip healSound;

    [Header("Respawn Settings")]
    [SerializeField] private Transform respawnPoint;

    [SerializeField]
    private Vector3 spawnPosition =
        new Vector3(-4.15f, 13.47f, -13.22f);

    [Header("Out Of Bounds")]
    [SerializeField] private float minY = -340f;

    [Min(0)]
    [SerializeField] private int fallDamage = 25;

    [HideInInspector]
    public bool suppressFallDamage = false;

    [Header("Death UI")]
    [SerializeField] private DeathUIManager deathUIManager;

    [Tooltip(
        "Seconds to allow the death animation and " +
        "transition to finish before loading GameOver.")]
    [Min(0f)]
    [SerializeField] private float deathScreenDelay = 5f;

    [Tooltip(
        "Scene loaded after the death animation delay. " +
        "Leave empty to use DeathUIManager instead.")]
    [SerializeField] private string gameOverScene = "GameOver";

    [Header("Damage Flash - Character Model")]
    [Tooltip(
        "Drag your character GameObject here. " +
        "The script finds all mesh renderers automatically. " +
        "Leave empty to use the Player's children.")]
    [SerializeField] private GameObject characterModelForFlash;

    [SerializeField] private Color flashColor = Color.red;

    [Min(0f)]
    [SerializeField] private float flashDuration = 0.15f;

    // PRIVATE VARIABLES

    private int currentHealth;

    private AudioSource audioSource;
    private HeroController heroController;

    private Coroutine flashRoutine;

    private bool outOfBoundsCooldown = false;
    private bool deathTriggered = false;
    private bool deathTransitionStarted = false;

    private float deathStartedAt;
    private float nextHealthUIRetry;
    private bool warnedHealthSlider;
    private bool warnedHealthFill;
    private Slider configuredHealthBar;

    // SHADER PROPERTIES

    private static readonly int BaseColorID =
        Shader.PropertyToID("_BaseColor");

    private static readonly int ColorID =
        Shader.PropertyToID("_Color");

    private class FlashSlot
    {
        public Renderer renderer;
        public int materialIndex;
        public int colorPropertyID;
        public MaterialPropertyBlock originalBlock;
    }

    private readonly List<FlashSlot> flashSlots =
        new List<FlashSlot>();

    // PUBLIC HEALTH INFORMATION

    public int MaxHealth => maxHealth;
    public int CurrentHealth => currentHealth;
    public bool IsDead => currentHealth <= 0;

    public event Action Damaged;
    public event Action Died;

    // INITIALIZATION

    private void Awake()
    {
        maxHealth = Mathf.Max(1, maxHealth);

        currentHealth = startAtFullHealth
            ? maxHealth
            : Mathf.Clamp(startingHealth, 0, maxHealth);

        audioSource = GetComponent<AudioSource>();

        heroController = GetComponent<HeroController>();

        FindDeathUIManager();

        SetupDamageFlash();

        UpdateHealthUI();

        Debug.Log(
            "[DeathFix V2] PlayerHealth active on " +
            gameObject.name +
            "; scene: " + gameObject.scene.name +
            "; delay: " + deathScreenDelay + "s",
            this);
    }

    private void Start()
    {
        UpdateHealthUI();

        if (deathUIManager == null)
            FindDeathUIManager();

        if (IsDead)
            HandleDeath();
    }

    private void Update()
    {
        // Retry only while a live player's HUD is missing (e.g. after scene loading).
        if (!IsDead && autoBindHealthUI &&
            (healthBar == null || healthFillImage == null) &&
            Time.unscaledTime >= nextHealthUIRetry)
        {
            nextHealthUIRetry = Time.unscaledTime + 1f;
            UpdateHealthUI();
        }

        if (IsDead)
            return;

        CheckOutOfBoundsY();
    }

    private void OnValidate()
    {
        maxHealth = Mathf.Max(1, maxHealth);

        startingHealth =
            Mathf.Clamp(startingHealth, 0, maxHealth);

        fallDamage = Mathf.Max(0, fallDamage);

        flashDuration = Mathf.Max(0f, flashDuration);

        deathScreenDelay =
            Mathf.Max(0f, deathScreenDelay);
    }

    // FIND DEATH UI

    private void FindDeathUIManager()
    {
        if (deathUIManager != null)
            return;

        deathUIManager =
            FindAnyObjectByType<DeathUIManager>(
                FindObjectsInactive.Include);
    }

    // HEALTH BAR INITIALIZATION / BINDING

    private static string HUDName(string value)
    {
        return value.Replace(" ", "").Replace("_", "")
            .Replace("-", "").ToLowerInvariant();
    }

    private static bool IsHealthSliderName(string value)
    {
        string n = HUDName(value);
        return n == "healthbar" || n == "healthslider" ||
               n == "playerhealthbar" || n == "playerhealthslider" ||
               n == "hpbar" || n == "hpslider";
    }

    private bool InHUDScope(Component item)
    {
        if (item == null) return false;
        if (healthUIRoot != null)
            return item.transform == healthUIRoot ||
                   item.transform.IsChildOf(healthUIRoot);
        return item.gameObject.scene == SceneManager.GetActiveScene();
    }

    private Slider FindHealthSlider()
    {
        Slider[] sliders = healthUIRoot != null
            ? healthUIRoot.GetComponentsInChildren<Slider>(true)
            : FindObjectsByType<Slider>(FindObjectsInactive.Include);

        Slider match = null;
        foreach (Slider candidate in sliders)
        {
            if (!InHUDScope(candidate) ||
                !IsHealthSliderName(candidate.gameObject.name))
                continue;
            // Never silently choose between multiple health bars.
            if (match != null) return null;
            match = candidate;
        }
        return match;
    }

    private bool ValidFill(Image candidate)
    {
        if (candidate == null || healthBar == null) return false;
        if (candidate.transform == healthBar.transform ||
            !candidate.transform.IsChildOf(healthBar.transform)) return false;
        string n = HUDName(candidate.gameObject.name);
        return !n.Contains("background") && !n.Contains("handle") &&
               !n.Contains("border") && !n.Contains("frame") && n != "fillarea";
    }

    private Image FindNamedFill()
    {
        Image match = null;
        foreach (Image image in healthBar.GetComponentsInChildren<Image>(true))
        {
            if (!ValidFill(image)) continue;
            string n = HUDName(image.gameObject.name);
            if (n != "fill" && n != "healthfill" && n != "healthbarfill" &&
                n != "hpfill" && n != "fillimage") continue;
            if (match != null) return null;
            match = image;
        }
        return match;
    }

    private void SetupHealthBar()
    {
        if (healthBar == null && autoBindHealthUI)
        {
            // An explicitly assigned Fill can identify its parent Slider.
            if (healthFillImage != null)
                healthBar = healthFillImage.GetComponentInParent<Slider>(true);
            if (healthBar == null) healthBar = FindHealthSlider();
        }

        if (healthBar == null)
        {
            if (!warnedHealthSlider)
            {
                warnedHealthSlider = true;
                Debug.LogWarning("[Health UI] No unique health Slider found. " +
                    "Assign the actual gameplay Slider to Health Bar in PlayerHealth.", this);
            }
            return;
        }
        warnedHealthSlider = false;

        if (configuredHealthBar != healthBar)
        {
            healthBar.minValue = 0f;
            healthBar.maxValue = maxHealth;
            healthBar.wholeNumbers = true;
            healthBar.interactable = false;
            healthBar.transition = Selectable.Transition.None;
            configuredHealthBar = healthBar;
        }

        // Respect a valid existing Slider Fill; repair a missing or clearly
        // miswired Fill Rect using a unique named or explicitly assigned image.
        Image named = FindNamedFill();
        Image assigned = ValidFill(healthFillImage) ? healthFillImage : null;
        Image sliderFill = healthBar.fillRect != null
            ? healthBar.fillRect.GetComponent<Image>() : null;
        Image resolved = ValidFill(sliderFill) ? sliderFill :
            (named != null ? named : assigned);

        if (!ValidFill(resolved))
        {
            healthFillImage = null;
            if (!warnedHealthFill)
            {
                warnedHealthFill = true;
                Debug.LogWarning("[Health UI] Slider '" + healthBar.name +
                    "' has no usable Fill image. Assign its Fill child to both " +
                    "Slider > Fill Rect and PlayerHealth > Health Fill Image. " +
                    "Do not assign Background or Fill Area.", healthBar);
            }
            return;
        }

        warnedHealthFill = false;
        healthFillImage = resolved;
        if (healthBar.fillRect != resolved.rectTransform)
            healthBar.fillRect = resolved.rectTransform;
    }

    // UPDATE HEALTH UI

    public void UpdateHealthUI()
    {
        SetupHealthBar();

        if (healthBar != null)
        {
            if (hideHealthBarAtZero)
                healthBar.gameObject.SetActive(currentHealth > 0);
            healthBar.minValue = 0f;
            healthBar.maxValue = maxHealth;
            healthBar.SetValueWithoutNotify(currentHealth);
        }

        if (healthText != null)
            healthText.text = currentHealth + " / " + maxHealth;

        if (healthFillImage != null && ValidFill(healthFillImage))
        {
            float percentage = Mathf.Clamp01(currentHealth / (float)maxHealth);
            healthFillImage.color = Color.Lerp(lowHealthColor, fullHealthColor, percentage);
            healthFillImage.enabled = currentHealth > 0;
            // Slider normally handles this itself; this also supports Filled sprites.
            if (healthFillImage.type == Image.Type.Filled)
                healthFillImage.fillAmount = percentage;
        }
    }

    [ContextMenu("Health UI/Refresh and Diagnose (Play Mode)")]
    private void DiagnoseHealthUI()
    {
        if (!Application.isPlaying) return;
        UpdateHealthUI();
        Debug.Log("[Health UI] HP: " + currentHealth + "/" + maxHealth +
            "; Slider: " + (healthBar != null ? healthBar.name : "MISSING") +
            "; Slider value: " + (healthBar != null ? healthBar.value.ToString() : "N/A") +
            "; Fill: " + (healthFillImage != null ? healthFillImage.name : "MISSING") +
            "; Fill color: " + (healthFillImage != null ? healthFillImage.color.ToString() : "N/A"), this);
    }

    // TAKE DAMAGE

    public void TakeDamage(int amount)
    {
        ApplyDamage(amount, false);
    }

    private void ApplyDamage(
        int amount,
        bool ignoreRollInvulnerability)
    {
        if (amount <= 0 || IsDead)
            return;

        // Rolling provides invulnerability.

        if (!ignoreRollInvulnerability &&
            heroController != null &&
            heroController.IsRolling)
        {
            return;
        }

        currentHealth =
            Mathf.Max(0, currentHealth - amount);

        UpdateHealthUI();

        // Play hit sound.

        if (hitSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hitSound);
        }

        // Flash character red.

        StartDamageFlash();

        if (IsDead)
        {
            HandleDeath();
        }
        else
        {
            Damaged?.Invoke();
        }
    }

    // HEAL PLAYER

    public bool TryHeal(int amount)
    {
        if (amount <= 0 ||
            IsDead ||
            currentHealth >= maxHealth)
        {
            return false;
        }

        currentHealth =
            Mathf.Min(maxHealth, currentHealth + amount);

        UpdateHealthUI();

        if (healSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(healSound);
        }

        return true;
    }

    // Compatibility with existing potion scripts.

    public void AddHealth(int amount)
    {
        TryHeal(amount);
    }

    // INSTANT DEATH

    public void Kill()
    {
        if (IsDead)
            return;

        currentHealth = 0;

        UpdateHealthUI();

        if (hitSound != null && audioSource != null)
        {
            audioSource.PlayOneShot(hitSound);
        }

        StartDamageFlash();

        HandleDeath();
    }

    // SETUP DAMAGE FLASH

    private void SetupDamageFlash()
    {
        flashSlots.Clear();

        GameObject target = characterModelForFlash;

        if (target == null ||
            !target.scene.IsValid() ||
            (target != gameObject &&
             !target.transform.IsChildOf(transform)))
        {
            target = gameObject;
        }

        Renderer[] renderers =
            target.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in renderers)
        {
            if (!(r is SkinnedMeshRenderer) &&
                !(r is MeshRenderer))
            {
                continue;
            }

            Material[] materials = r.sharedMaterials;

            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];

                if (mat == null)
                    continue;

                int propertyID;

                if (mat.HasProperty(BaseColorID))
                {
                    propertyID = BaseColorID;
                }
                else if (mat.HasProperty(ColorID))
                {
                    propertyID = ColorID;
                }
                else
                {
                    continue;
                }

                MaterialPropertyBlock original =
                    new MaterialPropertyBlock();

                r.GetPropertyBlock(original, i);

                FlashSlot slot = new FlashSlot();

                slot.renderer = r;
                slot.materialIndex = i;
                slot.colorPropertyID = propertyID;
                slot.originalBlock = original;

                flashSlots.Add(slot);
            }
        }

        if (flashSlots.Count == 0)
        {
            Debug.LogWarning(
                "PlayerHealth: No compatible character " +
                "mesh materials found for damage flash. " +
                "The health system will still work.",
                this);
        }
    }

    // START DAMAGE FLASH

    private void StartDamageFlash()
    {
        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);

            RestoreDamageFlash();

            flashRoutine = null;
        }

        if (flashSlots.Count == 0)
            SetupDamageFlash();

        if (flashSlots.Count == 0)
            return;

        flashRoutine =
            StartCoroutine(FlashDamage());
    }

    // FLASH CHARACTER RED

    private IEnumerator FlashDamage()
    {
        foreach (FlashSlot slot in flashSlots)
        {
            if (slot.renderer == null)
                continue;

            MaterialPropertyBlock block =
                new MaterialPropertyBlock();

            slot.renderer.GetPropertyBlock(
                block,
                slot.materialIndex);

            block.SetColor(
                slot.colorPropertyID,
                flashColor);

            slot.renderer.SetPropertyBlock(
                block,
                slot.materialIndex);
        }

        yield return new WaitForSecondsRealtime(
            flashDuration);

        RestoreDamageFlash();

        flashRoutine = null;
    }

    // RESTORE CHARACTER APPEARANCE

    private void RestoreDamageFlash()
    {
        foreach (FlashSlot slot in flashSlots)
        {
            if (slot.renderer == null)
                continue;

            if (slot.originalBlock.isEmpty)
            {
                slot.renderer.SetPropertyBlock(
                    null,
                    slot.materialIndex);
            }
            else
            {
                slot.renderer.SetPropertyBlock(
                    slot.originalBlock,
                    slot.materialIndex);
            }
        }
    }

    private void OnDisable()
    {
        // Detect whether another script removes the
        // player before the death animation finishes.

        if (deathTriggered && !deathTransitionStarted)
        {
            Debug.LogWarning(
                "[DeathFix V2] PlayerHealth disabled before " +
                "its death delay finished. Elapsed: " +
                (Time.realtimeSinceStartup - deathStartedAt)
                    .ToString("F2") +
                "s. Check other death scripts or scene loaders.",
                this);
        }

        if (flashRoutine != null)
        {
            StopCoroutine(flashRoutine);
            flashRoutine = null;
        }

        RestoreDamageFlash();
    }

    // OUT OF BOUNDS

    private void CheckOutOfBoundsY()
    {
        if (outOfBoundsCooldown)
            return;

        if (transform.position.y < minY)
            OutOfBoundsDamage();
    }

    public void OutOfBoundsDamage()
    {
        if (IsDead || outOfBoundsCooldown)
            return;

        StartCoroutine(HandleOutOfBounds());
    }

    // RESPAWN AFTER FALLING

    private IEnumerator HandleOutOfBounds()
    {
        outOfBoundsCooldown = true;

        suppressFallDamage = true;

        // Fall damage ignores roll invulnerability.

        ApplyDamage(fallDamage, true);

        if (IsDead)
        {
            suppressFallDamage = false;
            outOfBoundsCooldown = false;

            yield break;
        }

        CharacterController cc =
            GetComponent<CharacterController>();

        if (cc != null)
            cc.enabled = false;

        Rigidbody rb = GetComponent<Rigidbody>();

        if (rb != null)
        {
#if UNITY_6000_0_OR_NEWER
            rb.linearVelocity = Vector3.zero;
#else
            rb.velocity = Vector3.zero;
#endif
            rb.angularVelocity = Vector3.zero;
        }

        Vector3 destination =
            respawnPoint != null
                ? respawnPoint.position
                : spawnPosition;

        transform.position =
            destination + Vector3.up * 1f;

        if (heroController != null)
            heroController.ResetVerticalVelocity();

        yield return null;

        if (cc != null)
            cc.enabled = true;

        yield return new WaitForSeconds(0.2f);

        suppressFallDamage = false;
        outOfBoundsCooldown = false;
    }

    // DEATH

    private void HandleDeath()
    {
        // Prevent death from triggering multiple times.

        if (deathTriggered)
            return;

        deathTriggered = true;

        deathStartedAt = Time.realtimeSinceStartup;

        Debug.Log(
            "[DeathFix V2] HP reached zero. Waiting " +
            deathScreenDelay +
            " seconds before GameOver. Player: " +
            gameObject.name,
            this);

        // Tell HeroController to play the death animation.

        Died?.Invoke();

        // Wait before opening GameOver.

        StartCoroutine(ShowDeathScreenAfterDelay());
    }

    private IEnumerator ShowDeathScreenAfterDelay()
    {
        // Real-time delay works even when gameplay pauses.

        yield return new WaitForSecondsRealtime(
            Mathf.Max(0f, deathScreenDelay));

        deathTransitionStarted = true;

        Debug.Log(
            "[DeathFix V2] Delay finished after " +
            (Time.realtimeSinceStartup - deathStartedAt)
                .ToString("F2") +
            "s. Opening death screen now.",
            this);

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Load the GameOver scene only AFTER the delay.

        if (!string.IsNullOrWhiteSpace(gameOverScene))
        {
            if (Application.CanStreamedLevelBeLoaded(
                gameOverScene))
            {
                Time.timeScale = 1f;

                SceneManager.LoadScene(gameOverScene);

                yield break;
            }

            Debug.LogWarning(
                "PlayerHealth: GameOver scene '" +
                gameOverScene +
                "' is not in the build scene list. " +
                "Trying the existing DeathUIManager instead.",
                this);
        }

        // Alternative: display the existing death UI.

        FindDeathUIManager();

        if (deathUIManager != null)
        {
            deathUIManager.ShowDeathScreen();
        }
        else
        {
            Debug.LogWarning(
                "PlayerHealth: DeathUIManager not found. " +
                "Assign it or add the GameOver scene " +
                "to the build scene list.",
                this);
        }
    }

    // RESTART BUTTON

    public void RestartGameButton()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene(
            SceneManager.GetActiveScene().name);
    }

    // TITLE SCREEN BUTTON

    public void TitleScreenButton()
    {
        Time.timeScale = 1f;

        SceneManager.LoadScene("TitleScreen 1");
    }
}

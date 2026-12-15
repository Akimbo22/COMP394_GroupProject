using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class BookCollection : MonoBehaviour
{
    [Serializable]
    public class LevelBookSettings
    {
        public string sceneName;
        [Min(1)] public int totalBooks = 5;
    }

    [Header("Level Book Targets")]
    [Min(1)] public int targetBookCount = 5;
    public LevelBookSettings[] levelBookTargets;

    [Header("Current Level Progress")]
    public int booksCollected;
    public int currentScore;

    [Header("Individual Book Counts")]
    public int redBooks, blueBooks, greenBooks, purpleBooks, pinkBooks;

    [Header("Book Point Values")]
    public int redPoints = 1, bluePoints = 1, greenPoints = 1,
        purplePoints = 1, pinkPoints = 1;

    [Header("Main UI")]
    public TextMeshProUGUI bookText;
    public TextMeshProUGUI scoreText;

    [Header("Optional Individual Book UI")]
    public TextMeshProUGUI redBookText, blueBookText, greenBookText,
        purpleBookText, pinkBookText;

    [Header("UI Settings")]
    public bool showLevelName = false;
    [Tooltip("Assign the existing gameplay HUD Canvas or panel, not the NPC dialogue canvas.")]
    public Transform uiRoot;
    [Tooltip("Find missing labels by exact GameObject name within the HUD or active scene.")]
    public bool autoFindUI = true;
    public string bookTextObjectName = "BookText";
    public string scoreTextObjectName = "ScoreText";
    public bool logDiagnostics = true;

    [Header("Audio")]
    public AudioSource audioSource;
    public AudioClip redBookSound, blueBookSound, greenBookSound,
        purpleBookSound, pinkBookSound;

    [Header("Optional Level Completion")]
    public bool enableBookCompletion = false;
    public GameObject endGamePanel;
    public TextMeshProUGUI endMessage;
    public string nextSceneName = "Level2";

    [Header("Optional Player Reference")]
    public PlayerHealth playerHealth;

    [Header("Pickup Protection")]
    [Tooltip("Enable only if each book color appears exactly once per level.")]
    public bool oneBookPerColor = false;

    private readonly HashSet<BookPickupOnce> collectedPickupObjects = new HashSet<BookPickupOnce>();
    private bool gameEnded;
    private string currentSceneName;
    private Scene currentScene;
    private float nextUIRefresh;
    private float nextBindingAttempt;
    private bool warnedMissingUI;

    public int CurrentLevelTarget => GetLevelTarget();

    private void Awake()
    {
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (playerHealth == null) playerHealth = GetComponentInParent<PlayerHealth>();
        Scene scene = SceneManager.GetActiveScene();
        currentSceneName = scene.name;
        currentScene = scene;
        ResetLevelProgress();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        nextBindingAttempt = 0f;
        nextUIRefresh = 0f;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void Start()
    {
        TryBindUI();
        UpdateBookUI();
        if (logDiagnostics)
        {
            BookCollection[] collectors = FindObjectsByType<BookCollection>(
                FindObjectsInactive.Exclude);
            if (collectors.Length > 1)
                Debug.LogWarning("[Books] Multiple active BookCollection objects found. " +
                    "Keep one collector per single-player level so pickups and HUD share progress.", this);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        if (currentScene != scene || currentSceneName != scene.name)
        {
            currentSceneName = scene.name;
            currentScene = scene;
            warnedMissingUI = false;
            ResetLevelProgress();
        }
        nextBindingAttempt = 0f;
        TryBindUI();
        UpdateBookUI();
    }

    private void LateUpdate()
    {
        // Recover references when a HUD is created after the collector or a scene changes.
        if (Time.unscaledTime >= nextBindingAttempt)
        {
            nextBindingAttempt = Time.unscaledTime + 1f;
            if (bookText == null || scoreText == null) TryBindUI();
        }
        // Also refresh if another existing script changes the public counters directly.
        if (Time.unscaledTime >= nextUIRefresh)
        {
            nextUIRefresh = Time.unscaledTime + 0.2f;
            UpdateBookUI();
        }
    }

    public int GetLevelTarget()
    {
        if (levelBookTargets != null)
        {
            foreach (LevelBookSettings level in levelBookTargets)
                if (level != null && level.sceneName == currentSceneName)
                    return Mathf.Max(1, level.totalBooks);
        }
        return Mathf.Max(1, targetBookCount);
    }

    // Keep old calls compiling, but do not count anonymous pickup events.
    // A parent and child can both send these; neither identifies a physical book.
    public bool CollectBook(BookColor bookColor)
    {
        Debug.LogWarning("[Books] Ignored old pickup call without a book object. " +
            "Remove the old pickup script and use BookPickupOnce on the book wrapper.", this);
        return false;
    }

    public bool CollectBook(BookColor bookColor, GameObject pickupObject)
    {
        if (pickupObject == null) return CollectBook(bookColor);
        BookPickupOnce pickup = pickupObject.GetComponentInParent<BookPickupOnce>();
        if (pickup == null)
        {
            Debug.LogWarning("[Books] Ignored pickup without BookPickupOnce: " + pickupObject.name, this);
            return false;
        }
        // Nested pickup components represent the same physical book.
        pickup = pickup.GetOwningPickup();
        if (pickup.bookColor != bookColor)
        {
            Debug.LogWarning("[Books] Ignored mismatched book color on " + pickup.name, this);
            return false;
        }
        if (collectedPickupObjects.Contains(pickup))
        {
            if (logDiagnostics) Debug.Log("[Books] Duplicate pickup ignored: " + pickup.name, this);
            return false;
        }
        if (gameEnded || booksCollected >= GetLevelTarget()) return false;
        if (oneBookPerColor && HasCollectedColor(bookColor))
        {
            if (logDiagnostics) Debug.Log("[Books] Duplicate color ignored: " + bookColor, this);
            return false;
        }
        if (playerHealth == null)
            playerHealth = GetComponentInParent<PlayerHealth>();
        if (playerHealth == null)
            playerHealth = FindAnyObjectByType<PlayerHealth>();
        if (playerHealth != null && playerHealth.IsDead) return false;

        AudioClip pickupSound;
        switch (bookColor)
        {
            case BookColor.Red:
                redBooks++; currentScore += redPoints; pickupSound = redBookSound; break;
            case BookColor.Blue:
                blueBooks++; currentScore += bluePoints; pickupSound = blueBookSound; break;
            case BookColor.Green:
                greenBooks++; currentScore += greenPoints; pickupSound = greenBookSound; break;
            case BookColor.Purple:
                purpleBooks++; currentScore += purplePoints; pickupSound = purpleBookSound; break;
            case BookColor.Pink:
                pinkBooks++; currentScore += pinkPoints; pickupSound = pinkBookSound; break;
            default:
                Debug.LogWarning("[Books] Unsupported book color: " + bookColor, this);
                return false;
        }
        collectedPickupObjects.Add(pickup);
        booksCollected++;
        if (audioSource != null && pickupSound != null) audioSource.PlayOneShot(pickupSound);
        if (bookText == null || scoreText == null) TryBindUI();
        UpdateBookUI();
        if (logDiagnostics)
            Debug.Log($"[Books] {currentSceneName}: {bookColor} collected. " +
                $"{booksCollected}/{GetLevelTarget()} | Book: {pickup.name} | Collector: {name} | " +
                $"HUD: {(bookText != null ? bookText.name : "NOT ASSIGNED")}", this);
        if (enableBookCompletion && booksCollected >= GetLevelTarget()) CompleteLevel();
        return true;
    }

    private bool HasCollectedColor(BookColor color)
    {
        switch (color)
        {
            case BookColor.Red: return redBooks > 0;
            case BookColor.Blue: return blueBooks > 0;
            case BookColor.Green: return greenBooks > 0;
            case BookColor.Purple: return purpleBooks > 0;
            case BookColor.Pink: return pinkBooks > 0;
            default: return false;
        }
    }

    private void TryBindUI()
    {
        if (autoFindUI)
        {
            TextMeshProUGUI[] labels = uiRoot != null
                ? uiRoot.GetComponentsInChildren<TextMeshProUGUI>(true)
                : FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include);
            if (bookText == null) bookText = FindUniqueLabel(labels, bookTextObjectName, null);
            if (scoreText == null) scoreText = FindUniqueLabel(labels, scoreTextObjectName, bookText);
        }
        if (bookText == null && logDiagnostics && !warnedMissingUI)
        {
            warnedMissingUI = true;
            Debug.LogWarning("[Books] Book Text is not assigned. Drag the actual TextMeshPro UI label " +
                "from the gameplay Canvas into Book Text, or set UI Root and its exact object name.", this);
        }
        if (bookText != null) warnedMissingUI = false;
    }

    private TextMeshProUGUI FindUniqueLabel(TextMeshProUGUI[] labels, string objectName, TextMeshProUGUI exclude)
    {
        if (string.IsNullOrWhiteSpace(objectName)) return null;
        TextMeshProUGUI result = null;
        foreach (TextMeshProUGUI label in labels)
        {
            if (label == null || label == exclude ||
                !string.Equals(label.gameObject.name, objectName, StringComparison.OrdinalIgnoreCase)) continue;
            if (uiRoot == null && label.gameObject.scene != SceneManager.GetActiveScene()) continue;
            if (result != null) return null; // Ambiguous: require an explicit Inspector reference.
            result = label;
        }
        return result;
    }

    public void UpdateBookUI()
    {
        string prefix = showLevelName ? currentSceneName + " - Books: " : "Books: ";
        SetLabel(bookText, prefix + booksCollected + "/" + GetLevelTarget());
        if (scoreText != bookText) SetLabel(scoreText, "Score: " + currentScore);
        SetLabel(redBookText, "Red: " + redBooks);
        SetLabel(blueBookText, "Blue: " + blueBooks);
        SetLabel(greenBookText, "Green: " + greenBooks);
        SetLabel(purpleBookText, "Purple: " + purpleBooks);
        SetLabel(pinkBookText, "Pink: " + pinkBooks);
    }

    private static void SetLabel(TextMeshProUGUI label, string value)
    {
        if (label != null && label.text != value) label.text = value;
    }

    private void ResetLevelProgress()
    {
        collectedPickupObjects.Clear();
        booksCollected = currentScore = 0;
        redBooks = blueBooks = greenBooks = purpleBooks = pinkBooks = 0;
        gameEnded = false;
        if (endGamePanel != null) endGamePanel.SetActive(false);
        UpdateBookUI();
    }

    private void CompleteLevel()
    {
        if (gameEnded) return;
        gameEnded = true;
        SetLabel(endMessage, "Congratulations! All books collected!");
        if (endGamePanel != null)
        {
            endGamePanel.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0f;
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToNextLevel()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(nextSceneName);
    }

    public void GoToLevel2() { GoToNextLevel(); }

    [ContextMenu("Test: Refresh Book UI")]
    private void TestRefreshUI()
    {
        if (!Application.isPlaying) return;
        TryBindUI();
        UpdateBookUI();
    }
}

using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class HubDialogueManager : MonoBehaviour
{
    [Header("Dialogue UI")]
    [SerializeField] private GameObject dialoguePanel;
    [SerializeField] private TMP_Text levelTitle;
    [SerializeField] private TMP_Text dialogueText;

    [Header("Player References")]
    [SerializeField] private Transform player;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private MonoBehaviour playerMovement;

    private string selectedScene;
    private bool dialogueOpen;
    private bool movementWasEnabled;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Start()
    {
        dialoguePanel.SetActive(false);
    }

    public void ShowPortalPrompt(
        string levelName, string sceneName)
    {
        if (dialogueOpen)
            return;

        dialogueOpen = true;
        selectedScene = sceneName;

        levelTitle.text = levelName;
        dialogueText.text =
            "Do you want to go inside the book?";

        if (playerMovement != null)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        previousCursorLock = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        dialoguePanel.SetActive(true);
    }

    public void ConfirmTravel()
    {
        if (!dialogueOpen)
            return;

        if (string.IsNullOrWhiteSpace(selectedScene) ||
            !Application.CanStreamedLevelBeLoaded(selectedScene))
        {
            dialogueText.text =
                "This world is not available yet.";
            return;
        }

        RestoreCursor();
        SceneManager.LoadScene(selectedScene);
    }

    public void CancelTravel()
    {
        if (!dialogueOpen)
            return;

        CharacterController controller =
            player.GetComponent<CharacterController>();

        bool controllerWasEnabled =
            controller != null && controller.enabled;

        if (controller != null)
            controller.enabled = false;

        player.SetPositionAndRotation(
            spawnPoint.position,
            spawnPoint.rotation
        );

        if (controller != null)
            controller.enabled = controllerWasEnabled;

        dialoguePanel.SetActive(false);

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;

        RestoreCursor();

        dialogueOpen = false;
    }

    private void RestoreCursor()
    {
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;
    }
}

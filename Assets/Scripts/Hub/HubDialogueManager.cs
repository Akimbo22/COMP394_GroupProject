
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
    private Transform selectedReturnPoint;
    private Transform selectedLocalDestination;

    private bool dialogueOpen;
    private bool movementWasEnabled;

    private CursorLockMode previousCursorLock;
    private bool previousCursorVisible;

    private void Awake()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);
    }

    public bool IsPlayer(Collider other)
    {
        if (player == null || other == null)
            return false;

        return other.transform == player ||
               other.transform.IsChildOf(player);
    }

    public void ShowPortalPrompt(
        string levelName,
        string sceneName,
        Transform returnPoint = null,
        Transform localDestination = null)
    {
        if (dialogueOpen)
            return;

        if (dialoguePanel == null ||
            levelTitle == null ||
            dialogueText == null ||
            player == null)
        {
            Debug.LogError(
                "HubDialogueManager is missing references."
            );
            return;
        }

        dialogueOpen = true;

        selectedScene = sceneName;
        selectedReturnPoint = returnPoint;
        selectedLocalDestination = localDestination;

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

        Debug.Log(
            "Book selected: " + levelName +
            " | Scene: " + sceneName
        );
    }

    public void ConfirmTravel()
    {
        if (!dialogueOpen)
            return;

        // Teleport within the current scene.
        if (selectedLocalDestination != null)
        {
            TeleportPlayer(selectedLocalDestination);
            CloseDialogue();
            return;
        }

        // Travel to another scene.
        if (string.IsNullOrWhiteSpace(selectedScene) ||
            !Application.CanStreamedLevelBeLoaded(selectedScene))
        {
            dialogueText.text =
                "This world is not available yet.";

            Debug.LogWarning(
                "Cannot load scene: " + selectedScene
            );

            return;
        }

        string destinationScene = selectedScene;

        CloseDialogue();

        Debug.Log(
            "Travelling to scene: " + destinationScene
        );

        SceneManager.LoadScene(destinationScene);
    }

    public void CancelTravel()
    {
        if (!dialogueOpen)
            return;

        // Use this book's individual return point.
        Transform destination = selectedReturnPoint;

        // Use the hub spawn point as a fallback.
        if (destination == null)
            destination = spawnPoint;

        if (destination != null)
            TeleportPlayer(destination);

        CloseDialogue();
    }

    private void TeleportPlayer(Transform destination)
    {
        if (player == null || destination == null)
            return;

        CharacterController controller =
            player.GetComponent<CharacterController>();

        bool controllerWasEnabled =
            controller != null && controller.enabled;

        if (controller != null)
            controller.enabled = false;

        player.SetPositionAndRotation(
            destination.position,
            destination.rotation
        );

        if (controller != null)
            controller.enabled = controllerWasEnabled;

        Physics.SyncTransforms();
    }

    private void CloseDialogue()
    {
        if (dialoguePanel != null)
            dialoguePanel.SetActive(false);

        if (playerMovement != null)
            playerMovement.enabled = movementWasEnabled;

        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisible;

        selectedScene = null;
        selectedReturnPoint = null;
        selectedLocalDestination = null;

        dialogueOpen = false;
    }
}

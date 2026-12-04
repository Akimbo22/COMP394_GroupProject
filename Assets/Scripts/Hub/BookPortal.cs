using UnityEngine;

public class BookPortal : MonoBehaviour
{
    [Header("Destination")]
    [SerializeField] private string levelName;
    [SerializeField] private string sceneName;

    [Header("References")]
    [SerializeField] private HubDialogueManager dialogueManager;

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (dialogueManager == null)
            return;

        dialogueManager.ShowPortalPrompt(
            levelName,
            sceneName
        );
    }
}

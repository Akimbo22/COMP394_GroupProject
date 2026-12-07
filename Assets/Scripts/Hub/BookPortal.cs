using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BookPortal : MonoBehaviour
{
    [Header("Destination")]
    [SerializeField] private string levelName;
    [SerializeField] private string sceneName;

    [Header("Teleport Points")]

    [Tooltip("Where the player appears if they cancel.")]
    [SerializeField] private Transform returnPoint;

    [Tooltip("Optional destination within the current scene. Leave empty to load another scene.")]
    [SerializeField] private Transform localDestination;

    [Header("References")]
    [SerializeField] private HubDialogueManager dialogueManager;

    private void Reset()
    {
        Collider portalCollider = GetComponent<Collider>();
        portalCollider.isTrigger = true;
    }

    private void Awake()
    {
        if (dialogueManager == null)
        {
            dialogueManager =
                FindFirstObjectByType<HubDialogueManager>();
        }

        if (dialogueManager == null)
        {
            Debug.LogError(
                gameObject.name +
                ": No HubDialogueManager found!"
            );
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (dialogueManager == null)
            return;

        if (!dialogueManager.IsPlayer(other))
            return;

        Debug.Log(
            "Player entered book portal: " +
            gameObject.name
        );

        dialogueManager.ShowPortalPrompt(
            levelName,
            sceneName,
            returnPoint,
            localDestination
        );
    }
}
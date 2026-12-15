using UnityEngine;
using TMPro;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

[DisallowMultipleComponent]
public class PriestDialogue : MonoBehaviour
{
    [Header("Interaction")]
    public Transform player;
    [Min(0.1f)] public float talkDistance = 3f;
    public Behaviour playerMovement; // Optional: assign only the movement script.

    [Header("Dialogue UI")]
    public GameObject dialoguePanel;
    public TMP_Text speakerText;
    public TMP_Text dialogueText;
    public GameObject interactionPrompt; // Optional: "Press T to talk"
    public TMP_Text controlsText; // Optional, inside the dialogue panel.

    [Header("Dialogue")]
    public string npcName = "Father Patrick";
    [TextArea(2, 5)]
    public string[] dialogueLines = new string[]
    {
        "Greetings, traveller. May the light guide your path.",
        "Darkness has begun to spread across these lands.",
        "Stay vigilant, and trust in the strength within you.",
        "Go in peace, my friend."
    };

    private bool isOpen;
    private int lineIndex;
    private bool movementWasEnabled;

    private void Start()
    {
        if (dialoguePanel) dialoguePanel.SetActive(false);
        if (interactionPrompt) interactionPrompt.SetActive(false);

        if (!player)
        {
            // Avoid an exception if the Player tag was deleted or renamed.
            try
            {
                GameObject found = GameObject.FindGameObjectWithTag("Player");
                if (found) player = found.transform;
            }
            catch (UnityException) { }
        }

        if (!dialoguePanel || !dialogueText)
        {
            Debug.LogWarning("PriestDialogue: assign Dialogue Panel and Dialogue Text.", this);
            enabled = false;
        }
    }

    private void Update()
    {
        bool nearby = player &&
            Vector3.Distance(player.position, transform.position) <= talkDistance;

        if (isOpen && !nearby)
            CloseDialogue();

        if (interactionPrompt)
            interactionPrompt.SetActive(nearby && !isOpen);

        if (TalkPressed())
        {
            if (isOpen) CloseDialogue();
            else if (nearby) OpenDialogue();
            return;
        }

        if (isOpen && EnterPressed())
        {
            lineIndex++;
            if (lineIndex >= dialogueLines.Length)
                CloseDialogue();
            else
                ShowLine();
        }
    }

    private void OpenDialogue()
    {
        if (!dialoguePanel || !dialogueText ||
            dialogueLines == null || dialogueLines.Length == 0)
            return;

        isOpen = true;
        lineIndex = 0;
        if (interactionPrompt) interactionPrompt.SetActive(false);
        if (playerMovement && playerMovement != this)
        {
            movementWasEnabled = playerMovement.enabled;
            playerMovement.enabled = false;
        }

        if (speakerText) speakerText.text = npcName;
        dialoguePanel.SetActive(true);
        ShowLine();
    }

    private void ShowLine()
    {
        dialogueText.text = dialogueLines[lineIndex] ?? "";
        if (controlsText)
            controlsText.text = lineIndex == dialogueLines.Length - 1
                ? "Enter: Finish   |   T: Close"
                : "Enter: Continue   |   T: Close";
    }

    private void CloseDialogue()
    {
        if (!isOpen) return;
        isOpen = false;
        if (dialoguePanel) dialoguePanel.SetActive(false);
        if (playerMovement && playerMovement != this)
            playerMovement.enabled = movementWasEnabled;
    }

    private void OnDisable()
    {
        CloseDialogue();
        if (interactionPrompt) interactionPrompt.SetActive(false);
    }

    private static bool TalkPressed()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null) pressed |= keyboard.tKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pressed |= Input.GetKeyDown(KeyCode.T);
#endif
        return pressed;
    }

    private static bool EnterPressed()
    {
        bool pressed = false;
#if ENABLE_INPUT_SYSTEM
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
            pressed |= keyboard.enterKey.wasPressedThisFrame ||
                       keyboard.numpadEnterKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
        pressed |= Input.GetKeyDown(KeyCode.Return) ||
                   Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
        return pressed;
    }
}

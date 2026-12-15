using System;
using UnityEngine;

namespace Bookends.Dialogue
{
    [Serializable]
    public class DialoguePage
    {
        public string topic;
        [TextArea(3, 7)] public string text;
        public DialoguePage(string topic, string text) { this.topic = topic; this.text = text; }
    }

    [DisallowMultipleComponent]
    public sealed class BookendsDialogueNPC : MonoBehaviour
    {
        public BookendsDialogueUI dialogueUI;
        public string speakerName = "Guide";
        public string chapterName = "Bookends";
        [Min(0.2f)] public float talkDistance = 3.5f;
        [Tooltip("Optional point near the NPC's feet, used for proximity checks.")]
        public Transform interactionPoint;
        public DialoguePage[] pages = Array.Empty<DialoguePage>();
        public Vector3 TalkPosition => interactionPoint ? interactionPoint.position : transform.position;
        private void OnEnable() { if (dialogueUI) dialogueUI.Register(this); }
        private void OnDisable() { if (dialogueUI) dialogueUI.Unregister(this); }
    }
}

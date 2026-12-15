using System.Collections.Generic;
using TMPro;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Bookends.Dialogue
{
    [DisallowMultipleComponent]
    public sealed class BookendsDialogueUI : MonoBehaviour
    {
        [Header("Player (optional if tagged Player)")]
        public Transform player;
        [Header("UI references")]
        public GameObject panel;
        public GameObject prompt;
        public TMP_Text speakerText, chapterText, topicText, bodyText, pageText, controlsText, promptText;
        [Header("Optional typewriter (0 = instant)")]
        [Min(0f)] public float charactersPerSecond = 0;
        [Header("Optional behaviours to suspend while talking")]
        [Tooltip("Leave empty to allow movement. Avoid disabling scripts that own player health or death events.")]
        public Behaviour[] suspendWhileTalking;
        private readonly Dictionary<Behaviour, bool> previousEnabled = new Dictionary<Behaviour, bool>();
        private readonly List<BookendsDialogueNPC> npcs = new List<BookendsDialogueNPC>();
        private BookendsDialogueNPC active;
        private int pageIndex;
        private float revealed, nextPlayerSearch;
        private int characterCount;
        private bool ready;
        public bool IsOpen => active != null;

        private void Awake()
        {
            ready = panel && prompt && speakerText && chapterText && topicText && bodyText && pageText && controlsText && promptText;
            if (panel) panel.SetActive(false);
            if (prompt) prompt.SetActive(false);
            if (!ready) Debug.LogError("Bookends dialogue: UI references missing. Rebuild or assign them in the Inspector.", this);
        }
        public void Register(BookendsDialogueNPC npc) { if (npc && !npcs.Contains(npc)) npcs.Add(npc); }
        public void Unregister(BookendsDialogueNPC npc) { npcs.Remove(npc); if (active == npc) Close(); }

        private void Update()
        {
            if (!ready) return;
            if (!player && Time.unscaledTime >= nextPlayerSearch)
            {
                nextPlayerSearch = Time.unscaledTime + 1f;
                try { var found = GameObject.FindGameObjectWithTag("Player"); if (found) player = found.transform; }
                catch (UnityException) { }
            }
            if (!player || !player.gameObject.activeInHierarchy)
            {
                Close(); prompt.SetActive(false); return;
            }
            if (active && (!active.isActiveAndEnabled || !InRange(active))) Close();
            if (active)
            {
                if (TalkPressed()) { Close(); return; }
                if (EnterPressed())
                {
                    if (bodyText.maxVisibleCharacters < characterCount)
                    {
                        revealed = characterCount; bodyText.maxVisibleCharacters = characterCount;
                    }
                    else if (++pageIndex >= active.pages.Length) Close();
                    else ShowPage();
                    return;
                }
                if (charactersPerSecond > 0 && bodyText.maxVisibleCharacters < characterCount)
                {
                    revealed += charactersPerSecond * Time.unscaledDeltaTime;
                    bodyText.maxVisibleCharacters = Mathf.Min(characterCount, Mathf.FloorToInt(revealed));
                }
                return;
            }
            var nearest = Nearest();
            prompt.SetActive(nearest != null);
            if (nearest)
            {
                promptText.text = "[ T ]   Talk to " + nearest.speakerName;
                if (TalkPressed()) Open(nearest);
            }
        }
        private bool InRange(BookendsDialogueNPC npc) => (npc.TalkPosition - player.position).sqrMagnitude <= npc.talkDistance * npc.talkDistance;
        private BookendsDialogueNPC Nearest()
        {
            BookendsDialogueNPC best = null; float bestDist = float.PositiveInfinity;
            foreach (var npc in npcs)
            {
                if (!npc || !npc.isActiveAndEnabled || npc.pages == null || npc.pages.Length == 0 || !InRange(npc)) continue;
                float d = (npc.TalkPosition - player.position).sqrMagnitude;
                if (d < bestDist) { bestDist = d; best = npc; }
            }
            return best;
        }
        private void Open(BookendsDialogueNPC npc)
        {
            active = npc; pageIndex = 0;
            prompt.SetActive(false); panel.SetActive(true);
            previousEnabled.Clear();
            if (suspendWhileTalking != null)
                foreach (var b in suspendWhileTalking)
                {
                    if (!b || b == this || b is BookendsDialogueNPC || previousEnabled.ContainsKey(b)) continue;
                    previousEnabled.Add(b, b.enabled); b.enabled = false;
                }
            speakerText.text = npc.speakerName;
            chapterText.text = npc.chapterName;
            ShowPage();
        }
        private void ShowPage()
        {
            var page = active.pages[pageIndex];
            topicText.text = page == null ? "" : page.topic;
            bodyText.text = page == null ? "" : page.text;
            bodyText.maxVisibleCharacters = int.MaxValue;
            bodyText.ForceMeshUpdate();
            characterCount = bodyText.textInfo.characterCount;
            revealed = charactersPerSecond > 0 ? 0 : characterCount;
            bodyText.maxVisibleCharacters = Mathf.FloorToInt(revealed);
            pageText.text = (pageIndex + 1) + " / " + active.pages.Length;
            controlsText.text = pageIndex == active.pages.Length - 1 ? "ENTER  Finish     |     T  Close" : "ENTER  Continue     |     T  Close";
        }
        public void Close()
        {
            active = null; pageIndex = 0;
            if (panel) panel.SetActive(false);
            foreach (var entry in previousEnabled) if (entry.Key) entry.Key.enabled = entry.Value;
            previousEnabled.Clear();
        }
        private void OnDisable() { Close(); if (prompt) prompt.SetActive(false); }
        private static bool TalkPressed()
        {
            bool value = false;
#if ENABLE_INPUT_SYSTEM
            value |= Keyboard.current != null && Keyboard.current.tKey.wasPressedThisFrame;
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            value |= Input.GetKeyDown(KeyCode.T);
#endif
            return value;
        }
        private static bool EnterPressed()
        {
            bool value = false;
#if ENABLE_INPUT_SYSTEM
            value |= Keyboard.current != null && (Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame);
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            value |= Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            return value;
        }
    }
}

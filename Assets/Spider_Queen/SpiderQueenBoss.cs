using System;
using System.Reflection;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace SpiderQueenFinalBoss
{
    public interface ISpiderQueenDamageReceiver { void ReceiveSpiderQueenDamage(int amount, Vector3 source); }

    [DisallowMultipleComponent]
    public sealed class SpiderQueenBoss : MonoBehaviour
    {
        public enum MovementPlane { XZ, XY }
        [Header("References")]
        public Transform player;
        public Animator animator;
        public Transform visual;
        public CapsuleCollider hitCollider3D;
        public CircleCollider2D hitCollider2D;
        [Header("Arena and health")]
        public MovementPlane movementPlane = MovementPlane.XZ;
        [Min(1)] public int maxHealth = 1200;
        [Range(.1f,.9f)] public float phaseTwoAt = .5f;
        [Min(.1f)] public float aggroDistance = 14f;
        [Min(.1f)] public float arenaRadius = 22f;
        [Min(.1f)] public float moveSpeed = 3f;
        [Min(.1f)] public float turnSpeed = 540f;
        [Header("Attacks")]
        [Min(.1f)] public float slashRange = 3.5f;
        [Min(.1f)] public float slamRange = 5f;
        [Min(1)] public int slashDamage = 22;
        [Min(1)] public int slamDamage = 35;
        [Min(.1f)] public float recovery = 1.05f;
        [Range(.05f,.95f)] public float slashImpact = .5f;
        [Range(.05f,.95f)] public float slamImpact = .68f;
        [Min(.1f)] public float phaseTwoSpeedMultiplier = 1.3f;
        [Min(.1f)] public float phaseTwoDamageMultiplier = 1.3f;
        [Header("Clip durations (auto configured)")]
        public float leftLength = .65f, rightLength = .65f, jumpLength = 1f, hitLength = .3f, deathLength = 1.8f;
        [Header("Presentation")]
        public bool showHealthBar = true;
        public bool showTelegraphs = true;
        public bool logMissingDamageReceiver = true;
        public AudioSource audioSource;
        public AudioClip slashSound, slamSound, hurtSound, phaseSound, deathSound;
        [Header("Events")]
        public UnityEvent onPhaseTwo = new UnityEvent();
        public UnityEvent onDefeated = new UnityEvent();
        public UnityEvent<int> onPlayerDamage = new UnityEvent<int>();
        public int CurrentHealth { get; private set; }
        public bool IsDead { get; private set; }
        public bool PhaseTwo { get; private set; }
        public bool Engaged { get; private set; }
        Vector3 spawn, visualPosition, visualScale;
        Quaternion visualRotation;
        bool busy, warned, nextLeft = true;
        float nextAttack, nextSearch, nextFlinch;
        string currentState;
        Coroutine action;
        LineRenderer ring;
        Material ringMaterial;
        static readonly BindingFlags Flags = BindingFlags.Public | BindingFlags.Instance;

        void Awake()
        {
            CurrentHealth = Mathf.Max(1, maxHealth);
            spawn = transform.position;
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (visual == null && animator != null) visual = animator.transform;
            if (visual != null) { visualPosition = visual.localPosition; visualRotation = visual.localRotation; visualScale = visual.localScale; }
            if (animator != null) { animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; }
            if (hitCollider3D != null) hitCollider3D.enabled = movementPlane == MovementPlane.XZ;
            if (hitCollider2D != null) hitCollider2D.enabled = movementPlane == MovementPlane.XY;
            Play("Idle", 0f, true);
        }

        void LateUpdate()
        {
            // Keep the animated model anchored to the independent gameplay root.
            if (visual != null && visual != transform) { visual.localPosition = visualPosition; visual.localRotation = visualRotation; visual.localScale = visualScale; }
        }

        void Update()
        {
            if (IsDead) return;
            if (player == null && Time.time >= nextSearch)
            {
                nextSearch = Time.time + 1f;
                try { GameObject p = GameObject.FindGameObjectWithTag("Player"); if (p != null) player = p.transform; }
                catch (UnityException) { }
            }
            if (player == null) { if (!busy) Play("Idle"); return; }
            Vector3 delta = Planar(player.position - transform.position);
            float distance = delta.magnitude;
            if (!Engaged && distance <= aggroDistance) Engaged = true;
            if (!Engaged || busy) return;
            if (Planar(player.position - spawn).magnitude > arenaRadius)
            {
                Vector3 back = Planar(spawn - transform.position);
                if (back.magnitude > .12f) { Face(back); Move(back); Play("Walk"); }
                else { Engaged = false; Play("Idle"); }
                return;
            }
            Face(delta);
            if (Time.time >= nextAttack && distance <= slashRange)
            {
                bool slam = UnityEngine.Random.value < (PhaseTwo ? .45f : .22f);
                string state = slam ? "Jump" : (nextLeft ? "AttackLeft" : "AttackRight");
                if (!slam) nextLeft = !nextLeft;
                action = StartCoroutine(Attack(state, slam));
            }
            else if (Time.time >= nextAttack && PhaseTwo && distance <= slamRange && UnityEngine.Random.value < .35f)
                action = StartCoroutine(Attack("Jump", true));
            else if (distance > slashRange * .87f) { Move(delta); Play("Walk"); }
            else Play("Idle");
        }

        Vector3 Planar(Vector3 v) { if (movementPlane == MovementPlane.XZ) v.y = 0; else v.z = 0; return v; }
        void Face(Vector3 direction)
        {
            if (direction.sqrMagnitude < .0001f) return;
            Quaternion target = movementPlane == MovementPlane.XZ ? Quaternion.LookRotation(direction, Vector3.up) : Quaternion.AngleAxis(Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg, Vector3.forward);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
        }
        void Move(Vector3 delta)
        {
            float step = Mathf.Min(delta.magnitude, moveSpeed * (PhaseTwo ? phaseTwoSpeedMultiplier : 1f) * Time.deltaTime);
            Vector3 candidate = transform.position + delta.normalized * step;
            if (Planar(candidate - spawn).magnitude <= arenaRadius) transform.position = candidate;
        }
        void Play(string state, float blend = .12f, bool force = false)
        {
            if (!force && currentState == state) return;
            currentState = state;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            int hash = Animator.StringToHash("Base Layer." + state);
            if (!animator.HasState(0, hash)) return;
            if (blend <= 0f) animator.Play(hash, 0, 0f); else animator.CrossFadeInFixedTime(hash, blend, 0, 0f);
        }
        IEnumerator Attack(string state, bool slam)
        {
            busy = true;
            float speed = PhaseTwo ? phaseTwoSpeedMultiplier : 1f;
            if (animator != null) animator.speed = speed;
            float duration = Mathf.Max(.12f, (slam ? jumpLength : state == "AttackLeft" ? leftLength : rightLength) / speed);
            float impact = duration * (slam ? slamImpact : slashImpact);
            float radius = slam ? slamRange : slashRange;
            Vector3 origin = transform.position;
            Vector3 facing = movementPlane == MovementPlane.XZ ? transform.forward : transform.up;
            ShowRing(origin, radius, slam);
            Play(state, .06f, true);
            yield return new WaitForSeconds(impact);
            HideRing();
            PlaySound(slam ? slamSound : slashSound);
            if (player != null && !IsDead)
            {
                Vector3 d = Planar(player.position - origin);
                if (d.magnitude <= radius && (slam || d.sqrMagnitude < .001f || Vector3.Dot(facing.normalized,d.normalized) >= .15f))
                    DamagePlayer(Mathf.RoundToInt((slam ? slamDamage : slashDamage) * (PhaseTwo ? phaseTwoDamageMultiplier : 1f)));
            }
            yield return new WaitForSeconds(Mathf.Max(.02f, duration - impact));
            if (animator != null) animator.speed = 1f;
            nextAttack = Time.time + recovery / speed;
            busy = false; action = null; Play("Idle");
        }

        // Public int signature matches the common TakeDamage(int) convention.
        public void TakeDamage(int damage) { ApplyDamage(damage); }
        public void ApplyDamage(float damage)
        {
            if (IsDead || damage <= 0 || float.IsNaN(damage)) return;
            CurrentHealth = Mathf.Max(0, CurrentHealth - Mathf.Max(1, Mathf.RoundToInt(damage)));
            Engaged = true;
            if (CurrentHealth <= 0) { Die(); return; }
            if (!PhaseTwo && CurrentHealth <= maxHealth * phaseTwoAt)
            {
                PhaseTwo = true; PlaySound(phaseSound); onPhaseTwo.Invoke();
            }
            // Do not interrupt attacks on every hit; otherwise rapid weapons can stun-lock the boss.
            if (!busy && Time.time >= nextFlinch)
            {
                nextFlinch = Time.time + 1.5f;
                action = StartCoroutine(Flinch());
            }
        }
        IEnumerator Flinch()
        {
            busy = true; PlaySound(hurtSound); Play("Hit", .05f, true);
            yield return new WaitForSeconds(Mathf.Max(.12f, hitLength));
            busy = false; action = null; Play("Idle");
        }
        void Die()
        {
            if (IsDead) return;
            IsDead = true; Engaged = false; busy = true;
            if (action != null) StopCoroutine(action);
            HideRing();
            if (hitCollider3D != null) hitCollider3D.enabled = false;
            if (hitCollider2D != null) hitCollider2D.enabled = false;
            if (animator != null) animator.speed = 1f;
            PlaySound(deathSound); Play("Death", .06f, true);
            action = StartCoroutine(FinishDeath());
        }
        IEnumerator FinishDeath() { yield return new WaitForSeconds(Mathf.Max(.1f, deathLength) + .1f); onDefeated.Invoke(); action = null; }
        void PlaySound(AudioClip clip) { if (audioSource != null && clip != null) audioSource.PlayOneShot(clip); }

        void DamagePlayer(int amount)
        {
            // Prefer an explicit interface, then recognize common health scripts without requiring a project dependency.
            MonoBehaviour[] behaviours = player.GetComponentsInParent<MonoBehaviour>(true);
            if (TryDamage(behaviours, amount) || TryDamage(player.GetComponentsInChildren<MonoBehaviour>(true), amount)) return;
            onPlayerDamage.Invoke(amount);
            if (logMissingDamageReceiver && !warned && onPlayerDamage.GetPersistentEventCount() == 0)
            { warned = true; Debug.LogWarning("Spider Queen: no compatible player TakeDamage(int/float) method found. Wire On Player Damage or implement ISpiderQueenDamageReceiver.", this); }
        }
        bool TryDamage(MonoBehaviour[] components, int amount)
        {
            foreach (MonoBehaviour b in components)
                if (b != null && b is ISpiderQueenDamageReceiver receiver) { receiver.ReceiveSpiderQueenDamage(amount, transform.position); return true; }
            // Prefer known health components if present.
            for (int pass = 0; pass < 2; pass++)
            foreach (MonoBehaviour b in components)
            {
                if (b == null) continue;
                Type t = b.GetType(); bool known = t.Name == "SkeletonController2D" || t.Name == "PlayerHealth";
                if ((pass == 0) != known) continue;
                MethodInfo m = t.GetMethod("TakeDamage", Flags, null, new Type[] { typeof(int) }, null);
                object arg = amount;
                if (m == null) { m = t.GetMethod("TakeDamage", Flags, null, new Type[] { typeof(float) }, null); arg = (float)amount; }
                if (m != null) { m.Invoke(b, new object[] { arg }); return true; }
            }
            return false;
        }

        void ShowRing(Vector3 center, float radius, bool slam)
        {
            if (!showTelegraphs) return;
            if (ring == null)
            {
                GameObject g = new GameObject("Attack Warning (runtime)"); g.transform.SetParent(transform, false);
                ring = g.AddComponent<LineRenderer>(); ring.useWorldSpace = true; ring.loop = true; ring.positionCount = 64;
                ring.widthMultiplier = .075f; ring.numCornerVertices = 2;
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                if (shader != null) { ringMaterial = new Material(shader); ring.material = ringMaterial; }
            }
            Color c = slam ? new Color(1f,.18f,.6f,1f) : new Color(1f,.43f,.08f,1f);
            ring.startColor = ring.endColor = c;
            if (ringMaterial != null) { if (ringMaterial.HasProperty("_Color")) ringMaterial.SetColor("_Color", c); if (ringMaterial.HasProperty("_BaseColor")) ringMaterial.SetColor("_BaseColor", c); }
            for (int i=0;i<64;i++) { float a = i * 2f * Mathf.PI / 64f; Vector3 offset = movementPlane == MovementPlane.XZ ? new Vector3(Mathf.Cos(a)*radius,.06f,Mathf.Sin(a)*radius) : new Vector3(Mathf.Cos(a)*radius,Mathf.Sin(a)*radius,-.04f); ring.SetPosition(i,center+offset); }
            ring.enabled = true;
        }
        void HideRing() { if (ring != null) ring.enabled = false; }
        void OnDestroy() { if (ringMaterial != null) Destroy(ringMaterial); }
        void OnDisable() { if (action != null) StopCoroutine(action); action = null; HideRing(); if (!IsDead) { busy = false; currentState = null; if (animator != null) animator.speed = 1f; } }
        void OnGUI()
        {
            if (!showHealthBar || (!Engaged && !IsDead) || IsDead) return;
            float w = Mathf.Min(Screen.width*.68f, 760f), x = (Screen.width-w)/2f, y = 26f;
            GUIStyle label = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.height/36,16,30), fontStyle = FontStyle.Bold };
            GUI.Label(new Rect(x,y,w,36), PhaseTwo ? "SPIDER QUEEN — ENRAGED" : "SPIDER QUEEN",label);
            Color old = GUI.color; GUI.color = new Color(.11f,.08f,.12f,.95f); GUI.DrawTexture(new Rect(x,y+37,w,19),Texture2D.whiteTexture);
            GUI.color = PhaseTwo ? new Color(.78f,.16f,.52f) : new Color(.72f,.14f,.13f); GUI.DrawTexture(new Rect(x+2,y+39,(w-4)*Mathf.Clamp01((float)CurrentHealth/Mathf.Max(1,maxHealth)),15),Texture2D.whiteTexture); GUI.color = old;
        }
        [ContextMenu("Test: Deal 100 damage (Play Mode)")] void TestDamage() { if (Application.isPlaying) TakeDamage(100); }
        [ContextMenu("Test: Trigger phase two (Play Mode)")] void TestPhase() { if (Application.isPlaying && !PhaseTwo && !IsDead) TakeDamage(Mathf.Max(1,CurrentHealth - Mathf.FloorToInt(maxHealth*phaseTwoAt))); }
        [ContextMenu("Test: Defeat boss (Play Mode)")] void TestDeath() { if (Application.isPlaying) TakeDamage(CurrentHealth); }
        void OnDrawGizmosSelected() { Gizmos.color = new Color(1,.3f,.15f,.5f); Gizmos.DrawWireSphere(transform.position,slashRange); Gizmos.color = new Color(.8f,.1f,.8f,.5f); Gizmos.DrawWireSphere(transform.position,slamRange); }
    }
}

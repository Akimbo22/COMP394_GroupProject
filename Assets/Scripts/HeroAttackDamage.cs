
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SpiderQueenFinalBoss;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class HeroAttackDamage : MonoBehaviour
{
    [Header("Player Reference")]
    public HeroController heroController;

    [Header("Attack Damage")]
    public int attack1Damage = 25;
    public int attack2Damage = 40;

    [Header("Attack Detection")]
    [Tooltip("Optional attack point. Leave empty to use player forward.")]
    public Transform attackOrigin;

    public float forwardOffset = 1.4f;
    public float hitHeight = 1.0f;
    public float hitRadius = 1.5f;

    public LayerMask enemyLayers = ~0;

    [Header("Automatic Attack Damage")]
    public bool autoDetectAttackButtons = true;
    public bool useAnimationEventTiming = false;

    [Header("Attack Timing")]
    public float attack1HitDelay = 0.25f;
    public float attack2HitDelay = 0.35f;

    public float attack1Cooldown = 0.8f;
    public float attack2Cooldown = 1.0f;

    [Header("Spider Queen Settings")]
    public bool canDamageSpiderQueen = true;

    [Header("Debug")]
    public bool enableDebugKey = true;
    public bool showDebugMessages = true;

    private CharacterController playerCharacterController;

    private float nextAttackTime = 0f;
    private int currentAttackType = 0;
    private bool attackAlreadyHit = false;

    private void Awake()
    {
        if (heroController == null)
        {
            heroController =
                GetComponentInParent<HeroController>();
        }

        if (heroController != null)
        {
            playerCharacterController =
                heroController.GetComponent<CharacterController>();
        }
        else
        {
            Debug.LogError(
                "HeroAttackDamage: HeroController not found!",
                this);
        }
    }

    private void Update()
    {
        if (heroController == null)
            return;

        if (heroController.IsDead)
            return;

        if (enableDebugKey && DebugAttackPressed())
        {
            DealDamage(attack1Damage);
            return;
        }

        if (!autoDetectAttackButtons)
            return;

        if (heroController.IsRolling)
            return;

        if (Time.time < nextAttackTime)
            return;

        if (playerCharacterController != null &&
            !playerCharacterController.isGrounded)
        {
            return;
        }

        if (Attack1Pressed())
        {
            BeginAttack(
                1,
                attack1HitDelay,
                attack1Cooldown);
        }
        else if (Attack2Pressed())
        {
            BeginAttack(
                2,
                attack2HitDelay,
                attack2Cooldown);
        }
    }

    // --------------------------------------------------
    // START ATTACK
    // --------------------------------------------------

    private void BeginAttack(
        int attackType,
        float hitDelay,
        float cooldown)
    {
        currentAttackType = attackType;
        attackAlreadyHit = false;

        nextAttackTime =
            Time.time + Mathf.Max(0.01f, cooldown);

        if (showDebugMessages)
        {
            Debug.Log(
                "HeroAttackDamage: Started Attack " +
                attackType,
                this);
        }

        if (!useAnimationEventTiming)
        {
            StartCoroutine(
                DelayedAttackHit(attackType, hitDelay));
        }
    }

    private IEnumerator DelayedAttackHit(
        int attackType,
        float delay)
    {
        yield return new WaitForSeconds(
            Mathf.Max(0f, delay));

        TryApplyAttackHit(attackType);
    }

    // --------------------------------------------------
    // ANIMATION EVENTS
    // --------------------------------------------------

    public void Attack1Hit()
    {
        TryApplyAttackHit(1);
    }

    public void Attack2Hit()
    {
        TryApplyAttackHit(2);
    }

    private void TryApplyAttackHit(int attackType)
    {
        if (heroController == null)
            return;

        if (heroController.IsDead ||
            heroController.IsRolling)
            return;

        if (currentAttackType != attackType)
            return;

        if (attackAlreadyHit)
            return;

        attackAlreadyHit = true;

        int damage =
            attackType == 1
                ? attack1Damage
                : attack2Damage;

        DealDamage(damage);
    }

    // --------------------------------------------------
    // DETECT ENEMIES AND BOSSES
    // --------------------------------------------------

    private void DealDamage(int damage)
    {
        if (heroController == null ||
            heroController.IsDead ||
            damage <= 0)
        {
            return;
        }

        Transform playerRoot = heroController.transform;

        Vector3 hitCenter = GetHitCenter(playerRoot);

        Physics.SyncTransforms();

        Collider[] hits = Physics.OverlapSphere(
            hitCenter,
            hitRadius,
            enemyLayers,
            QueryTriggerInteraction.Collide);

        HashSet<EnemyController> damagedEnemies =
            new HashSet<EnemyController>();

        HashSet<SpiderQueenBoss> damagedBosses =
            new HashSet<SpiderQueenBoss>();

        var damagedTrolls = new HashSet<TrollBossEncounter.TrollBoss>();
        int enemiesHit = 0;

        foreach (Collider hit in hits)
        {
            if (hit == null)
                continue;

            // Ignore the player's own colliders.
            if (hit.transform.IsChildOf(playerRoot))
                continue;

            // ------------------------------------------
            // SPIDER QUEEN FINAL BOSS
            // ------------------------------------------

            // TROLL BOSS INTEGRATION V1
            var troll = hit.GetComponentInParent<TrollBossEncounter.TrollBoss>();
            if (troll != null)
            {
                if (troll.IsDead || !IsInFront(playerRoot, hit.ClosestPoint(hitCenter))) continue;
                if (!damagedTrolls.Add(troll)) continue;
                int before = troll.CurrentHealth;
                troll.TakeDamage(damage);
                enemiesHit++;
                if (showDebugMessages) Debug.Log("TROLL BOSS HIT! Damage: " + (before - troll.CurrentHealth) + " | Remaining HP: " + troll.CurrentHealth, troll);
                continue;
            }

            SpiderQueenBoss queen =
                hit.GetComponentInParent<SpiderQueenBoss>();

            if (queen != null)
            {
                if (!canDamageSpiderQueen || queen.IsDead)
                    continue;

                // Use the closest collider point instead
                // of the center of this large boss.
                Vector3 closestPoint =
                    hit.ClosestPoint(hitCenter);

                if (!IsInFront(playerRoot, closestPoint))
                    continue;

                // Prevent multiple hits from one swing.
                if (!damagedBosses.Add(queen))
                    continue;

                var previousHealth = queen.CurrentHealth;

                queen.TakeDamage(damage);

                var appliedDamage =
                    previousHealth - queen.CurrentHealth;

                enemiesHit++;

                if (showDebugMessages)
                {
                    Debug.Log(
                        "SPIDER QUEEN HIT! Damage: " +
                        appliedDamage +
                        " | Remaining HP: " +
                        queen.CurrentHealth,
                        queen);
                }

                continue;
            }

            // ------------------------------------------
            // NORMAL ENEMIES
            // ------------------------------------------

            EnemyController enemy =
                hit.GetComponentInParent<EnemyController>();

            if (enemy == null || enemy.IsDead)
                continue;

            if (!IsInFront(
                playerRoot,
                enemy.transform.position))
            {
                continue;
            }

            if (!damagedEnemies.Add(enemy))
                continue;

            enemy.TakeDamage(damage);

            enemiesHit++;

            if (showDebugMessages)
            {
                Debug.Log(
                    "Hero hit " + enemy.name +
                    " for " + damage + " damage. " +
                    "Enemy HP: " + enemy.CurrentHealth,
                    enemy);
            }
        }

        if (enemiesHit == 0 && showDebugMessages)
        {
            Debug.Log(
                "HeroAttackDamage: Attack missed. " +
                "Overlapping colliders: " + hits.Length +
                ". Check attack range, facing, layers " +
                "and enemy hitboxes.",
                this);
        }
    }

    // --------------------------------------------------
    // FACING CHECK
    // --------------------------------------------------

    private bool IsInFront(
        Transform playerRoot,
        Vector3 targetPosition)
    {
        Vector3 direction =
            targetPosition - playerRoot.position;

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            return true;

        Vector3 forward = playerRoot.forward;
        forward.y = 0f;

        return Vector3.Dot(
            forward.normalized,
            direction.normalized) >= 0f;
    }

    // --------------------------------------------------
    // HIT AREA
    // --------------------------------------------------

    private Vector3 GetHitCenter(Transform playerRoot)
    {
        if (attackOrigin != null)
            return attackOrigin.position;

        return playerRoot.position +
               Vector3.up * hitHeight +
               playerRoot.forward * forwardOffset;
    }

    private void OnDrawGizmosSelected()
    {
        Transform root =
            heroController != null
                ? heroController.transform
                : transform.root;

        Vector3 center = GetHitCenter(root);

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(center, hitRadius);
    }

    // --------------------------------------------------
    // INPUT
    // --------------------------------------------------

#if ENABLE_INPUT_SYSTEM

    private static bool Attack1Pressed()
    {
        return
            (Mouse.current != null &&
             Mouse.current.leftButton.wasPressedThisFrame) ||
            (Gamepad.current != null &&
             Gamepad.current.buttonWest.wasPressedThisFrame);
    }

    private static bool Attack2Pressed()
    {
        return
            (Mouse.current != null &&
             Mouse.current.rightButton.wasPressedThisFrame) ||
            (Gamepad.current != null &&
             Gamepad.current.buttonNorth.wasPressedThisFrame);
    }

    private static bool DebugAttackPressed()
    {
        return Keyboard.current != null &&
               Keyboard.current.jKey.wasPressedThisFrame;
    }

#else

    private static bool Attack1Pressed()
    {
        return Input.GetMouseButtonDown(0);
    }

    private static bool Attack2Pressed()
    {
        return Input.GetMouseButtonDown(1);
    }

    private static bool DebugAttackPressed()
    {
        return Input.GetKeyDown(KeyCode.J);
    }

#endif
}


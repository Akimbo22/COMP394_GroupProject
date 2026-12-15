using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using SpiderQueenFinalBoss;

// Attach to the same GameObject as HeroController.
// Call BeginSwing from HeroController.StartAttack after accepting the attack.
[DisallowMultipleComponent]
public sealed class SpiderQueenMeleeBridge : MonoBehaviour
{
    [Header("Damage (match your existing weapon damage)")]
    [Min(1)] public int attack1Damage = 25;
    [Min(1)] public int attack2Damage = 40;
    [Header("3D melee reach")]
    [Min(0.1f)] public float reach = 2.6f;
    [Min(0f)] public float height = 1f;
    [Range(0f, 180f)] public float halfAngle = 75f;
    public LayerMask targetLayers = ~0;
    [Header("Impact timing (fraction of attack duration)")]
    [Range(0f, 0.95f)] public float attack1Impact = 0.35f;
    [Range(0f, 0.95f)] public float attack2Impact = 0.45f;
    public bool logHits = true;

    private Coroutine pendingSwing;
    private readonly HashSet<SpiderQueenBoss> damaged = new HashSet<SpiderQueenBoss>();

    public void BeginSwing(bool heavy, float duration, Func<bool> stillAttacking = null)
    {
        if (!isActiveAndEnabled) return;
        if (pendingSwing != null) StopCoroutine(pendingSwing);
        float delay = Mathf.Max(0.001f, duration * (heavy ? attack2Impact : attack1Impact));
        pendingSwing = StartCoroutine(ImpactAfter(delay, heavy ? attack2Damage : attack1Damage, stillAttacking));
    }

    private IEnumerator ImpactAfter(float delay, int damage, Func<bool> stillAttacking)
    {
        yield return new WaitForSeconds(delay);
        pendingSwing = null;
        if (stillAttacking != null && !stillAttacking()) yield break;
        HitQueen(damage);
    }

    private void HitQueen(int damage)
    {
        // The queen's AI moves its root transform directly. Sync before querying it.
        Physics.SyncTransforms();
        Vector3 origin = transform.position + Vector3.up * height;
        Vector3 facing = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Collider[] hits = Physics.OverlapSphere(origin, reach, targetLayers, QueryTriggerInteraction.Collide);
        damaged.Clear();
        foreach (Collider hit in hits)
        {
            if (hit == null) continue;
            SpiderQueenBoss queen = hit.GetComponentInParent<SpiderQueenBoss>();
            if (queen == null || queen.IsDead || !queen.isActiveAndEnabled || damaged.Contains(queen)) continue;
            Vector3 closest = hit.ClosestPoint(origin);
            Vector3 delta = closest - origin;
            if (delta.sqrMagnitude > reach * reach) continue;
            Vector3 flat = Vector3.ProjectOnPlane(delta, Vector3.up);
            if (flat.sqrMagnitude > 0.0001f && facing.sqrMagnitude > 0.0001f && Vector3.Angle(facing, flat) > halfAngle) continue;
            damaged.Add(queen);
            int before = queen.CurrentHealth;
            queen.TakeDamage(Mathf.Max(1, damage));
            if (logHits) Debug.Log($"[Spider Queen] Damage: {before - queen.CurrentHealth}; HP: {before} -> {queen.CurrentHealth}/{queen.maxHealth}", queen);
        }
        if (logHits && damaged.Count == 0) Debug.Log("[Spider Queen] Swing did not reach a living queen. Check capsule bounds, facing, reach and target layers.", this);
    }

    private void OnDisable()
    {
        if (pendingSwing != null) StopCoroutine(pendingSwing);
        pendingSwing = null;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * height, reach);
    }
}

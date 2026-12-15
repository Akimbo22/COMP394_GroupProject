using System.Collections;
using UnityEngine;

namespace BookendsEnemies
{
    // Inherits the existing Bookends enemy: HeroAttackDamage already recognizes it.
    [DisallowMultipleComponent]
    public sealed class BookendsAnimatedEnemy : EnemyController
    {
        [Header("Second Attack")]
        public bool useSecondAttack = true;
        [Min(1)] public int secondAttackDamage = 20;
        [Min(0f)] public float secondAttackWindup = 0.4f;
        [Min(0.1f)] public float secondAttackCooldown = 1.5f;
        [Header("Animation Safety")]
        public bool chaseUsesRun = true;
        public bool lockFacingDuringAttack = true;
        public bool lockVisualRoot = true;
        public Transform animatedRoot;
        private Vector3 visualPosition;
        private Quaternion visualRotation;
        private Vector3 visualScale;
        private bool visualReady;
        private bool nextIsSecond;
        private bool attackLocked;
        private Quaternion attackFacing;
        private static readonly int Variant = Animator.StringToHash("BookendsAttackVariant");
        private static readonly int MoveBlend = Animator.StringToHash("BookendsMove");

        protected override void Start()
        {
            base.Start();
            if (animator != null)
            {
                animator.applyRootMotion = false;
                if (animatedRoot == null) animatedRoot = animator.transform;
            }
            if (animatedRoot != null && animatedRoot != transform && animatedRoot.IsChildOf(transform))
            {
                visualPosition = animatedRoot.localPosition;
                visualRotation = animatedRoot.localRotation;
                visualScale = animatedRoot.localScale;
                visualReady = true;
            }
        }

        protected override void Update()
        {
            base.Update();
            // The base controller supplies gravity and collision-aware movement.
            // It already stops chasing while an attack is in progress.
            if (attackLocked && lockFacingDuringAttack && !IsDead)
                transform.rotation = attackFacing;
        }

        protected override void FollowPlayer()
        {
            if (animator != null) animator.SetFloat(MoveBlend, chaseUsesRun ? 1f : 0f);
            base.FollowPlayer();
        }

        protected override void Patrol()
        {
            if (animator != null) animator.SetFloat(MoveBlend, 0f);
            base.Patrol();
        }

        protected override IEnumerator AttackPlayer()
        {
            canAttack = false;
            bool second = useSecondAttack && nextIsSecond;
            nextIsSecond = useSecondAttack && !nextIsSecond;
            if (animator != null) animator.SetInteger(Variant, second ? 1 : 0);
            int originalDamage = attackDamage;
            float originalWindup = attackWindup;
            float originalCooldown = attackCooldown;
            if (second)
            {
                attackDamage = secondAttackDamage;
                attackWindup = secondAttackWindup;
                attackCooldown = Mathf.Max(secondAttackCooldown, secondAttackWindup);
            }
            attackFacing = transform.rotation;
            attackLocked = true;
            try
            {
                // Reuse original range checks, audio, PlayerHealth and cooldown.
                IEnumerator attack = base.AttackPlayer();
                while (attack.MoveNext()) yield return attack.Current;
            }
            finally
            {
                attackDamage = originalDamage;
                attackWindup = originalWindup;
                attackCooldown = originalCooldown;
                attackLocked = false;
                canAttack = !IsDead;
            }
        }

        private void LateUpdate()
        {
            // Only the visual child is anchored, never the actual enemy root.
            if (!lockVisualRoot || !visualReady || animatedRoot == null) return;
            animatedRoot.localPosition = visualPosition;
            animatedRoot.localRotation = visualRotation;
            animatedRoot.localScale = visualScale;
        }

        [ContextMenu("Test: Deal 25 damage (Play Mode)")]
        private void TestDamage()
        {
            if (!Application.isPlaying) return;
            TakeDamage(25);
            Debug.Log(name + " remaining HP: " + CurrentHealth, this);
        }
    }
}

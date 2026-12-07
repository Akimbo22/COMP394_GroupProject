using UnityEngine;

// Attached only to the two generated Imp attack states, not to your enemies.
public sealed class ImpAttackAlternator : StateMachineBehaviour
{
    public bool nextAttackIsSecond;
    private static readonly int UseAttack2 = Animator.StringToHash("UseAttack2");

    public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        animator.SetBool(UseAttack2, nextAttackIsSecond);
    }
}

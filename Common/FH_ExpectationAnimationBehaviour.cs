using UnityEngine;

namespace FH
{
    public class FH_ExpectationAnimationBehaviour : SlotSymbolAnimationBehaviour
    {
        [SerializeField] private FH_ExpectationAnimation expectationAnimation;

        protected override SlotSymbolAnimation GetPooledInstance()
        {
            return ObjectPoolManager<FH_ExpectationAnimation>.Spawn();
        }
        protected override ANIMATION UpdateAnimationParameters<ANIMATION>(ANIMATION revealAnimation)
        {
            FH_ExpectationAnimation eAnim = revealAnimation as FH_ExpectationAnimation;
            eAnim.duration = expectationAnimation.duration;
            //eAnim.easeStyle = expectationAnimation.easeStyle;
            eAnim.scale = expectationAnimation.scale;
            return eAnim as ANIMATION;
        }
    }
}

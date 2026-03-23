namespace FH
{
    using UnityEngine;

    public class FH_RevealOutSlotAnimationBehaviour : SlotSymbolAnimationBehaviour
    {
        [SerializeField] protected FH_SlotSymbolRevealOutAnimation _revealAnimation;

        public AnimationCurve Curve {
            get => _revealAnimation.movementCurve;
            set => _revealAnimation.movementCurve = value;
        }

        protected override SlotSymbolAnimation GetPooledInstance()
        {
            return ObjectPoolManager<FH_SlotSymbolRevealOutAnimation>.Spawn();
        }

        protected override ANIMATION UpdateAnimationParameters<ANIMATION>(ANIMATION revealAnimation)
        {
            FH_SlotSymbolRevealOutAnimation rAnim = revealAnimation as FH_SlotSymbolRevealOutAnimation;
            rAnim.duration = _revealAnimation.duration;
            rAnim.endPosOffset = _revealAnimation.endPosOffset;
            rAnim.motionBlurAmountMultiplier = _revealAnimation.motionBlurAmountMultiplier;
            rAnim.movementCurve = _revealAnimation.movementCurve;
            return rAnim as ANIMATION;
        }
    }
}

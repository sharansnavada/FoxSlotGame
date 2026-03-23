namespace FH
{
    using UnityEngine;

    public class FH_RevealInSlotAnimationBehaviour : SlotSymbolAnimationBehaviour
    {
        [SerializeField] protected FH_SlotSymbolRevealInAnimation revealAnimation;
        public float OverShootDuration
        {
            get => revealAnimation.overshootDuration;
            set => revealAnimation.overshootDuration = value;
        }

		protected override SlotSymbolAnimation GetPooledInstance()
        {
            return ObjectPoolManager<FH_SlotSymbolRevealInAnimation>.Spawn();
        }

        protected override ANIMATION UpdateAnimationParameters<ANIMATION>(ANIMATION revealAnimation)
        {
            FH_SlotSymbolRevealInAnimation rAnim = revealAnimation as FH_SlotSymbolRevealInAnimation;
            rAnim.startPosOffset = this.revealAnimation.startPosOffset;
            rAnim.globalSpeed = this.revealAnimation.globalSpeed;
            rAnim.speed = this.revealAnimation.speed;
            rAnim.decay = this.revealAnimation.decay;
            rAnim.frequency = this.revealAnimation.frequency;
            rAnim.amplitude = this.revealAnimation.amplitude;
            rAnim.overshootDuration = this.revealAnimation.overshootDuration;
            rAnim.motionBlurAmount = this.revealAnimation.motionBlurAmount;
            rAnim.fallEaseStyle = this.revealAnimation.fallEaseStyle;
            rAnim.overshootEaseStyle = this.revealAnimation.overshootEaseStyle;
            return rAnim as ANIMATION;
        }
    }
}

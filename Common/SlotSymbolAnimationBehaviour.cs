namespace FH
{
    using UnityEngine;

    public abstract class SlotSymbolAnimationBehaviour : MonoBehaviour
    {
        /// <summary>
        /// Returns a instance from the pool with updated parameters from inspector
        /// </summary>
        /// <returns></returns>
        public virtual SlotSymbolAnimation GetAnimation()
        {
            return UpdateAnimationParameters(GetPooledInstance());
        }
        /// <summary>
        /// Updates the instance object passed with inspector parameters 
        /// </summary>
        /// <param name="revealAnimation"></param>
        /// <returns></returns>
        protected abstract ANIMATION UpdateAnimationParameters<ANIMATION>(ANIMATION revealAnimation)
            where ANIMATION : SlotSymbolAnimation, new();

        protected abstract SlotSymbolAnimation GetPooledInstance();
    }
}

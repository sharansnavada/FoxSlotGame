using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;

namespace FH
{
    public class FH_GridSlotSymbol : FH_GridSlotSymbolBase
    {
        [HideInInspector] public SlotSymbolAnimationBehaviour expectationAnimationBehaviour;
        private FH_ExpectationAnimation expectationAnimation;
        private IDDescriptor expectationIDDescriptor = new IDDescriptor("expectation");
        private IDDescriptor landingIDDescriptor = new IDDescriptor("landing");
        protected IDDescriptor idleBreakerIDDescriptor = new IDDescriptor("idlebreaker");
        protected IDDescriptor staticIDDescriptor = new IDDescriptor("static");
        protected IDDescriptor upgradeIDDescriptor = new IDDescriptor("upgrade");

        public event System.Action OnCollectEndEvent;
        public event System.Action OnCollectBeginEvent;
        
        protected override void Awake()
        {
            base.Awake();
            OnAppearEndEvent += DE_GridSlotSymbol_OnAppearEndEvent;
        }

        private void DE_GridSlotSymbol_OnAppearEndEvent()
        {
            if (Symbol != SymbolType.collectable1) return;
            spriteAnimationController.Play(landingIDDescriptor.idHash, GetSymbolHash(), host: AbstractGameController.Instance);
        }

        public override void Expect()
        {
            base.Expect();
            expectationAnimation = expectationAnimationBehaviour.GetAnimation() as FH_ExpectationAnimation;
            expectationAnimation.Play(this);

            if (Symbol != SymbolType.bonus2) return;

            spriteAnimationController.Play(expectationIDDescriptor.idHash, GetSymbolHash(), loops: -1,
                host: AbstractGameController.Instance);
        }
        public override void ResetAnimation()
        {
            base.ResetAnimation();
            StopExpect();
        }

        public void StopExpect()
        {
            expectationAnimation?.Stop(this); //Stops the animation and its coroutines
            expectationAnimation?.Release(); //Releases instance back to the object pool
            expectationAnimation = null;

            if (Symbol != SymbolType.bonus2) return;
            spriteAnimationController.SetAnimation(idleIDDescriptor.idHash, SymbolTypeMapper.GetHashFromType(Symbol));
        }

        public void PlayIdleBreaker(int loops = 0)
        {
            spriteAnimationController.Play(idleBreakerIDDescriptor.idHash, SymbolTypeMapper.GetHashFromType(Symbol), loops: loops, onEnd: () =>
            {
                spriteAnimationController.externalControlled = true;
                spriteAnimationController.SetNormalizedTime(0);
                spriteAnimationController.externalControlled = false;
            });
        }

        public void PlayStaticAnim()
        {
            spriteAnimationController.Play(staticIDDescriptor.idHash, GetSymbolHash(), host: AbstractGameController.Instance);
        }

        public bool HasIdleBreakerAnimation()
        {
            List<ObjectAnimationsDefinition<Sprite, string>> libraryObjects = spriteAnimationController.Library.GetObjects(GetSymbolHash());

            if (libraryObjects.Count > 0)
            {
                ObjectAnimationsDefinition<Sprite, string> defaultObject = libraryObjects[0];

                if (defaultObject != null)
                {
                    for (int i = 0; i < defaultObject.Animations.Count; i++)
                    {
                        var animation = defaultObject.Animations[i];

                        if (animation.HashID.Equals(idleBreakerIDDescriptor.idHash))
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public void InvokeOnCollectEndEvent()
        {
            OnCollectEndEvent?.Invoke();
        }

        public void PlayAnimation(IDDescriptor animationID)
        {
            spriteAnimationController.Play(animationID.idHash, SymbolTypeMapper.GetHashFromType(Symbol));
        }

        private void OnCollectDirectorStopped(PlayableDirector playableDirector)
        {
            playableDirector.stopped -= OnCollectDirectorStopped;
            InvokeOnCollectEndEvent();
        }

        public virtual void Collect()
        {
            TriggerAnimation();
        }

        public void InvokeOnCollectBeginEvent()
        {
            OnCollectBeginEvent?.Invoke();
        }

        public void PlayUpgradeAnimation()
        {
            spriteAnimationController.Play(upgradeIDDescriptor.idHash, GetSymbolHash(), host: AbstractGameController.Instance);
        }

        public void SetSpriteMask(bool insideMask)
        {
            m_SpriteRenderer.maskInteraction =insideMask? SpriteMaskInteraction.VisibleInsideMask : SpriteMaskInteraction.None;
        }
    }
}

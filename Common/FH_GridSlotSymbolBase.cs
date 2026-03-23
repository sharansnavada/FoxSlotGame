namespace FH
{
    using System;
    using UnityEngine;

    public class FH_GridSlotSymbolBase : SpriteSlotSymbolBase
    {
        public event Action<float> OnSymbolTriggerAnimationUpdate;

        protected IDDescriptor idleIDDescriptor = new("idle");
        protected IDDescriptor triggerIDDescriptor = new("trigger");
        protected IDDescriptor idleTriggeredIDDescriptor = new("idleTriggered");

        [HideInInspector] public SlotSymbolAnimationBehaviour revealInAnimationBehaviour;
        [HideInInspector] public SlotSymbolAnimationBehaviour revealOutAnimationBehaviour;

        public Vector3 defaultRenderLocalPosition { protected set; get; }

        protected Material symbolMaterial;
        protected int motionBlurPropertyID;

        protected SlotSymbolAnimation revealInAnimation;
        protected SlotSymbolAnimation revealOutAnimation;

        protected SpriteAnimationController spriteAnimationController;

        private int lastAnimationState;

        protected override void Awake()
        {
            base.Awake();

            spriteAnimationController = GetComponent<SpriteAnimationController>();
            symbolMaterial = render.sharedMaterial;
            motionBlurPropertyID = Shader.PropertyToID("_Amount");
            SetMotionBlurAmount(0);

            defaultRenderLocalPosition = render.transform.localPosition;
        }

        public override void SetSymbol(SymbolType type)
        {
            base.SetSymbol(type);
            spriteAnimationController.SetAnimation(idleIDDescriptor.idHash, SymbolTypeMapper.GetHashFromType(Symbol));
            lastAnimationState = idleIDDescriptor.idHash;
        }

        public void SetIdleAnimation()
        {
            spriteAnimationController.SetAnimation(idleIDDescriptor.idHash, SymbolTypeMapper.GetHashFromType(Symbol));
            lastAnimationState = idleIDDescriptor.idHash;
        }

        public override void Appear(bool immediate = false)
        {
            revealInAnimation = revealInAnimationBehaviour.GetAnimation();
            revealInAnimation.Play(this);
        }
        public virtual void OnSymbolLanded() { }
        public override void AppearRaw()
        {
            InvokeOnAppearBeginEvent();
            ResetAnimation();
            InvokeOnAppearEndEvent();
        }

        public override void Hide()
        {
            ResetAnimation();
            revealOutAnimation = revealOutAnimationBehaviour.GetAnimation();
            revealOutAnimation.Play(this);
        }
        public void HideRaw()
        {
            ResetAnimation();
            color = new Color(1, 1, 1, 0);
        }

        public void SetMotionBlurAmount(float amount) //Sets material motion blur amount variable
        {
            symbolMaterial.SetVector(motionBlurPropertyID,
                            new Vector4(0, amount, 0, 0));
        }

        public override void ResetAnimation()
        {
            if (scaleToCoroutine != null) StopCoroutine(scaleToCoroutine);
            if (colorCoroutine != null) StopCoroutine(colorCoroutine);
            if (moveToCoroutine != null) StopCoroutine(moveToCoroutine);

            revealOutAnimation?.Stop(this); //Stops the animation and its coroutines
            revealOutAnimation?.Release(); //Releases instance back to the object pool
            revealOutAnimation = null;

            revealInAnimation?.Stop(this); //Stops the animation and its coroutines
            revealInAnimation?.Release(); //Releases instance back to the object pool
            revealInAnimation = null;

            localPosition = defaultRenderLocalPosition;
            scale = defaultRenderScale;
            color = Color.white;
        }

        public override void TriggerAnimation()
        {
            TriggerAnimation(0);
        }

        public void TriggerAnimation(int loops)
        {
            InvokeOnTriggerBeginEvent();

            lastAnimationState = triggerIDDescriptor.idHash;
            spriteAnimationController.Play(triggerIDDescriptor.idHash, GetSymbolHash(), onUpdate: onSymbolAnimUpdate, loops: loops, host: AbstractGameController.Instance, onEnd: () =>
            {
                if (Symbol != SymbolType.bonus1 && Symbol!=SymbolType.wild1)
                {
                    spriteAnimationController.externalControlled = true;
                    spriteAnimationController.SetNormalizedTime(0);
                    spriteAnimationController.externalControlled = false;
                }
                InvokeOnTriggerEndEvent();
            });
            void onSymbolAnimUpdate((float normalizedTime, float time, int frame) result)
            {
                OnSymbolTriggerAnimationUpdate?.Invoke(result.normalizedTime);
            }
        }
        protected virtual int GetSymbolHash()
        {
            return SymbolTypeMapper.GetHashFromType(Symbol);
        }

        private void OnApplicationQuit()
        {
            SetMotionBlurAmount(0);
        }
    }
}

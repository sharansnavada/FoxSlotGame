namespace FH
{
    using UnityEngine;

    [System.Serializable]
    public class FH_SlotSymbolRevealOutAnimation : SlotSymbolAnimation
    {
        public Vector3 endPosOffset;
        public float duration;
        public AnimationCurve movementCurve;
        public float motionBlurAmountMultiplier;

        public override void Play<SLOTSYMBOL>(SLOTSYMBOL slotsymbol)
        {
            float lastV = 0;

            Vector3 deafultPosition = (slotsymbol as FH_GridSlotSymbolBase).defaultRenderLocalPosition;

            slotsymbol.localPosition = deafultPosition; //Ensures symbols default grid position 

            slotsymbol.InvokeOnHideBeginEvent(); //Triggers start hide event

            slotsymbol.MoveTo(duration,
                0,
                endPosOffset,
                interpolator: Interpolator.Get(movementCurve),
                onUpdate: onMoveUpdate,
                onEnd: onEnd);


            void onMoveUpdate(float t, float v) //Sets motion blur amount based on symbol animation time
            {
                float velocity = (v - lastV) / Time.smoothDeltaTime;
                (slotsymbol as FH_GridSlotSymbolBase).SetMotionBlurAmount(velocity * motionBlurAmountMultiplier);
                lastV = v;
            }

            void onEnd()
            {
                slotsymbol.InvokeOnHideEndEvent();
                Stop(slotsymbol);
            }
        }
        public override void Stop<SLOTSYMBOL>(SLOTSYMBOL slotsymbol)
        {
            (slotsymbol as FH_GridSlotSymbolBase).SetMotionBlurAmount(0);
        }
        public override void Release()
        {
            ObjectPoolManager<FH_SlotSymbolRevealOutAnimation>.Despawn(this);
        }
    }
}


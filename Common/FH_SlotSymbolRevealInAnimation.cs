namespace FH
{
    using JazzDev.Easing;
    using UnityEngine;

    [System.Serializable]
    public class FH_SlotSymbolRevealInAnimation : SlotSymbolAnimation
    {
        private Coroutine moveToCoroutine;
        public Vector3 startPosOffset;
        public float globalSpeed = 1;
        public float speed = 35f;
        public float decay = 8f;
        public float frequency = 1.25f;
        public float amplitude = 1.25f;
        public float overshootDuration = 1f;
        public float motionBlurAmount = 200;
        public EaseStyle fallEaseStyle = EaseStyle.Linear;
        public EaseStyle overshootEaseStyle = EaseStyle.Linear;
        public override void Play<SLOTSYMBOL>(SLOTSYMBOL slotsymbol)
        {
            Vector3 deafultPosition = (slotsymbol as FH_GridSlotSymbolBase).defaultRenderLocalPosition;

            slotsymbol.localPosition = deafultPosition + startPosOffset; //Sets symbols position above grid

            slotsymbol.InvokeOnAppearBeginEvent(); //Triggers start appear event

            if (moveToCoroutine != null) slotsymbol.StopCoroutine(moveToCoroutine);

            moveToCoroutine = slotsymbol.StartCoroutine(CoroutineAnimationUtil.OvershootMovement(startPosOffset,
                deafultPosition,
                globalSpeed: globalSpeed,
                speed: speed,
                decay: decay,
                frequence: frequency,
                amplitude: amplitude,
                overshootDuration: overshootDuration,
                movementEaseStyle: fallEaseStyle,
                overshootEaseStyle: overshootEaseStyle,

                result: (Vector3 result, Vector3 velocity) =>
                {
                    slotsymbol.localPosition = result;
                    (slotsymbol as FH_GridSlotSymbolBase).SetMotionBlurAmount((velocity.y / Time.smoothDeltaTime) * motionBlurAmount);
                },

                onEndMovement: () =>
                {
                    (slotsymbol as FH_GridSlotSymbolBase).OnSymbolLanded();
                    slotsymbol.InvokeOnAppearEndEvent();
                },

                onEndOvershoot: () =>
                {
                    Stop(slotsymbol);
                }));

        }

        public override void Stop<SLOTSYMBOL>(SLOTSYMBOL slotsymbol)
        {
            if (moveToCoroutine != null) slotsymbol.StopCoroutine(moveToCoroutine);
            moveToCoroutine = null;
            FH_GridSlotSymbolBase sSymbol = slotsymbol as FH_GridSlotSymbolBase;
            sSymbol.SetMotionBlurAmount(0);
            sSymbol.localPosition = sSymbol.defaultRenderLocalPosition;
        }

        public override void Release()
        {
            ObjectPoolManager<FH_SlotSymbolRevealInAnimation>.Despawn(this);
        }
    }
}


using _Core._Scripts.Utility;
using System.Collections;
using UnityEngine;

namespace FH
{
    [System.Serializable]
    public class FH_ExpectationAnimation : SlotSymbolAnimation
    {
        public float duration = 1f;
        public Vector3 scale = Vector3.one * 1.05f;
        Coroutine expectationCoroutine;

        public override void Play<SLOTSYMBOL>(SLOTSYMBOL slotsymbol)
        {
            slotsymbol.InvokeOnExpectationBeginEvent(); //Triggers start appear event

            if (expectationCoroutine != null) slotsymbol.StopCoroutine(expectationCoroutine);

            IEnumerator updateRoutine()
            {
                float transition = 0;
                while (true)
                {
                    if (transition < 1f) transition += Time.smoothDeltaTime;
                    float t = Mathf.PingPong(Time.timeSinceLevelLoad * (1f / duration), 1f);
                    Vector3 scaleValue = Vector3.Lerp(slotsymbol.defaultRenderScale, scale, t);
                    Vector3 finalScale = Vector3.Lerp(slotsymbol.defaultRenderScale, scaleValue, transition);
                    slotsymbol.scale = finalScale;
                    yield return YieldInstructionUtility.WaitForUpdate;
                }
            }

            expectationCoroutine = slotsymbol.StartCoroutine(updateRoutine());
        }
        public override void Stop<SLOTSYMBOL>(SLOTSYMBOL slotsymbol)
        {
            if (expectationCoroutine != null)
            {
                slotsymbol.StopCoroutine(expectationCoroutine);
                slotsymbol.InvokeOnExpectationEndEvent();
            }
            expectationCoroutine = null;
            slotsymbol.scale = Vector3.one;
        }
        public override void Release()
        {
            ObjectPoolManager<FH_ExpectationAnimation>.Despawn(this);
        }
    }
}

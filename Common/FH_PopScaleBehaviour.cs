using UnityEngine;

namespace FH
{
    public class FH_PopScaleBehaviour : MonoBehaviour
    {
        private Coroutine scaleRoutine;
        [SerializeField] private Vector3 defaultScale = Vector3.one;
        [SerializeField] private float popDuration;
        [SerializeField] private AnimationCurve popCurve;

        public void Pop(MonoBehaviour host)
        {
            if (scaleRoutine != null) host.StopCoroutine(scaleRoutine);

            scaleRoutine = host.StartCoroutine(CoroutineUtility.CurveRoutine(popDuration, popCurve, (t, v) =>
            {
                this.transform.localScale = defaultScale * v;
            }));
        }
    }
}

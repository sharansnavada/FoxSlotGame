using System.Collections;
using TMPro;
using UnityEngine;

namespace FH
{
    public abstract class FHPopupValueBase : FH_PopupBase
    {
        //[SerializeField] protected TextMeshProUGUI valueText;
        //public override RoutineCancelToken Show()
        //{
        //    Coroutine coroutine = StartCoroutine(routine());

        //    IEnumerator routine()
        //    {
        //        IsOpen = false;
        //        IsClosing = false; 
        //        PopUpIntroSfx.Play();
        //        yield return appearTimeline.PlayDelayed();
        //        IsOpen = true;
        //        Close();
        //        PopUpOutroSfx.Play();
        //        yield return disappearTimeline.PlayDelayed();
        //        IsOpen = false;
        //        IsClosing = false;
        //    }

        //    RoutineCancelToken routineCancellationToken = new RoutineCancelToken(this, coroutine, setToEndState);

        //    void setToEndState()
        //    {
        //        IsOpen = false;
        //        IsClosing = false;
        //        appearTimeline.Stop();
        //        disappearTimeline.time = disappearTimeline.duration;
        //        disappearTimeline.Evaluate();
        //    }

        //    return routineCancellationToken;
        //}
        //public virtual void SetValue(int value)
        //{
        //    valueText.text = PulltabsUtility.FormatCash(value);
        //}
    }
}

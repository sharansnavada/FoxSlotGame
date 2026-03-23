using System;
using System.Collections;
using UnityEngine;

namespace FH
{
    public class FH_InfoPanel : InfoPanelBase
    {
        [Header("Double Eagle")]
        [SerializeField] private TMPro.TextMeshProUGUI playsTextInfoPanel;
        [SerializeField] private GenericButton skipButton;

        private int promptOutTriggerID = Animator.StringToHash("Out");

        public GenericButton SkipButton => skipButton;

        public event Action OnSkipButtonPressed;

        private void Awake()
        {
            if (skipButton != null) skipButton.onClickEvent += SkipButton_onClickEvent;
        }
        private void SkipButton_onClickEvent(GenericButton button)
        {
            EnableSkip(false);
            OnSkipButtonPressed?.Invoke();
        }

        public void EnableSkip(bool enable)
        {
            if (skipButton != null)
                skipButton.Disabled = !enable;
        }

        public override void SetPlay(int currentPlay)
        {
            UpdatePlays();
            base.SetPlay(currentPlay);
        }

        public override void SetTotalPlays(int totalPlays)
        {
            UpdatePlays();
            base.SetTotalPlays(totalPlays);
        }
        protected override void UpdatePlays()
        {
            base.UpdatePlays();
            string playsTextValue = string.Format(playsDraftText, currentPlay, totalPlays);
            playsTextInfoPanel?.SetText(playsTextValue);
            InvokeOnPlaysValueChanged(playsTextValue);
        }

        public override void SetTotalWin(int totalWin)
        {
            totalWinText.gameObject.SetActive(totalWin>0);
            base.SetTotalWin(totalWin);
        }

    }
}


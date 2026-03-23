using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using Spine.Unity;

namespace FH
{
    public class FHBonusEndPopup : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI endPopupValue;
        [SerializeField] private SkeletonGraphic endPopupObj;
        [SerializeField] private GameObject growingWinText;
        [SerializeField] private GameObject growingWinSkipBtn;
        [SerializeField] private AnimationReferenceAsset popupInAnim;
        [SerializeField] private AnimationReferenceAsset popupLoopAnim;
        [SerializeField] private AnimationReferenceAsset popupOutAnim;

        [Header("SFX")]
        [SerializeField] private CustomAudioClip popupInSfx;
        [SerializeField] private CustomAudioClip popupLoopSfx;
        [SerializeField] private CustomAudioClip popupOutSfx;

        private const float POPUP_INTRO_WAIT = 0.667f;

        public IEnumerator ShowEndPopup(string popupVal)
        {
            endPopupValue.text = popupVal;
            endPopupObj.gameObject.SetActive(true);
            endPopupObj.AnimationState.SetAnimation(0, popupInAnim, false);
            PlayClipSafe(popupInSfx);
            growingWinText.SetActive(false);
            growingWinSkipBtn.SetActive(false);
            yield return new WaitForSeconds(POPUP_INTRO_WAIT);
            endPopupObj.AnimationState.SetAnimation(0, popupLoopAnim, true);
            PlayClipSafe(popupLoopSfx);
        }

        public IEnumerator HidePopup()
        {
            endPopupValue.text = "";
            endPopupObj.AnimationState.SetAnimation(0, popupOutAnim, false);
            PlayClipSafe(popupOutSfx);
            yield return new WaitForSeconds(POPUP_INTRO_WAIT);
            endPopupObj.gameObject.SetActive(false);
            growingWinText.SetActive(true);
            growingWinSkipBtn.SetActive(true);
        }

        private void PlayClipSafe(CustomAudioClip clip)
        {
            if (clip == null) return;
            try
            {
                //clip.Play();
            }
            catch
            {
                // Swallow exceptions so audio issues don't break popup flow.
            }
        }
    }
}

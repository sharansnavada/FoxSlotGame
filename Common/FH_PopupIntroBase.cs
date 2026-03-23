using _Core._Scripts.Utility;
using com.pilotgames.cabinet.context;
using com.pilotgames.common.model;
using JazzDev.Pool;
using Spine.Unity;
using System.Collections;
using UnityEngine;

namespace FH
{
    public abstract class FH_PopupIntroBase : MonoBehaviour
    {
        public enum BonusType { BR, RM, RB };

        [Header("Animation")]
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private SkeletonGraphic popupSpineAnim;
        [SpineAnimation, SerializeField] private string br_Intro;
        [SpineAnimation, SerializeField] private string br_Loop;
        [SpineAnimation, SerializeField] private string br_Outro;

        [SpineAnimation, SerializeField] private string rm_Intro;
        [SpineAnimation, SerializeField] private string rm_Loop;
        [SpineAnimation, SerializeField] private string rm_Outro;

        [SpineAnimation, SerializeField] private string rb_Intro;
        [SpineAnimation, SerializeField] private string rb_Loop;
        [SpineAnimation, SerializeField] private string rb_Outro;

        private const float INTRO_WAIT_TIME = 0.667f;

        [Header("SFX - BR")]
        [SerializeField] private CustomAudioClip br_IntroSfx;
        [SerializeField] private CustomAudioClip br_LoopSfx;
        [SerializeField] private CustomAudioClip br_OutroSfx;

        [Header("SFX - RM")]
        [SerializeField] private CustomAudioClip rm_IntroSfx;
        [SerializeField] private CustomAudioClip rm_LoopSfx;
        [SerializeField] private CustomAudioClip rm_OutroSfx;

        [Header("SFX - RB")]
        [SerializeField] private CustomAudioClip rb_IntroSfx;
        [SerializeField] private CustomAudioClip rb_LoopSfx;
        [SerializeField] private CustomAudioClip rb_OutroSfx;

        AudioPoolObject popupLoopAudioObj;

        private void Awake()
        {
            _canvasGroup.alpha = 0;
            popupSpineAnim.AnimationState.ClearTracks();
        }

        // Play using the current explicit intro/loop/outro fields directly (no AnimName helper).
        public IEnumerator PlayPopupAnim(BonusType bonusType)
        {
            if (bonusType == BonusType.RM)
                yield break;
            (string intro, string loop, string outro) = AnimNameLoopParts(bonusType);
            (CustomAudioClip introSfx, CustomAudioClip loopSfx, CustomAudioClip outroSfx) = SfxLoopParts(bonusType);

            _canvasGroup.alpha = 1;

            // play intro (non-loop)
            popupSpineAnim.AnimationState.SetAnimation(0, intro, false);
            PlayClipSafe(introSfx);
            yield return new WaitForSeconds(INTRO_WAIT_TIME);

            // play loop (looping)
            popupSpineAnim.AnimationState.SetAnimation(0, loop, true);
            popupLoopAudioObj = SoundManager.Instance.PlayTimeline(loopSfx, EAudioType.SFX);
            yield return new WaitForSeconds(2f);

            // play outro (non-loop)
            popupSpineAnim.AnimationState.SetAnimation(0, outro, false);
            SoundManager.Instance.StopSource(popupLoopAudioObj);
            PlayClipSafe(outroSfx);
            yield return new WaitForSeconds(INTRO_WAIT_TIME);

            _canvasGroup.alpha = 0;
            popupSpineAnim.AnimationState.SetEmptyAnimation(0, 0);
            yield return null;
        }

        // Returns (intro, loop, outro) for the given bonus type.
        // No null/empty checks — callers / inspector must ensure valid names are provided.
        private (string, string, string) AnimNameLoopParts(BonusType bonusType)
        {
            switch (bonusType)
            {
                case BonusType.BR:
                    return (br_Intro, br_Loop, br_Outro);
                case BonusType.RM:
                    return (rm_Intro, rm_Loop, rm_Outro);
                case BonusType.RB:
                    return (rb_Intro, rb_Loop, rb_Outro);
                default:
                    return (string.Empty, string.Empty, string.Empty);
            }
        }

        // Returns the corresponding CustomAudioClip tuple (intro, loop, outro) for the given bonus type.
        private (CustomAudioClip, CustomAudioClip, CustomAudioClip) SfxLoopParts(BonusType bonusType)
        {
            switch (bonusType)
            {
                case BonusType.BR:
                    return (br_IntroSfx, br_LoopSfx, br_OutroSfx);
                case BonusType.RM:
                    return (rm_IntroSfx, rm_LoopSfx, rm_OutroSfx);
                case BonusType.RB:
                    return (rb_IntroSfx, rb_LoopSfx, rb_OutroSfx);
                default:
                    return (null, null, null);
            }
        }

        // Play helper — safe null check and exception protection so runtime won't be interrupted by audio issues.
        private void PlayClipSafe(CustomAudioClip clip)
        {
            if (clip == null) return;
            try
            {
                clip.Play();
            }
            catch
            {
                // Swallow exceptions — audio failures shouldn't break animations.
            }
        }
    }
}

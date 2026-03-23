using _Core._Scripts.Utility;
using com.pilotgames.cabinet.context;
using com.pilotgames.common.model;
using JazzDev.Pool;
using Spine.Unity;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Video;

namespace FH
{
    public abstract class FH_BonusBase : BonusBase
    {
        protected Coroutine bonusMainCoroutine;
        [SerializeField] protected GameObject[] baseGameObjs;
        [SerializeField] protected string bonusLightsName;
        [SerializeField] protected GameObject bonusParentScene;
        [SerializeField] protected float transitionInWaitTime;
        [SerializeField] protected float transitionOutWaitTime;
        [SerializeField] protected float transitionInEndWaitTime;

        [Header("Camera/Canvas")]
        [SerializeField] private List<Camera> bonusCameras;
        [SerializeField] protected Canvas bonusUICanvas;
        [SerializeField] protected bool pauseVideo = false;
        [SerializeField] protected SkeletonGraphic characterSkeleton;

        [Header("Popups")]
        [SerializeField] protected FH_PopupIntroBase m_WelcomePopup;
        [SerializeField] protected FHBonusEndPopup m_EndPopup;
        [SerializeField] protected FH_PopupIntroBase.BonusType bonusType;

        [field: SerializeField] public GenericButton m_SkipButton { get; private set; }
        
        [SerializeField] protected float videoSpeed;

        public event Action<FH_BonusBase> OnBonusTransitionInPointReachEvent;
        public event Action<FH_BonusBase> OnBonusTransitionOutPointReachEvent;

        protected FHGameController gameController => GameController.InstanceAs<FHGameController>();
        protected FH_GridData m_GridData => gameController.currentData as FH_GridData;

        protected bool isSkipped;
        protected bool skipByRevealBtn = false;
        protected Coroutine mainRoutine;
        private WaitWhile waitWhileBonusRunning;

        private AudioPoolObject soundBGMSfx;
        public Action<string> OnPlaysUpdated;

        [Header("Transition")]
        [SerializeField] protected UIRawImageVideoPlayer m_TransitionVideoPlayer;
        [SerializeField] protected VideoClip m_TranstionInClip;
        [SerializeField] protected VideoClip m_TranstionOutClip;
        [Header("SFX")]
        [SerializeField] protected CustomAudioClip m_TransitionInSfx;
        [SerializeField] protected CustomAudioClip m_TransitionOutSfx;

        protected CabinetLightController cabinetLightController;
        protected static bool isPlaying;

        public static bool IsPlaying => isPlaying;

        protected virtual void Awake()
        {
            OnBonusTransitionInPointReachEvent += OnBonusTransitionInPointReach;
            OnBonusTransitionOutPointReachEvent += OnBonusTransitionOutPointReach;
            OnTransitionInEndEvent += PlaySoundTrack;
            OnTransitionOutStartEvent += StopSoundTrack;
            OnTransitionInStartEvent += PauseBaseGameBG;
            OnTransitionOutEndEvent += PlayBaseGameBG;
            OnBonusEndedEvent += PlayIdleLights;
            if (m_SkipButton != null) m_SkipButton.onClick.AddListener(Skip);
            SetBonusRendering(false);
            waitWhileBonusRunning = new WaitWhile(() => bonusMainCoroutine != null && isSkipped == false);

            //if (m_TapToContinueBtn != null)
            //    m_TapToContinueBtn.onClick.AddListener(StartMainRoutine);
            //if (m_RevealBtn != null)
            //    m_RevealBtn.onClick.AddListener(Skip);
        }

        private void EnableTapToStart()
        {
            //if (m_TapToContinueBtn != null)
            //    m_TapToContinueBtn.gameObject.SetActive(true);
            //if (m_RevealBtn != null)
            //    m_RevealBtn.gameObject.SetActive(true);
            //if (m_ORBtn != null)
            //    m_ORBtn.gameObject.SetActive(true);
        }
        private void PlayIdleLights(bool value)
        {
            cabinetLightController.Play("BaseGame_Idle");
        }
        protected override void Start()
        {
            isPlaying = false;
            base.Start();
            cabinetLightController = AbstractGameLayout.InstanceAs<GameLayout>().cabinetLightController;
            bonusParentScene.gameObject.SetActive(false);
        }

        public override void Setup()
        {
            if (isPlaying)
                return;
            isPlaying = true;
            isSkipped = false;
            cabinetLightController.Play(bonusLightsName);
            bonusParentScene.gameObject.SetActive(true);
            StartCoroutine(MainRoutineInternal());
        }
        protected void SetBaseGameActiveState(bool activeState)
        {
            if (baseGameObjs.Length > 0)
            {
                foreach (var obj in baseGameObjs)
                {
                    obj.SetActive(activeState);
                }
            }
        }
        protected void OnBonusTransitionInPointReach(FH_BonusBase bonus)
        {
            SetBonusRendering(true);
        }

        //protected virtual IEnumerator PlayPrizePopup(int totalWin)
        //{
        //    if (endPopupSpine == null || m_PopupIntro == null || m_PopupLoop == null || m_PopupOutro == null)
        //        yield break;
        //    // Play intro animation
        //    endPopupSpine.AnimationState.SetAnimation(0, m_PopupIntro, false);
        //    // Set win and prize text
        //    SetTotalWin(totalWin);
        //    InvokeOnBonusEndedEvent();
        //    // Set congratulation text
        //    if (congratulationText != null)
        //        congratulationText.text = congratsMessage;
        //    // Wait for intro animation to finish
        //    yield return new WaitForSpineAnimationComplete(endPopupSpine.AnimationState.GetCurrent(0));
        //    // Play loop animation
        //    endPopupSpine.AnimationState.SetAnimation(0, m_PopupLoop, true);
        //    yield return new WaitForSeconds(3.5f);
        //    // Play outro animation
        //    endPopupSpine.AnimationState.SetAnimation(0, m_PopupOutro, false);
        //    // Clear popup and texts
        //    if (congratulationText != null)
        //        congratulationText.text = string.Empty;
        //    if (prizeText != null)
        //        prizeText.text = string.Empty;
        //    yield return WaitForSecondsCustom.Get(m_PopupOutro.Animation.Duration);
        //}
        //protected void SetTotalWin(int totalWin)
        //{
        //    if (winText != null)
        //        winText.text = totalWin < 1 ? string.Empty : PulltabsUtility.FormatCash(totalWin);
        //    if (prizeText != null)
        //        prizeText.text = totalWin < 1 ? string.Empty : PulltabsUtility.FormatCash(totalWin);
        //}
        protected void OnBonusTransitionOutPointReach(FH_BonusBase bonus)
        {
            SetBonusRendering(false);
        }
        protected void StartMainRoutine()
        {
            if(bonusMainCoroutine != null)
                StopCoroutine(bonusMainCoroutine);
            bonusMainCoroutine = StartCoroutine(MainRoutine());
        }
        private void PlayBaseGameBG()
        {
            if (pauseVideo && characterSkeleton != null)
            {
                characterSkeleton.AnimationState.SetAnimation(0, "Idle", true);
            }
        }
        private void PauseBaseGameBG()
        {
            if (pauseVideo && characterSkeleton != null)
            {
                characterSkeleton.AnimationState.ClearTrack(0);
            }
        }
        protected virtual IEnumerator MainRoutineInternal()
        {
            yield return BeginRoutine();
            logger.PLAYER_DEBUG(GameLogCategory.GAME_FEATURE, "Start Main sequence Bonus");
            StartMainRoutine();
            yield return waitWhileBonusRunning;
        }

        protected abstract IEnumerator MainRoutine();

        private IEnumerator BeginRoutine()
        {
            yield return m_WelcomePopup.PlayPopupAnim(bonusType);
            yield return WaitForSecondsCustom.Get(transitionInWaitTime);
            logger.PLAYER_DEBUG(GameLogCategory.GAME_FEATURE, "Start In Transition");
            InvokeOnTransitionInStartEvent();
            yield return TransitionInRoutineInternal();
            GameTerminal.Instance.hardwareControl.contextEnter(ControlContext.BONUS_SELECT_PLAY_BUTTONS, OnHardwareControlEvent);
            EnableTapToStart();
            yield return WaitForSecondsCustom.Get(transitionInEndWaitTime);
            InvokeOnTransitionInEndEvent();
            InvokeOnBonusStartedEvent();
        }
        protected abstract IEnumerator TransitionInRoutineInternal();

        //protected void SetIntroBonusText(string text)
        //{
        //    if (welcomePopupText != null && text != string.Empty)
        //        welcomePopupText.SetText(BONUS_START_TEXT + text + BONUS_END_TEXT);
        //}

        //protected virtual IEnumerator ShowIntroRoutine()
        //{
        //    if (welcomePopup != null && welcomeIntroPopup != null && welcomeLoopPopup != null && welcomeOutroPopup != null)
        //    {
        //        welcomePopup.gameObject.SetActive(true);
        //        welcomePopup.AnimationState.SetAnimation(0, welcomeIntroPopup, false);
        //        yield return new WaitForSpineAnimationComplete(welcomePopup.AnimationState.GetCurrent(0));

        //        welcomePopup.AnimationState.SetAnimation(0, welcomeLoopPopup, true);
        //        yield return new WaitForSeconds(2);

        //        welcomePopup.AnimationState.SetAnimation(0, welcomeOutroPopup, false);
        //        yield return new WaitForSpineAnimationComplete(welcomePopup.AnimationState.GetCurrent(0));
        //        welcomePopup.gameObject.SetActive(false);
        //        welcomePopup.ClearState();
        //    }
        //}

        protected virtual IEnumerator EndRoutine()
        {
            int totalWin = m_GridData != null ? m_GridData.totalPrize : 0;
            // 2. Show the popup animation and prize
            //yield return PlayPrizePopup(totalWin);
            yield return WaitForSecondsCustom.Get(transitionOutWaitTime);
            logger.PLAYER_DEBUG(GameLogCategory.GAME_FEATURE, "Start OUT Transition");
            InvokeOnTransitionOutStartEvent();
            yield return TransitionOutRoutineInternal();
            isPlaying = false;
            InvokeOnTransitionOutEndEvent();
            bonusParentScene.gameObject.SetActive(false);

        }
        protected abstract IEnumerator TransitionOutRoutineInternal();

        protected void SetBonusRendering(bool enabled)
        {
            if (bonusCameras.Count > 0)
            {
                foreach (var cam in bonusCameras)
                    cam.enabled = enabled;
            }
            if (bonusUICanvas != null)
            {
                bonusUICanvas.enabled = enabled;
                if (bonusUICanvas.worldCamera != null)
                {
                    bonusUICanvas.worldCamera.enabled = enabled;

                }
            }
        }

        public override void PlaySoundTrack()
        {
            SoundManager.Instance.StopTrack();
            soundBGMSfx = SoundManager.Instance.PlayTimeline(soundtrack);
        }
        public void StopSoundTrack() => SoundManager.Instance.StopSource(soundBGMSfx);

        protected void InvokeOnBonusTransitionInPointReach() => OnBonusTransitionInPointReachEvent?.Invoke(this);

        protected void InvokeOnBonusTransitionOutPointReach() => OnBonusTransitionOutPointReachEvent?.Invoke(this);

        protected virtual void Skip()
        {
            logger.PLAYER_DEBUG(GameLogCategory.GAME_FEATURE, "Bonus Skipped");
            if (bonusMainCoroutine != null) StopCoroutine(bonusMainCoroutine);
            bonusMainCoroutine = null;
            isSkipped = true;
        }

        protected virtual void OnHardwareControlEvent(ControlEvent controlEvent)
        {
            switch (controlEvent.type)
            {
                case ControlEventType.BUTTON_DOWN:
                    if (controlEvent.action == ButtonAction.PLAY || controlEvent.action == ButtonAction.SELECT)
                        OnTapToContinueBtnClick();
                    break;
            }
        }

        protected void OnTapToContinueBtnClick()
        {
            StartMainRoutine();
            GameTerminal.Instance.hardwareControl.contextExit(ControlContext.BONUS_FLASH_SELECT_PLAY_BUTTONS);
        }
    }
}

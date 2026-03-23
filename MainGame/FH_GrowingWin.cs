using _Core._Scripts.Utility;
using JazzDev.Easing;
using JazzDev.Pool;
using Spine;
using Spine.Unity;
using System;
using System.Collections;
using System.Media;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

namespace FH
{
    public class FH_GrowingWin : GrowingWinBase
    {
        public event Action OnGrowingWinEndFadeStarted;

        [SerializeField] protected CustomAudioClip coinsLoopSfx;

        [Header("DE REFERENCES")]
        //[SerializeField] private DE_GrowingWinParticleSystem particleSystem;
        [SerializeField] private GrowingWinLevelSpineData[] levelData;
        [SerializeField] private CanvasGroup mainCanvasGroup;
        [SerializeField] private CanvasGroup skipButtonCanvasGroup;
        [SerializeField] private Transform popupRoot;
        [SerializeField] private Volume[] postEffects;
        [SerializeField] private SkeletonAnimation bgCharacterVideo;

        protected AudioPoolObject coinsSfxTimeline;
        protected AudioPoolObject winSfxTimeline;

        private Coroutine rollupRampSpeedCoroutine;
        private WaitWhile waitWhileLevelChanging;
        private bool isLevelChanging = false;

        private int[] BetMultiplierTiers = new int[] { 15, 60, 100 };
        protected new int maxPrize;

        protected override void Awake()
        {
            base.Awake();
            mainCanvasGroup.alpha = 0;
            mainCanvasGroup.interactable = false;
            mainCanvasGroup.blocksRaycasts = false;
            waitWhileLevelChanging = new WaitWhile(() => isLevelChanging);

            foreach (var postEffect in postEffects)
            {
                postEffect.weight = 0;
            }

           // skipButton.onClick.AddListener(Skip);
        }
        protected override void Start()
        {
            base.Start();

            trackSequence = new SoundManager.TrackSequencePlayer(new CustomAudioClip[] { growingWinLvl1Loop, growingWinLv2Loop, growingWinLv3Loop },
                 0, false, ESequenceType.Track, false);

            for (int i = 0; i < levelData.Length; i++)
            {
                levelData[i].SetEnable(false);
            }
        }

        protected override void Skip()
        {
            base.Skip();
           // skipButton.GetComponentInChildren<TextMeshProUGUI>().color = Color.gray;
            isLevelChanging = false;
            float lerpedPrize = Mathf.Lerp(0, prize, 1);
            OnRollupUpdate(1, Mathf.InverseLerp(0, maxPrize, lerpedPrize));

        }
        protected override float skipButtonAlpha
        {
            get => skipButtonCanvasGroup.alpha;
            set => skipButtonCanvasGroup.alpha = value;
        }
        protected override void SetGrowingLevel(int level)
        {
            SoundManager.Instance.StopSource(winSfxTimeline);
            if (level == 0)
            {
                //trackSequence?.Play(crossfadeDuration: levelsCrossfadeDuration);
                winSfxTimeline = SoundManager.Instance.PlayTimeline(bigWinSfx, EAudioType.MUSIC);
            }
            else if (level == 1)
            {
                //trackSequence?.ToIndex(1, levelsCrossfadeDuration, false);
                winSfxTimeline = SoundManager.Instance.PlayTimeline(superWinSfx, EAudioType.MUSIC);
            }
            else
            {
                //trackSequence?.ToIndex(2, levelsCrossfadeDuration, false);
                winSfxTimeline = SoundManager.Instance.PlayTimeline(megaWinSfx, EAudioType.MUSIC);
            }
        }
        protected override IEnumerator CelebrateCore_Routine(int index, int prize)
        {
            currentLevel = index -1;

            prizeText.text = PulltabsUtility.FormatCash(prize);

            ToogleSkipButtonContext(false);

            //bgCharacterVideo.AnimationState.TimeScale = 0f;
            yield return GrowingWinStart();

            SetGrowingLevel(currentLevel);

            yield return BeforeGrowingWinRollup();

            AudioPoolObject coinsLoopPoolObject = SoundManager.Instance.PlayTimeline(coinsLoop, EAudioType.SFX);

           // rollupRoutine = rollupCoroutineHandler.StartCoroutine(RollupAnimRoutine());

           // yield return endRollupWait;

            SoundManager.Instance.StopSource(coinsLoopPoolObject);
            ToogleSkipButtonContext(false);
            SoundManager.Instance.StopSource(winSfxTimeline);
            //trackSequence?.ToLast(0);

            //yield return AfterGrowingWinRollup();
            StartCoroutine(CoroutineUtility.FloatRoutine(AnimRoutineConfigFloat.Get(1, 0, time: 1f), Interpolator.Get(EaseStyle.CubicEaseInOut), (result) => skipButtonAlpha = result.value));

            yield return GrowingWinEnd();
            //bgCharacterVideo.AnimationState.TimeScale = 1f;
        }


        protected override void OnRollupUpdate(float rollupNormalizedLerpTime, float relativePrizeLerpTime)
        {
            base.OnRollupUpdate(rollupNormalizedLerpTime, relativePrizeLerpTime);
            Vector3 finalScale = Vector3.LerpUnclamped(Vector3.one, Vector3.one * 1.3f, relativePrizeLerpTime);
            prizeText.transform.localScale = finalScale + (Vector3.one * Mathf.PingPong(relativePrizeLerpTime, 0.025f));

        }
        protected override void LevelWillChange(int newLevel, AnimRoutine rollupAnimRoutine)
        {
            isLevelChanging = true;

            rollupCoroutineHandler.StopCoroutine(rollupRampSpeedCoroutine);

            prizeText.text = PulltabsUtility.FormatCash(BetMultiplierTiers[newLevel] * AbstractGameController.Instance.CurrentWager);

            float startSpeed = 0f;

            rollupAnimRoutine.speed = startSpeed;

            //particleSystem.PlayCoin(newLevel);
            //particleSystem.PlayGlow(newLevel);

            rollupCoroutineHandler.StartCoroutine(levelData[newLevel - 1].EndPopup(() =>
            {
                rollupCoroutineHandler.StartCoroutine(levelData[newLevel].StartPopup(() =>
                {
                    base.LevelWillChange(newLevel, rollupAnimRoutine);

                    rollupRampSpeedCoroutine = rollupCoroutineHandler.StartCoroutine(CoroutineUtility.FloatRoutine(AnimRoutineConfigFloat.Get(start: startSpeed, time: 1f), Interpolator.Get(EaseStyle.CubicEaseIn), onUpdate =>
                    {
                        rollupAnimRoutine.speed = onUpdate.value;
                    }, onEnd: () => { isLevelChanging = false; }));
                }));
            }, setActive: false));


        }
        protected override IEnumerator GrowingWinStart()
        {
            FHGameController gameController = AbstractGameController.InstanceAs<FHGameController>();
            maxPrize = gameController.ServerData.GetCurrentPaytable().GetHighestPrizeValue();

            for (int i = 0; i < levelData.Length; i++)
            {
                levelData[i].SetEnable(false);
            }

            popupRoot.transform.localScale = Vector3.one;
            StartCoroutine(levelData[currentLevel].StartPopup());
            //particleSystem.PlayCoin(currentLevel);
            //particleSystem.PlayGlow(currentLevel);
            //coinsSfxTimeline = SoundManager.Instance.PlayTimeline(coinsLoopSfx, EAudioType.SFX);

            prizeText.transform.localScale = Vector3.one;
            if (!IsBonusPlaying())
                prizeText.canvasRenderer.SetAlpha(1f);

            GameLayout.Instance.cabinetLightController.Play("GrowingWin");

            yield return CoroutineUtility.FloatRoutine(0, 1, 1, EaseStyle.CubicEaseInOut, onUpdate =>
            {
                float v = onUpdate.value;
                foreach (var postEffect in postEffects)
                {
                    postEffect.weight = v;
                }
                mainCanvasGroup.alpha = v;
            });

            if (IsBonusPlaying())
            {
                prizeText.gameObject.SetActive(false);
                //skipButton.Disabled = true;
                mainCanvasGroup.interactable = false;
                mainCanvasGroup.blocksRaycasts = false;
            }
            else
            {
                prizeText.gameObject.SetActive(true);
                //skipButton.Disabled = false;
                mainCanvasGroup.interactable = true;
                mainCanvasGroup.blocksRaycasts = true;
            }
            yield break;
        }
        protected override IEnumerator BeforeGrowingWinRollup()
        {
           // skipButton.GetComponentInChildren<TextMeshProUGUI>().color = Color.white;
            StartCoroutine(CoroutineUtility.FloatRoutine(AnimRoutineConfigFloat.Get(0, 1, time: 0.25f), Interpolator.Get(EaseStyle.CubicEaseInOut), (result) => skipButtonAlpha = result.value, onEnd: () =>
            {
                skipButton.Disabled = false;
            }));
            ToogleSkipButtonContext(true);
            yield return base.BeforeGrowingWinRollup();
        }
        protected override IEnumerator GrowingWinEnd()
        {
            yield return waitWhileLevelChanging;

            for (int i = 0; i < levelData.Length; i++)
            {
                if (i == currentLevel)
                {
                    levelData[i].ForcePopupEndState();
                }
                else
                {
                    levelData[i].SetEnable(false);
                }

            }
            //particleSystem.Stop();
            //this.Invoke(1.5f, particleSystem.StopGlow);
            //SoundManager.Instance.StopSource(coinsSfxTimeline);
            yield return WaitForSecondsCustom.Get(3f);

            StartCoroutine(levelData[currentLevel].EndPopup());
            if (!IsBonusPlaying())
                prizeText.CrossFadeAlpha(0, 0.25f, false);
            skipButton.Disabled = true;
            yield return WaitForSecondsCustom.Get(0.5f);

            OnGrowingWinEndFadeStarted?.Invoke();

            yield return CoroutineUtility.FloatRoutine(1, 0, 0.5f, EaseStyle.CubicEaseInOut, onUpdate =>
            {
                float v = onUpdate.value;

                foreach (var postEffect in postEffects)
                {
                    postEffect.weight = v;
                }
                mainCanvasGroup.alpha = v;
            });

            yield return new WaitUntil(() => !IsBonusPlaying());
            //particleSystem.Hide();
            mainCanvasGroup.interactable = false;
            mainCanvasGroup.blocksRaycasts = false;
            GameLayout.Instance.cabinetLightController.Play("BaseGame_Idle");
        }
        protected override IEnumerator AfterGrowingWinRollup()
        {
            if (currentLevel == 0)
            {
                bigWinSfx?.Play();
            }
            else if (currentLevel == 1)
            {
                superWinSfx?.Play();
            }
            else
            {
                megaWinSfx?.Play();
            }

            yield break;
        }
        protected override int GetBigWinLevel(int prizeParam)
        {
            int level = -1;

            for (int i = 0; i < BetMultiplierTiers.Length; i++)
            {
                if (prizeParam >= AbstractGameController.Instance.CurrentWager * BetMultiplierTiers[i]) level = i;
                else break;
            }

            return level;
        }
        private bool IsBonusPlaying()
        {
            return FH_BonusBase.IsPlaying;
        }
        protected override AnimRoutine RollupAnimRoutine()
        {
            float currentWager = (float)AbstractGameController.Instance.CurrentWager / 100f;
            float calculatedDuration = Mathf.Lerp(minTime, maxTime, Mathf.InverseLerp(BetMultiplierTiers[0] * currentWager, maxPrize / 100f, prize / 100f));
            int levels = BetMultiplierTiers.Length - 1;
            int maxBet = BetMultiplierTiers[2];

            AnimRoutine animRoutine = null;

            animRoutine = CoroutineUtility.FloatRoutine(AnimRoutineConfigFloat.Get(0, 1, calculatedDuration), null, onupdate =>
            {
                float lerpValue = onupdate.value;
                float lerpedPrize = Mathf.Lerp(0, prize, lerpValue);
                float normalizedLerpedPrize = lerpedPrize / 100f;

                prizeText.text = PulltabsUtility.FormatCash((int)lerpedPrize);

                OnRollupUpdate(lerpValue, Mathf.InverseLerp(0, maxPrize, lerpedPrize));

                if (currentLevel < levels)
                {
                    if (normalizedLerpedPrize >= BetMultiplierTiers[currentLevel + 1] * currentWager)
                    {
                        currentLevel++;
                        LevelWillChange(currentLevel, animRoutine);
                    }
                }
                if (lerpValue == 1f)
                {
                    rollupRoutine = null;
                }
            });

            return animRoutine;
        }


        [System.Serializable]
        private class GrowingWinLevelSpineData
        {
            [SerializeField] private SkeletonAnimation skeleton;
            [SerializeField] private AnimationReferenceAsset inAnimation;
            [SerializeField] private AnimationReferenceAsset loopAnimation;
            [SerializeField] private AnimationReferenceAsset outAnimation;
            [SerializeField] private CustomAudioClip introSfx;
            [SerializeField] private CustomAudioClip loopSfx;
            [SerializeField] private CustomAudioClip outroSfx;
            protected AudioPoolObject LoopAudio;
            private WaitForSpineAnimationComplete waitForAnimation;

            public void SetEnable(bool value)
            {
                skeleton.gameObject.SetActive(value);
            }
            public IEnumerator StartPopup(Action onLoopAnimationStarted = null)
            {
                SetEnable(true);
                introSfx.Play();
                PlayAnimation(inAnimation, false);
                LoopAudio = SoundManager.Instance.PlayTimeline(loopSfx, EAudioType.MUSIC);
                yield return waitForAnimation;
                onLoopAnimationStarted?.Invoke();
                PlayAnimation(loopAnimation, true);
            }
            public IEnumerator EndPopup(Action onEndPopupEnded = null, bool setActive = true)
            {
                SoundManager.Instance.StopSource(LoopAudio);
                outroSfx.Play();
                PlayAnimation(outAnimation, false);
                yield return WaitForSecondsCustom.Get(0.15f);
                onEndPopupEnded?.Invoke();
                yield return waitForAnimation;

                if (setActive)
                {
                    SetEnable(false);
                }
            }
            public void ForcePopupEndState()
            {
                SetEnable(true);
                PlayAnimation(loopAnimation, true);
            }

            private void PlayAnimation(Spine.Animation asset, bool loop)
            {
                skeleton.AnimationState.SetAnimation(0, asset, loop);
                waitForAnimation = new WaitForSpineAnimationComplete(skeleton.AnimationState.GetCurrent(0));
            }
        }
    }
}


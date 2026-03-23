using System;
using System.Collections;
using System.Collections.Generic;
using _Core._Scripts;
using _Core._Scripts.Utility;
using com.pilotgames.common.log;
using FH;
using Spine.Unity;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.VFX;

public class FH_CollectorVisualController : MonoBehaviour
{
    [SerializeField] private GameObject[] columnIndicators;
    private int[] originalSortingOrders;

    [SerializeField] private SymbolType collectorSymbolType;
    public SymbolType CollectorSymbolType => collectorSymbolType;

    [SerializeField] private ChestLevelData chestLevelData;
    [SerializeField] private CustomAudioClip m_InstantRichesCoinShowerAudio;
    [SerializeField] private string lightColor;
    public ChestLevelData ChestData => chestLevelData;

    private static readonly ILog log = LoggerFactory.getLogger(typeof(FH_CollectorVisualController));
    [SerializeField] private float collectDelaySeconds;

    [Header("SFX")]
    [SerializeField] private CustomAudioClip coinMovementCustomAudioClip;
    [SerializeField] private CustomAudioClip coinLandCustomAudioClip;

    private int availableCollectorIndex = 0;
    private float vfxTriggerDelay = 0.75f;
    private float vfxEndDelay = 3f;

    public event Action EvtStateUpdated;
    public event Action<Vector2Int> EvtCollectFinished;
    public Action OnCollectFinished;

    private TimedEvents collectEvents = new TimedEvents();

    private int CoinsToNextLevel = 2;
    private int coinIdx = 0;

    private CabinetLightController cabinetLightController;

    private void Start()
    {
        cabinetLightController = AbstractGameLayout.InstanceAs<GameLayout>().cabinetLightController;

        #region SaveOriginalTicketSortingOrder
        /* Added for the saving original sorting order in the
           case if we want to utilize the sorting order for tickets revealing (bonus 1)*/
        //if (columnIndicators != null)
        //{
        //    originalSortingOrders = new int[columnIndicators.Length];
        //    for (int i = 0; i < columnIndicators.Length; i++)
        //    {
        //        if (columnIndicators[i] != null)
        //        {
        //            var sr = columnIndicators[i].GetComponent<SpriteRenderer>();
        //            if (sr != null)
        //                originalSortingOrders[i] = sr.sortingOrder;
        //        }
        //    }
        //}
        #endregion

        //if (collectorSymbolType != SymbolType.bonus1)
        //{
        //    chestLevelData.PlayIdle();
        //    CoinsToNextLevel = UnityEngine.Random.Range(2, 5);
        //}
    }

    private void Update()
    {
        collectEvents.ProcessEvents();
    }

    public void FillChest()
    {
        if (collectorSymbolType == SymbolType.bonus1)
            return;

        chestLevelData.FillChest();
        SoundManager.Instance.PlaySingle(m_InstantRichesCoinShowerAudio);
    }

    public void CollectSlot(FH_GridSlot slot, Vector2Int coordinate, int coinIndex)
    {
        if (collectorSymbolType == SymbolType.bonus1)
        {
            // Enable the indicator above the column where bonus1 landed
            int column = coordinate.x; // x is the column index (0-4)
            if (columnIndicators != null && columnIndicators.Length > column && columnIndicators[column] != null)
            {
                #region EnableDisableTicketGameobject
                // Uncomment below line if want to enable and disable gameobjects for simpler implementation
                // columnIndicators[column].SetActive(true);
                #endregion

                #region UpdateSortingOrderOfTicket
                // Comment if using the above listed solution.
                var sr = columnIndicators[column].GetComponent<SpriteRenderer>();
                if (sr != null)
                    sr.sortingOrder = originalSortingOrders[column] + 1;
                #endregion
            }
            // Add a visual effect or sound here if needed
            EvtStateUpdated?.Invoke(); // check: use only if we want to notify listeners for bonus1 else remove it.
            return;
        }

        FH_GridSlotSymbol fg2GridSlotSymbol = slot.SlotSymbol as FH_GridSlotSymbol;
        //fg2GridSlotSymbol.OnCollectEndEvent += CollectEventEnded;

        StartCoroutine(CollectRoutine(slot, coordinate));
        //void CollectEventEnded()
        //{
        //    fg2GridSlotSymbol.OnCollectEndEvent -= CollectEventEnded;
        //    StartCoroutine(CollectRoutine(slot, coordinate));
        //}

        collectEvents.AddTimedEvent($"Slot_Collect_{coordinate}", collectDelaySeconds * coinIndex, slot.Collect);
    }

    private IEnumerator CollectRoutine(FH_GridSlot slot, Vector2Int coordinates)
    {
        if (collectorSymbolType == SymbolType.bonus1)
            yield break;

        coinMovementCustomAudioClip?.Play();
        //yield return StartCoroutine(slot.CollectAnimation(collectorPosition[targetCollectorIndex], coordinates));
        cabinetLightController.PlaySequence(lightColor, "BaseGame_Idle", 2.5f);
        yield return StartCoroutine(UpdateCollectorFeedback(coordinates));
        EvtStateUpdated?.Invoke();

    }

    private IEnumerator UpdateCollectorFeedback(Vector2Int coordinates)
    {
        if (collectorSymbolType == SymbolType.bonus1)
            yield break;

        void OnDirectorFinished(Vector2Int coordinates)
        {
            EvtCollectFinished?.Invoke(coordinates);
            coinLandCustomAudioClip?.Play();
        }
        chestLevelData.OnAnimComplete = OnDirectorFinished;
        coinIdx++;
        if (coinIdx >= CoinsToNextLevel)
        {
            coinIdx = 0;

            yield return StartCoroutine(chestLevelData.PlayLevelUpAnimation(coordinates));
        }
        else
        {
            yield return StartCoroutine(chestLevelData.PlayWinAnimation(coordinates));
        }
        OnCollectFinished?.Invoke();
    }
    public void ResetChest()
    {
        if (collectorSymbolType == SymbolType.bonus1)
        {
            OnCollectFinished?.Invoke();
            return;
        }
        chestLevelData.ResetAnim();
        OnCollectFinished?.Invoke();
    }

    public void ResetColumnIndicators()
    {
        #region UtilizeInCaseOfSortingOrderSolution
        if (columnIndicators != null && originalSortingOrders != null)
        {
            for (int i = 0; i < columnIndicators.Length; i++)
            {
                if (columnIndicators[i] != null)
                {
                    var sr = columnIndicators[i].GetComponent<SpriteRenderer>();
                    if (sr != null)
                        sr.sortingOrder = originalSortingOrders[i];
                }
            }
        }
        #endregion

        #region UtilizeInCaseOfGameObjectStatusSolution
        /*
        if (columnIndicators != null)
        {
            foreach (var indicator in columnIndicators)
            {
                if (indicator != null)
                    indicator.SetActive(false);
            }
        }
        */
        #endregion
    }

    public void ForceState(int collectCount)
    {
        EvtStateUpdated?.Invoke();
    }
    public void UpdateCollectorState(int chestLevel)
    {
        if (collectorSymbolType == SymbolType.bonus1)
            return;
        chestLevelData.PlayIdleLevel(chestLevel);
    }

    [Serializable]
    public struct CollectorVisualConfig
    {
        public CanvasGroup CanvasGroup;
        public PlayableDirector Director;
        public VisualEffect triggerVfx;
    }

    [System.Serializable]
    public class ChestLevelData
    {
        public SkeletonAnimation chestSkeleton;
        public SkeletonAnimation zapSkeleton;
        [SerializeField] private List<AnimationReferenceAsset> LevelTransitionAnimations;
        [SerializeField] private List<AnimationReferenceAsset> WinAnimations;
        [SerializeField] private List<AnimationReferenceAsset> IdleAnimations;
        [SerializeField] private List<AnimationReferenceAsset> triggerAnimation;
        [SerializeField] private List<ZapCoordPair> Zaps;
        [SerializeField] private List<CustomAudioClip> CollectorLevelUpCustomAudioClips;
        [SerializeField] private CustomAudioClip zapSFX;
        [SerializeField] private List<CustomAudioClip> fillUpCustomAudioClip;
        [SerializeField] private float m_zapInterval;

        private int animIndex = 0;
        public Action<Vector2Int> OnAnimComplete = null;

        public int ChestFillIndex => animIndex;
        [Serializable]
        private struct ZapCoordPair
        {
            public Vector2Int Coord;
            public AnimationReferenceAsset zapAnim;
        }
        private const float START_DELAY_MAX = 1.5f;
        public void ResetAnim()
        {
            animIndex = 0;
            PlayIdle();
        }
        public void FillChest()
        {
            chestSkeleton.AnimationState.SetAnimation(0, triggerAnimation[0], loop: false);
        }

        public IEnumerator PlayLevelUpAnimation(Vector2Int coord)
        {
            animIndex++;
            if(GameController.InstanceAs<FHGameController>().currentData.bonusIndex == 2)
            {
                animIndex = LevelTransitionAnimations.Count - 1;
            }
            if (animIndex >= LevelTransitionAnimations.Count)
            {
                animIndex = LevelTransitionAnimations.Count - 1;
                yield return PlayWinAnimation(coord);
                yield break;
            }

            if (GetZapAnim(coord))
            {
                zapSkeleton.ClearState();
                zapSkeleton.AnimationState.SetAnimation(0, GetZapAnim(coord), loop: false);
                yield return new WaitForSpineAnimationComplete(zapSkeleton.AnimationState.GetCurrent(0));
                zapSFX.Play();
            }

            CollectorLevelUpCustomAudioClips[animIndex]?.Play();
            chestSkeleton.AnimationState.SetAnimation(0, LevelTransitionAnimations[animIndex], loop: false);
            chestSkeleton.AnimationState.AddAnimation(0, IdleAnimations[animIndex], loop: true, 0f);
            yield return YieldInstructionUtility.RequestWaitForSeconds(1f);
            OnAnimComplete?.Invoke(coord);
        }
        public void PlayIdleLevel(int level)
        {
            animIndex = level;
            chestSkeleton.AnimationState.ClearTracks();
            chestSkeleton.AnimationState.SetAnimation(0, IdleAnimations[animIndex], loop: true);
        }
        public IEnumerator PlayWinAnimation(Vector2Int coord)
        {
            if (GetZapAnim(coord))
            {
                zapSkeleton.ClearState();
                zapSkeleton.AnimationState.SetAnimation(0, GetZapAnim(coord), loop: false);
                yield return new WaitForSpineAnimationComplete(zapSkeleton.AnimationState.GetCurrent(0));
                zapSFX.Play();
            }

            chestSkeleton.AnimationState.ClearTracks();
            chestSkeleton.AnimationState.SetAnimation(0, WinAnimations[animIndex], loop: false);
            fillUpCustomAudioClip[animIndex].Play();
            chestSkeleton.AnimationState.AddAnimation(0, IdleAnimations[animIndex], loop: true, 0f);

            yield return YieldInstructionUtility.RequestWaitForSeconds(1f);
            OnAnimComplete?.Invoke(coord);
        }
        public void PlayIdle()
        {
            chestSkeleton.AnimationState.SetAnimation(0, IdleAnimations[animIndex], loop: true);
        }
        private AnimationReferenceAsset GetZapAnim(Vector2Int coord)
        {
            AnimationReferenceAsset result = null;
            foreach (var zap in Zaps)
            {
                if (coord == zap.Coord)
                    result = zap.zapAnim;
            }
            return result;
        }
    }
}


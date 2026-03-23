using System.Collections.Generic;

namespace FH
{
    using _Core._Scripts.Utility;
    using com.pilotgames.cabinet;
    using com.pilotgames.cabinet.context;
    using com.pilotgames.cabinet.network;
    using com.pilotgames.common.model;
    using Spine.Unity;
    using System;
    using System.Collections;
    using System.Linq;
    using UnityEngine;

    public partial class FHGameController : AbstractGameController
    {
        [field: SerializeField] public FHWinlineController WinlineController { get; private set; }
        [SerializeField] private bool bypassBonus = false;
        [SerializeField] private float idlebreakerInterval = 4f;
        //[SerializeField] private FH_TruePersisitantManager FH_TruePersisitantManager;
        //[SerializeField] private FH_SubstituitionManager substituitionManager;
        public FH_BonusBase[] bonuses = new FH_BonusBase[3];

        private FH_WinlineControllerData winlineControllerData;
        private FH_Grid basegameGrid;

        [Header("Camera/Canvas")]
        [SerializeField] private List<Camera> mainGameCameras;
        [SerializeField] private Canvas mainGameUICanvas;
        private FH_ButtonBar CTButtonBar => buttonBar as FH_ButtonBar;
        private FH_GameLayout FHLayout => layout as FH_GameLayout;
        private FH_Grid CTGrid => grid as FH_Grid;
        private Coroutine idleBreakerRoutine;
        public bool IsGoldMode { get; private set; } = false;

        private bool gameServerInitialized = false;
        private WaitUntil waitUntilGameServer;
        private bool isGameModeChanging;
        public override int BonusCount => 3;

        /// <summary>
        /// Spine GameObject for Reels BG
        /// </summary>
        public SkeletonAnimation ReelsBG;
        /// <summary>
        /// Base Game Reels Spine Animation Clip
        /// </summary>
        public AnimationReferenceAsset BaseReelsBGAnimation;

        public event Action OnWin;
        public static Action OnServerTicketFail;
        public FH_LineInfo lineInfo;
        public Transform BaseGameGridMask;
        public Vector3 BaseGameSpinTimeMaskPos;
        public Vector3 BaseGameSpinTimeMaskScale;
        public Vector3 BaseGameRevealTimeMaskPos;
        public Vector3 BaseGameRevealTimeMaskScale;

        HashSet<SymbolType> bonusTypes = new HashSet<SymbolType>
            {
                SymbolType.bonus1,
                SymbolType.bonus2,
                SymbolType.bonus3
            };
        protected override void Awake()
        {
            waitUntilGameServer = new WaitUntil(() => gameServerInitialized);
            base.Awake();
            SetMainGameRendering(true);
        }


        protected override void Start()
        {
            base.Start();

            basegameGrid = GetGrid<FH_Grid>();
            basegameGrid.OnRevealSymbolsInStartedEvent += RevealInStarted;
            basegameGrid.OnRevealFinishedEvent += RevealInEnded;
            basegameGrid.OnRevealSymbolsOutStartedEvent += BasegameGrid_OnRevealSymbolsOutStartedEvent;
            basegameGrid.BeforeRevealInRoutine = BaseGrid_BeforeRevealInStarted;
            basegameGrid.AfterRevealInRoutine = BaseGrid_AfterRevealInEnded;
            OnWagerChangeEvent += OnWagerChanged;
            SceneLoader.OnLoadScreenFadeStartEvent += ResetWager;
            lineInfo.ShowGoodLuck();
            OnBonusTransitionOutEnd += InvokeOnBonusTransitionInEndEvent;

            for (int i = 0; i < bonuses.Length - 1; i++)
            {
                bonuses[i].OnBonusTransitionInPointReachEvent += OnBonusTransitionInPointReachEvent;
                bonuses[i].OnBonusTransitionOutPointReachEvent += OnBonusTransitionOutPointReachEvent;
            }
        }


        /// <summary>
        ///  Added for Developer Testing. 
        /// </summary>
        private void Update()
        {
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Alpha1)) { Time.timeScale = 1;}
            if (Input.GetKeyDown(KeyCode.Alpha2)) { Time.timeScale = 2; }
            if (Input.GetKeyDown(KeyCode.Alpha3)) { Time.timeScale = 3; }
#endif
        }

        private void ResetWager()
        {
            ChangeWager(0);
            SceneLoader.OnLoadScreenFadeStartEvent -= ResetWager;
        }

        public override void OnActiveGameDataUpdated(Guid guid)
        {
            if (gameServerInitialized == false)
                gameServerInitialized = true;

            base.OnActiveGameDataUpdated(guid);
        }

        private void OnBonusTransitionInPointReachEvent(FH_BonusBase bonus)
        {
            SetMainGameRendering(false);
        }

        private void OnBonusTransitionOutPointReachEvent(FH_BonusBase bonus)
        {
            SetMainGameRendering(true);
        }

        private void SetMainGameRendering(bool enable)
        {
            foreach (Camera cam in mainGameCameras) cam.enabled = enable;
            mainGameUICanvas.enabled = enable;
            mainGameUICanvas.worldCamera.enabled = enable;
        }

        IEnumerator BaseGrid_BeforeRevealInStarted()
        {
            if (currentData != null)
            {

                FH_GridData gData = currentData as FH_GridData;

                //Processing collectors
                if (gData.hasCollectable)
                {
                    var possibleSlotsToCollect = basegameGrid.slotsList.Where(slot => currentData.collectablesData.coordsList.Any(coord => coord == slot.GetCoords()) && slot.Symbol != SymbolType.wild1).ToList();
                }
            }

            yield break;
        }

        public override void PlayLocalGame(int? ticketId = null)
        {
            BaseGameGridMask.localPosition = BaseGameSpinTimeMaskPos;
            BaseGameGridMask.localScale = BaseGameSpinTimeMaskScale;
            foreach (var slot in basegameGrid.slotsList)
            {
                slot.GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(true);
            }
            if (SelectedInputMode == InputMode.Server)
            {
                basegameGrid.RevealRoutine();
            }
            lineInfo.ShowGoodLuck();
            base.PlayLocalGame(ticketId);
        }
        private IEnumerator BaseGrid_AfterRevealInEnded()
        {
            yield break;
        }

        private void BasegameGrid_OnRevealSymbolsOutStartedEvent()
        {
            WinlineController.EndWinlines(false);
        }

        private void OnWagerChanged(int obj)
        {
            WinlineController.EndWinlines(false);
            lineInfo.ShowGoodLuck();
        }

        public override void RevealInEnded()
        {
            StartCoroutine(RevealInEndedRoutine());
        }
        public override void RevealInStarted()
        {
            (grid as FH_Grid).SetFocusedReset();
            base.RevealInStarted();
        }

        private IEnumerator RevealInEndedRoutine()
        {
            winlineControllerData.lineMatchPattern = CurrentPaytable.MainLogic.lineMatchPatterns;
            winlineControllerData.bonusTriggering = currentData.IsBonus;
            BaseGameGridMask.localPosition = BaseGameRevealTimeMaskPos;
            BaseGameGridMask.localScale = BaseGameRevealTimeMaskScale;
            //bool isCollectFinished = false;
            //collectableManager.ProcessCollect(() => isCollectFinished = true);

            //yield return new WaitUntil(() => isCollectFinished);
            //isCollectFinished = false;
            //FH_TruePersisitantManager.ProcessCollect(() => isCollectFinished = true, grid as FH_Grid);

            //yield return new WaitUntil(() => isCollectFinished);
            //isCollectFinished = false;
            if (currentData.totalPrize > 0)
            {
                if (!bypassBonus && currentData.IsBonus)
                {
                    if (currentData.winlinesData != null && currentData.winlinesData.Length > 0)
                    {
                        OnWin?.Invoke();
                        yield return WinlineController.ShowWinlines(basegameGrid.slotsList, currentData.winlinesData, winlineControllerData);
                    }
                    yield return WaitForSecondsCustom.Get(0.25f);
                    WinlineController.EndWinlines(false);

                    SymbolType triggeredSymbol = SymbolType.bonus;
                    for (int i = 0; i < (grid as FH_Grid).slotsList.Count; i++)
                    {
                        var slot = (grid as FH_Grid).slotsList[i];

                        if (bonusTypes.Contains(slot.Symbol))
                        {
                            slot.TriggerAnimation();
                            triggeredSymbol = slot.Symbol;
                        }
                    }

                    if(triggeredSymbol != SymbolType.bonus)
                    {
                        FHLayout.PlaySymbolWinSfx(triggeredSymbol);
                    }

                    yield return WaitForSecondsCustom.Get(1.0f);

                    lineInfo.ClearLineText();
                    StartBonus();
                }
                else
                {
                    if (currentData.winlinesData != null && currentData.winlinesData.Length > 0)
                    {
                        lineInfo.ShowWayWin(currentData.totalPrize);
                        OnWin?.Invoke();
                        yield return WinlineController.ShowWinlines(basegameGrid.slotsList, currentData.winlinesData, winlineControllerData);
                    }


                    AddToWinOutputs(currentData.totalPrize, true);
                    if (currentData.hasCollectable)
                    {
                        yield return WaitForSecondsCustom.Get(0.25f);
                        WinlineController.PauseWinlines(false);
                        WinlineController.ResumeWinlines(false);
                    }

                    //base.RevealInEnded();
                }
            }
            else
                base.RevealInEnded();
        }

        public override void AddToWinOutputs(int amount, bool isAdditive, int comingFrom = 1, bool skipBigwin = false)
        {
            //if (currentData.IsBonus && !InBonus) return;

            InvokeOnPrizeWinEvent();
            layout.UpdateWinOutput(amount, isAdditive, true, comingFrom, skipBigwin);

            if (!gameTerminal.cabinetIntegration || inputMode == InputMode.LocalSamples)
                CashAmount += amount;
        }

        public override void EndBonusReturn(bool addToWinOutputs = true)
        {
            CurrentBonus.OnTransitionOutStartEvent -= InvokeOnBonusTransitionOutStartEvent;
            CurrentBonus.OnTransitionOutEndEvent -= InvokeOnBonusTransitionOutEndEvent;
            CurrentBonus.OnBonusEndedEvent -= EndBonusReturn;

            CurrentBonus.OnTransitionOutStartEvent += InvokeOnBonusTransitionOutStartEvent;
            CurrentBonus.OnTransitionOutEndEvent += InvokeOnBonusTransitionOutEndEvent;
            InBonusScene = false;
            EndBonusSequence(addToWinOutputs);
        }

        public override void OnServerTicketArrival(string rawTicket, int[] balances)
        {
            FH_GridData gridData;
            string ticketStr = rawTicket;

            FH_Grid grid = GetGrid<FH_Grid>();

            gameTerminal.currentTicket = ticketStr;

            gridData = new FH_GridData(ticketStr, new Vector2Int(1, 1), true, true, true, grid.ExpectationSymbols, grid.RemovedSymbolsForScatterExpectations, ServerData.GetCurrentPaytable());
            gridData.bonusIndex = Mathf.Clamp(gridData.bonusIndex, 0, BonusCount);
            //gridData = substituitionManager.ModifyGridData(gridData, gridData.IsBonus);


            RefineGridData(gridData);
            grid.PlayWithData(gridData);
            foreach (var slot in basegameGrid.slotsList)
            {
                slot.GetSlotSymbol<FH_GridSlotSymbol>().SetSpriteMask(true);
            }
            BaseGameGridMask.localPosition = BaseGameSpinTimeMaskPos;
            BaseGameGridMask.localScale = BaseGameSpinTimeMaskScale;
            grid.OnTicketArrival(gridData);

            AssignPrizeIndex(gridData);

            // Uses server 'mid-balance' after wager consumption
            CashAmount = balances[(int)GamePlayResultsAnswer.balanceFieds.MIDDLE_OF_PLAY];
            InvokeOnCashChangeEvent(CashAmount);
            layout.UpdateWinOutput(0, false);
            InvokeOnPlayStartEvent();
        }

        protected override BonusBase GetBonus(int index)
        {
            return bonuses[index];
        }

        protected override GRIDDATA BuildGridData<GRIDDATA>()
        {
            string ticketStr = null;
            if (inputMode == InputMode.LocalSamples)
            {
                if (TryGetComponent<LocalTicketController>(out var localTicket))
                {
                    ticketStr = localTicket.GetNextTicket();
                    GameTerminal.Instance.currentTicket = ticketStr;
                }
            }

            //Uses local tickets as fallback
            if (ticketStr == null)
            {
                TextAsset ticket;
                if (inputMode == InputMode.LocalSamples)
                {
                    Debug.Log("Returned no ticket string, using fallback: [Random Ticket]");
                    ticket = ticketSamples[UnityEngine.Random.Range(0, ticketSamples.Length)];
                }
                else
                    ticket = ticketDummy;
                ticketStr = ticket.text;

                GameTerminal.Instance.currentTicket = ticketStr;
            }

            var gridData = new FH_GridData(ticketStr, new Vector2Int(1, 1), true, true, true, grid.ExpectationSymbols, grid.RemovedSymbolsForScatterExpectations, ServerData.GetCurrentPaytable());
            gridData.bonusIndex = Mathf.Clamp(gridData.bonusIndex, 0, BonusCount);
            //gridData = substituitionManager.ModifyGridData(gridData, gridData.IsBonus);
            return gridData as GRIDDATA;
        }

        protected override void GenerateGridData(string ticket)
        {
            Debug.LogError(ticket);
            var gridData = new FH_GridData(ticket, new Vector2Int(1, 1), TopSymbolsExpectation, UseScatterExpectation, true, grid.ExpectationSymbols, null, ServerData.GetCurrentPaytable());
            gridData.bonusIndex = Mathf.Clamp(gridData.bonusIndex, 0, BonusCount);
            //gridData = substituitionManager.ModifyGridData(gridData, gridData.IsBonus);
            RefineGridData(gridData);
            grid.PlayWithData(gridData);
            AssignPrizeIndex(gridData);
        }

        /// <summary>
        ///
        /// </summary>
        /// <param name="prize"></param>
        /// <returns>
        /// 0 = Low
        /// 1 = Medium
        /// 2 = High
        /// </returns>
        public int GetCommemorationLevel(int prize)
        {
            int currentWager = CurrentWager;

            if (prize <= currentWager * 4)
                return 0;
            else if (prize > currentWager * 4 && prize <= currentWager * 9)
                return 1;
            return 2;
        }

        public override IEnumerator LoadScreenWait()
        {
            yield return waitUntilGameServer;
        }

        public override void OnHardwareControl(ControlEvent controlEvent)
        {
            switch (controlEvent.type)
            {
                case ControlEventType.STATE_UPDATE:

                    bool isOwnerGameIdle = gameTerminal.hardwareControl.ContextOwner == ControlContext.GAME_IDLE;
                    bool inputsAllowed = !controlEvent.state.buttonBarBlocked && isOwnerGameIdle;
                    bool anyHardwareButtonActive = controlEvent.state.playActive || controlEvent.state.selectActive;

                    if (isGameModeChanging == false)
                    {
                        buttonBar.SetButtonsEnabled(inputsAllowed);
                        //if (Cabinet.network.networkManager.currentStatus == com.pilotgames.common.network.NetworkManager.NetworkStatus.ONLINE || !ButtonBar.IsPlaying)
                            ButtonBar.ToggleButtons(inputsAllowed && anyHardwareButtonActive);
                    }

                    if (!isOwnerGameIdle) return;

                    if (MainButtonBar.instance.IsAutoPlayOn)
                    {
                        ButtonBar.ExecutePlaySimulateClick();
                    }
                    //Autoplay calls
                    if (GameTerminal.Instance.isHacksEnabled)
                    {
                        bool autoplayActive = AutoplayTerminal.Instance != null && AutoplayTerminal.Instance.Active;

                        if (autoplayActive)
                        {
                            // Cant play while in jackpot locked mode
                            if (Cabinet.model.jackpotLocked) return;

                            // Cant play when not on enabled state
                            if (!gameTerminal.hardwareControl.containsAny(ControlContext.CABINET_ENABLED)) return;

                            // Check cash and wait for evaluate
                            if (GetCurrWagerAmount() > CashAmount)
                            {
                                if (GameTerminal.Instance.autoplayCashRequested) return;

                                if (GameTerminal.Instance.cabinetIntegration)
                                    GameTerminal.Instance.addAutoplayCash(5000);
                                else
                                    PulltabsPlayer.Instance.SetCashAmount(5000);
                            }
                            else if (AutoplayTerminal.Instance != null && inputsAllowed && anyHardwareButtonActive)
                            {
                                AutoplayTerminal.Instance.ExecuteAutoplayCallback(() =>
                                {
                                    logger.PLAYER_DEBUG(GameLogCategory.AUTOPLAY, "Playing local game");
                                    ButtonBar.ExecutePlaySimulateClick();
                                });
                            }
                        }
                    }

                    break;
                case ControlEventType.BUTTON_DOWN:
                    if (GameTerminal.Instance.isHacksEnabled)
                    {
                        if (AutoplayTerminal.Instance != null && AutoplayTerminal.Instance.Active)
                        {
                            //Dont process any hardware button click if the autoplay is active
                            return;
                        }
                    }

                    if (gameTerminal.hardwareControl.ContextOwner != ControlContext.GAME_IDLE) return;

                    if (controlEvent.action == ButtonAction.CASHOUT)
                    {
                        gameTerminal.screenController.cashOutScreen.Activate();
                    }
                    if (controlEvent.action == ButtonAction.SELECT || controlEvent.action == ButtonAction.PLAY)
                    {
                        ButtonBar.ExecutePlaySimulateClick();
                    }
                    break;
                case ControlEventType.KEY_ON:
                    if (GameTerminal.Instance.isHacksEnabled)
                    {
                        if (AutoplayTerminal.Instance != null && AutoplayTerminal.Instance.Active)
                        {
                            //Dont process any hardware key if the autoplay is active
                            return;
                        }
                    }

                    if (gameTerminal.hardwareControl.ContextOwner != ControlContext.GAME_IDLE) return;

                    if (controlEvent.action == ButtonAction.OPERATOR)
                    {
                        if (GameTerminal.Instance.isHacksEnabled)
                        {
                            if (AutoplayTerminal.Instance != null && !AutoplayTerminal.Instance.Active)
                            {
                                logger.PLAYER_INFO(GameLogCategory.INFRA, "AutoplayTerminal is not active, trigger operator menu");
                                CabinetHelpers.goToOperatorMenu();
                            }
                        }
                        else
                            CabinetHelpers.goToOperatorMenu();
                    }
                    break;
            }
        }

        private void InvokeOnBonusTransitionInEndEvent(BonusBase @base)
        {
            lineInfo.ShowWayWin(currentData.totalPrize);
        }
        public override void OnServerTicketFailed()
        {
            if (SelectedInputMode == InputMode.Server)
                OnServerTicketFail?.Invoke();
        }
    }
}

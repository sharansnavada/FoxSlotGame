using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using TMPro;
using UnityEngine;
using Color = UnityEngine.Color;

namespace FH
{
    public class FH_FreeSpinController : FH_BonusBase
    {
        [SerializeField] private FH_InfoPanel infoPanel; // UI panel for displaying cash/win info

        [Header("Grid References")]
        [SerializeField] private FH_Grid baseGrid;

        [Header("Time Config")]
        [SerializeField] private float delayBeforeNextSpin = 1f;
        [SerializeField] private float delayBeforeFirstSpin = 0.5f;
        [SerializeField] private float winlineWait = 0.25f;
        [SerializeField] private FreePlayConfigData freePlayConfigData;
        [Header("TextMeshPro References")]
        [SerializeField] private List<TextMeshPro> freeSpinLadderTextRefs = new();
        [SerializeField] private List<TextMeshPro> multiplierLadderTextRefs = new();

        public readonly SymbolType FreeSpinSymbol = SymbolType.p11;
        public readonly SymbolType MultiplierSymbol = SymbolType.p10;

        private FH_WinlineControllerData winlineControllerData;
        private FH_FreeplaysData freeplaysData;
        private int currentPlayCount;
        private int currentPrizeWin;
        private int totalPlays;
        private bool isPaylineActive;

        private int multiplierLadderStage = -1;
        private int freeplayLadderStage = -1;

        [SerializeField] private GameObject extraSpinZapPrefab;
        [SerializeField] private Transform extraSpinZapEndPoint;
        private Coroutine endBonusCoroutine;
        private int currentMultiplierBooster = 1;

        public override void Setup()
        {
            base.Setup();
            freeplaysData = m_GridData.freeplaysData as FH_FreeplaysData;
            isPaylineActive = false;
            currentPlayCount = 0;
            currentPrizeWin = 0;
            currentMultiplierBooster = 1;
            //gameController.SetDefaultTextOnLineInfoText();
            infoPanel.OnSkipButtonPressed += Skip;
            infoPanel.SkipButton.Disabled = true;
            totalPlays = (m_GridData?.symbolValues != null) ? m_GridData.symbolValues.Sum() : 0;
            infoPanel.SetTotalPlays(totalPlays);
            infoPanel.SetPlay(0);
            infoPanel.SetTotalWin(0);
            if (!baseGrid.gameObject.activeSelf)
            {
                baseGrid.gameObject.SetActive(true);
            }
            multiplierLadderStage = -1;
            freeplayLadderStage = -1;
            for (int i = 0; i < freeSpinLadderTextRefs.Count; i++)
            {
                int freePlays = freePlayConfigData.Tiers[i].freePlays;
                int multiplier = freePlayConfigData.Tiers[i].multiplier;
                freeSpinLadderTextRefs[i].text = freePlays.ToString();
                multiplierLadderTextRefs[i].text = "x" + multiplier.ToString();
            }
            extraSpinZapPrefab.SetActive(false);
        }

        protected override IEnumerator MainRoutine()
        {
            bool isSpinning = true;
            baseGrid.OnRevealSymbolsInEndedEvent -= () => isSpinning = false;
            baseGrid.OnRevealSymbolsInEndedEvent += () => isSpinning = false;
            yield return new WaitForSeconds(delayBeforeFirstSpin);

            //gameController.SetTopMessage(GetRandomMessageType());
            infoPanel.SkipButton.Disabled = false;

            for (int i = 0; i < freeplaysData.PlaysCount; i++)
            {
                //gameController.SetDefaultTextOnLineInfoText();
                AbstractGridData currentData = freeplaysData.plays[i];
                SetTopMessage(currentData.symbols);
                gameController.BaseGameGridMask.localPosition = gameController.BaseGameSpinTimeMaskPos;
                gameController.BaseGameGridMask.localScale = gameController.BaseGameSpinTimeMaskScale;
                currentMultiplierBooster = 1;
                gameController.lineInfo.ClearLineText();
                baseGrid.PlayWithData(currentData);
                isSpinning = true;

                currentPlayCount++;
                infoPanel.SetPlay(currentPlayCount);

                yield return new WaitUntil(() => !isSpinning);

                gameController.BaseGameGridMask.localPosition = gameController.BaseGameRevealTimeMaskPos;
                gameController.BaseGameGridMask.localScale = gameController.BaseGameRevealTimeMaskScale;

                AbstractGameController.Instance.TakeGameRecall($"Reveal Ended {currentPlayCount}");

                yield return ExtraSpinFunctionality(currentData);
                yield return MultiplierBoosterFunctionality(currentData);

                if (currentData != null && currentData.winlinesData != null && currentData.winlinesData.Length > 0)
                    yield return ShowWinline(currentData);

                yield return new WaitForSeconds(delayBeforeNextSpin);
            }

            infoPanel.SkipButton.Disabled = true;
            infoPanel.SetTotalWin(prize);

            if (endBonusCoroutine != null)
                StopCoroutine(endBonusCoroutine);

            yield return endBonusCoroutine = StartCoroutine(EndRoutine());
            yield break;
        }

        protected override IEnumerator TransitionInRoutineInternal()
        {
            DarkenBaseGridSlots();
            yield return new WaitForEndOfFrame();

            SetBaseGameActiveState(false);
            foreach (var slot in baseGrid.slotsList)
            {
                slot.Darken(false, false);
                (slot as FH_GridSlot).ShowPrize(0);
            }
            SetBonusRendering(true);
        }

        protected override IEnumerator TransitionOutRoutineInternal()
        {
            growingWinParent_RectT.anchoredPosition = featureGrowingWinPos;
            //yield return PlayPrizePopup(prize);

            //grid.SetBlurSprites(false);
            //PlayTransition();
            //yield return new WaitForSeconds(waitForTransitionToCoverScreen);

            //CharacterAnimationManager.SetCharactersStateInBaseGame();
            //infoPanel.gameObject.SetActive(false);
            SetBaseGameActiveState(true);
            SetBonusRendering(false);
            SetBaseGridOnFeatureEnd();
            //gameController.SetTopMessage((TopMessageType)UnityEngine.Random.Range(1, 3));
            //yield return new WaitForSeconds(transitionDuration);

            growingWinParent_RectT.anchoredPosition = defaultGrowingWinPos;
            yield break;
        }

        protected override void Skip()
        {
            base.Skip();
            infoPanel.OnSkipButtonPressed -= Skip;

            if (isPaylineActive)
                gameController.WinlineController.EndWinlines(false);

            //PlayTigerIdleAnimation();
            //grid.SetGridToSpecificSpin(freeplaysData, freeplaysData.PlaysCount - 1);
            infoPanel.SetTotalWin(prize);

            if (endBonusCoroutine != null)
                StopCoroutine(endBonusCoroutine);

            endBonusCoroutine = StartCoroutine(EndRoutine());
        }

        protected override IEnumerator EndRoutine()
        {
            InvokeOnTransitionOutStartEvent();
            yield return m_EndPopup.ShowEndPopup(MoneyFormatter.formatWithoutSpace(prize));
            InvokeOnBonusEndedEvent();
            yield return new WaitForSeconds(5);
            logger.PLAYER_DEBUG(GameLogCategory.GAME_FEATURE, "Start OUT Transition");

            yield return TransitionOutRoutineInternal();


            InvokeOnTransitionOutEndEvent();
            SetBaseGameActiveState(true);
            bonusParentScene.SetActive(false);
            yield return m_EndPopup.HidePopup();
            isPlaying = false;
        }

        private IEnumerator ShowWinline(AbstractGridData data)
        {
            isPaylineActive = true;
            //CharacterAnimationManager.SetTigerAnimOnLoop(TigerAnimationState.ROAR);
            winlineControllerData.lineMatchPattern = gameController.CurrentPaytable.MainLogic.lineMatchPatterns;
            yield return gameController.WinlineController.ShowWinlines(baseGrid.slotsList, data.winlinesData, winlineControllerData);

            //gameController.SetPrizeWinOnLineInfoText(PulltabsUtility.FormatCash(data.totalPrize));
            yield return new WaitForSeconds(winlineWait);

            //PlayTigerIdleAnimation();
            gameController.WinlineController.EndWinlines(false);
            currentPrizeWin += (data.totalPrize * currentMultiplierBooster);
            gameController.lineInfo.ShowWayWin(data.totalPrize * currentMultiplierBooster);
            infoPanel.SetTotalWin(currentPrizeWin);
            isPaylineActive = false;
            yield break;
        }


        private IEnumerator ExtraSpinFunctionality(AbstractGridData data)
        {
            var symbols = data.symbols;
            if (symbols.Contains(FreeSpinSymbol))
            {
                //yield return grid.HandleExtraSpin(extraSpinSymbol);
                for (int i = 0; i < symbols.Length; i++)
                {
                    if (symbols[i] == FreeSpinSymbol)
                    {
                        freeplayLadderStage++;
                        UpdateFreePlayTextLadder(freeplayLadderStage);
                        yield return new WaitForSeconds(0.2f);
                    }
                }
                yield return new WaitForSeconds(0.6f);
                extraSpinZapPrefab.transform.position  = freeSpinLadderTextRefs[freeplayLadderStage].transform.position;
                extraSpinZapPrefab.SetActive(true);
                extraSpinZapPrefab.transform.DOMove(extraSpinZapEndPoint.position, 0.5f).SetEase(Ease.InCubic);
                yield return new WaitForSeconds(0.5f);
                extraSpinZapPrefab.SetActive(false);
                totalPlays += freePlayConfigData.GetFreePlaysByIndex(freeplayLadderStage);
                infoPanel.SetTotalPlays(totalPlays);
                //Play Symbol Win Anim
            }
            else
                yield break;
        }
        private IEnumerator MultiplierBoosterFunctionality(AbstractGridData data)
        {
            var symbols = data.symbols;
            if (symbols.Contains(MultiplierSymbol))
            {
                //yield return grid.HandleExtraSpin(extraSpinSymbol);
                for (int i = 0; i < symbols.Length; i++)
                {
                    if (symbols[i] == MultiplierSymbol)
                    {
                        multiplierLadderStage++;
                        UpdateMultiplierTextLadder(multiplierLadderStage);
                        yield return new WaitForSeconds(0.2f);
                    }
                }
                yield return new WaitForSeconds(0.6f);
                currentMultiplierBooster = freePlayConfigData.GetMultiplierByIndex(multiplierLadderStage);
                //Play Symbol Win Anim
            }
            else
                yield break;
        }

        private void UpdateFreePlayTextLadder(int index)
        {
            for (int i = 0;i<freeSpinLadderTextRefs.Count;i++)
            {
                freeSpinLadderTextRefs[i].color = i == index?Color.yellow:Color.white;
            }
        }

        private void UpdateMultiplierTextLadder(int index)
        {
            for(int i = 0; i < multiplierLadderTextRefs.Count; i++)
            {
                multiplierLadderTextRefs[i].color = (i == index?Color.yellow:Color.white);
            }
        }

        private void SetBaseGridOnFeatureEnd()
        {
            for (int i = 0; i < baseGrid.slotsList.Count; i++)
            {
                FH_GridSlot slot = baseGrid.slotsList[i] as FH_GridSlot;
                slot.SetSymbol(m_GridData.symbols[i]);
            }
        }

        private int GetExtraSpinSymbolCount(SymbolType[] symbols)
        {
            if (symbols == null)
                return 0;

            return symbols.Count(s => s == FreeSpinSymbol);
        }

        private void DarkenBaseGridSlots()
        {
            foreach (var slot in baseGrid.slotsList.Where(s => s.Symbol != FreeSpinSymbol))
            {
                slot?.Darken(true, false);
            }
        }

        private void SetTopMessage(SymbolType[] data)
        {
            //if (data == null)
            //{
            //    gameController.SetTopMessage(GetRandomMessageType());
            //    return;
            //}

            //if (data.Contains(extraSpinSymbol))
            //    gameController.SetTopMessage(TopMessageType.EXTRA);
            //else if (data.Contains(SpecialSymbol))
            //    gameController.SetTopMessage(TopMessageType.SPECIAL);
            //else
            //    gameController.SetTopMessage(GetRandomMessageType());
        }

        //private TopMessageType GetRandomMessageType()
        //{
        //    return (TopMessageType)UnityEngine.Random.Range(3, 5);
        //}
    }
}

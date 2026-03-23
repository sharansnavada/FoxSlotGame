 using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using _Core._Scripts.Utility;
using JazzDev.Easing;
using JazzDev.Pool;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Video;

namespace FH
{
	public class FH_GameLayout : GameLayout
	{
		[SerializeField] private FH_PopScaleBehaviour winfieldPopAnimationBehaviour;
		[SerializeField] private FHWinlineController winlineController;
		[SerializeField] private FHWinlineControllerBase<FH_GridSlotBase, FH_GridSlotSymbol>[] winlineControllers;
		[SerializeField] private CameraShakeMatrixBehaviour cameraShake;
        FH_Grid baseGameGrid;

		[Header("Symbols SFX")]
		[SerializeField] private List<SymbolSFXDefinition> symbolsSfx;

		[SerializeField] private CustomAudioClip anticipationSfx;
        private AudioPoolObject m_AudioPoolBGM;

        [Header("Expectation")]
		[SerializeField] private Animator[] expectationVfx;

		private readonly int EXPECTATION_INTRO_HASH = Animator.StringToHash("Lightning_Intro");
		private readonly int EXPECTATION_LOOP_HASH = Animator.StringToHash("Lightning_Loop");
		private readonly int EXPECTATION_OUTRO_HASH = Animator.StringToHash("Lightning_Outro");

		[Header("Anticipation")]
		[SerializeField] private ParticleSystem[] anticipationVfx;

		protected AudioPoolObject paulExpectationSfxTimeline;
		private AudioPoolObject expectationLoopSFX;
		private int revealedExtendedPlaysSymbols = 1;
		private new FHGameController gameController => AbstractGameController.InstanceAs<FHGameController>();

		protected override void Start()
		{
			base.Start();

			baseGameGrid = gameController.GetGrid<FH_Grid>();
			baseGameGrid.OnExpectationStartEvent += BaseGameGrid_OnExpectationStartEvent;
			baseGameGrid.OnExpectationEndEvent += BaseGameGridOnOnExpectationEndEvent;
			baseGameGrid.OnColumnExpectationEndEvent += BaseGameGridOnColumnExpectationEndEvent;
			baseGameGrid.OnAnticipationStartEvent += BaseGameGrid_OnAnticipationStartEvent;
			baseGameGrid.OnAnticipationEndEvent += BaseGameGrid_OnAnticipationEndEvent;
			baseGameGrid.OnRevealSymbolsInEndedEvent += BaseGameGrid_OnRevealSymbolsInEndedEvent;
			baseGameGrid.OnRevealSymbolsInStartedEvent += BaseGameGrid_OnRevealSymbolsInStartedEvent;
			baseGameGrid.OnColumnRevealInEnded += DE_Grid_OnColumnRevealInEnded;
			baseGameGrid.OnRevealSymbolsOutStartedEvent += EndRollupSfx;

			for (int i = 0; i < winlineControllers.Length; i++)
			{
				var wlC = winlineControllers[i];
				wlC.OnWinlinesIntroStartedEvent += WlC_OnWinlinesIntroStartedEvent;
            }

			winlineController.OnWinlinesIntroStartedEvent += OnWinlinesIntroStartedEvent;
			//winlineController.OnSingleWinlineLoopStartedEvent += PlaySymbolWinSfx;
        }

		private void BaseGameGrid_OnRevealSymbolsInStartedEvent()
		{
			revealedExtendedPlaysSymbols = 1;
		}

		protected override void GameController_OnGameReadyEvent()
		{
			base.GameController_OnGameReadyEvent();
			SoundManager.Instance.PlayTimeline("BG_DE_forest_loop", EAudioType.MUSIC);
		}

		public override void PlayDefaultSoundtrack()
		{
			if (soundtrack)
			{
				if (SoundManager.Instance.TrackSource.isPlaying)
                    m_AudioPoolBGM = SoundManager.Instance.PlayTimeline(soundtrack, 0.5f, false);
				else
                    m_AudioPoolBGM = SoundManager.Instance.PlayTimeline(soundtrack);
			}

		}

		public void HanldeBaseGameBGM(bool play)
		{
			if(play)
			{
                m_AudioPoolBGM = SoundManager.Instance.PlayTimeline(soundtrack);
            }
            else
			{
				SoundManager.Instance.StopSource(m_AudioPoolBGM);
            }
        }

		protected override void OnBonusStart(int bonusIndex)
		{
			SoundManager.Instance.StopSource(m_AudioPoolBGM);
            if (bonusIndex != 0)
			{
				SoundManager.Instance.PlaySingle("SFX_DE_bell_bns");
			}
		}
        protected override IEnumerator WinAmountRollup_Routine(LayoutRollupData rollupData)
        {
            yield return WaitForSecondsCustom.Get(popDuration);
            yield return base.WinAmountRollup_Routine(rollupData);
        }

        private bool GetHigherWinlineSymbol(List<FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol>> winlines, out SymbolType targetSymbol)
		{
			SymbolType higherSymbol = SymbolType.bonus;
			SymbolType currentSymbol = SymbolType.p9;

			for (int i = 0; i < winlines.Count; i++)
			{
				if (GetWinlineSymbol(out currentSymbol, winlines[i].WinlineSlots))
				{
					if (currentSymbol == SymbolType.bonus3)
					{
						higherSymbol = SymbolType.bonus3;
					}
					else if (currentSymbol == SymbolType.bonus2)
					{
						higherSymbol = SymbolType.bonus2;
					}

					if (currentSymbol < higherSymbol) //minor values == higher symbols in enum
						higherSymbol = currentSymbol;
				}

			}

			targetSymbol = higherSymbol;
			return higherSymbol != SymbolType.bonus;

			bool GetWinlineSymbol(out SymbolType symbol, List<FH_GridSlotBase> winlineSlots)
			{
				symbol = SymbolType.p9;

				for (int i = 0; i < winlineSlots.Count; i++)
				{
					if (winlineSlots[i].Symbol != SymbolType.wild1)
					{
						symbol = winlineSlots[i].Symbol;
						return true;
					}
				}

				return false;
			}
		}

		private void WlC_OnWinlinesIntroStartedEvent(AbstractWinlinesController<FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol>, FH_GridSlotBase, FH_WinlineControllerData> winlineController)
		{
			if (winlineController.Data.bonusTriggering == false)
			{
                FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol> higherWinline = (winlineController as FHWinlineController).Winlines.OrderByDescending(wl => wl.WinlineData.prize).ThenBy(wl => (int)wl.WinlineData.symbol).FirstOrDefault();
				if (higherWinline != null)
				{
					bool isWildOnly = higherWinline.WinlineSlots == null || higherWinline.WinlineSlots.Count <= 0;

					if (isWildOnly == false)
					{
						SymbolType winlineSymbol = SymbolType.wild1;

						for (int i = 0; i < higherWinline.WinlineSlots.Count; i++)
						{
							if (higherWinline.WinlineSlots[i].Symbol != SymbolType.wild1)
							{
								winlineSymbol = higherWinline.WinlineSlots[i].Symbol;
								break;
							}
						}

						SymbolSFXDefinition sfxDefinition = symbolsSfx.FirstOrDefault(sfxDefinition => sfxDefinition.type == winlineSymbol);
						sfxDefinition.symbolSFX.Play();
					}
				}
				if (gameController.InBonus)
					cabinetLightController.PlaySequence("BaseGame_Winline", "Lumberjack_Idle", 2f);
				else
					cabinetLightController.PlaySequence("BaseGame_Winline", "BaseGame_Idle", 2f);
			}
			else
			{
				cabinetLightController?.Play("BaseGame_BonusMatch");
				AbstractGameController.Instance.TakeGameRecall("Feature Trigger", 0.5f);
			}

			for (int i = 0; i < winlineController.Winlines.Count; i++)
			{
				var winLineData = winlineController.Winlines[i].WinlineData;
				if (winLineData.IsScatter)
				{
					if (winLineData.symbol == SymbolType.bonus2)
						SoundManager.Instance.PlaySingle("SFX_DE_extended_play_symbol");
					else if (winLineData.symbol == SymbolType.bonus3)
						SoundManager.Instance.PlaySingle("SFX_DE_symbol_bunyans_babes");
					break;
				}
			}
		}

		public void OnWinlinesIntroStartedEvent(AbstractWinlinesController<FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol>, FH_GridSlotBase, FH_WinlineControllerData> wlController)
		{
			if (wlController.Data.bonusTriggering == false)
            {
                FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol> higherWinline = (wlController as FHWinlineController).Winlines.OrderByDescending(wl => wl.WinlineData.prize).ThenBy(wl => (int)wl.WinlineData.symbol).FirstOrDefault();
				if (higherWinline != null)
				{
					PlaySymbolWinSfx(higherWinline);
				}
            }
			else
			{
                foreach (var winlineItem in wlController.Winlines)
				{
                    PlaySymbolWinSfx(winlineItem);
                }
			}
        }

        public void PlaySymbolWinSfx(FHWinlineModuleBase<FH_GridSlotBase, FH_GridSlotSymbol> winline)
		{
            SymbolSFXDefinition sfxDefinition = symbolsSfx.FirstOrDefault(sfxDefinition => sfxDefinition.type == winline.WinlineData.symbol);
            sfxDefinition?.symbolSFX.Play();
        }

		public void PlaySymbolWinSfx(SymbolType symbol)
		{
            SymbolSFXDefinition sfxDefinition = symbolsSfx.FirstOrDefault(sfxDefinition => sfxDefinition.type == symbol);
            sfxDefinition?.symbolSFX.Play();
        }
		private void BaseGameGrid_OnRevealSymbolsInEndedEvent()
		{
			AbstractGameController.Instance.TakeGameRecall("Reveal Ended");
		}

		private void BigWinUI_OnBigWinEnd()
		{
			winlineController?.ResumeWinlines(false);
			PlayDefaultSoundtrack();
		}

        protected override void OnBonusEnded(BonusBase bonus)
        {
            //base.OnBonusEnded(bonus);
            //PlayDefaultSoundtrack();
        }

        private void BigWinUI_OnBigWinStart()
		{
			winlineController?.PauseWinlines(false);
		}

		public new void SetWinOutput(int winValue)
		{
			winfieldPopAnimationBehaviour?.Pop(this);
			base.SetWinOutput(winValue);
			SoundManager.Instance.PlaySingle("SFX_DE_bns_collector_win_update");
			SoundManager.Instance.PlaySingle("SFX_DE_bns_collector_collecting_values_reveled_land");
			SoundManager.Instance.PlaySingle("SFX_DE_bns_collector_win_field_land");
		}

		private void BaseGameGrid_OnAnticipationStartEvent(float duration)
		{
			float anticipationDuration = AbstractGameController.GetFloatSetting("Grid", "AnticipationDuration");
			if (cameraShake != null) this.Invoke(anticipationDuration * 1.1f, () => cameraShake.Shake(strength: 1.3f, length: 0.8f));
			SoundManager.Instance.PlaySingle("SFX_DE_anticipation_character_animation_covering_grid");
			SoundManager.Instance.PlaySingle("SFX_DE_anticipation");

			for (int i = 0; i < anticipationVfx.Length; i++)
				anticipationVfx[i].Play();
			}

		private void BaseGameGrid_OnAnticipationEndEvent()
		{
			SoundManager.Instance.PlaySingle("SFX_DE_anticipation_uncovering_grid");

			for (int i = 0; i < anticipationVfx.Length; i++)
			{
				anticipationVfx[i].Stop(true, ParticleSystemStopBehavior.StopEmitting);
			}
		}

		private void BaseGameGrid_OnExpectationStartEvent(List<int> expectColumns)
		{
            //SoundManager.Instance.PlaySingle("SFX_DE_expectation_log_appear");
            //paulExpectationSfxTimeline = SoundManager.Instance.PlayTimeline("SFX_DE_paul_animation_expectation", EAudioType.SFX);
            //expectationLoopSFX = SoundManager.Instance.PlayTimeline("SFX_DE_expectation_loop", EAudioType.SFX);

            expectationLoopSFX = SoundManager.Instance.PlayTimeline(anticipationSfx, EAudioType.SFX);

			for (int i = 0; i < expectColumns.Count; i++)
            {
                expectationVfx[expectColumns[i] - 2].Play(EXPECTATION_INTRO_HASH);
                StartCoroutine(PlayLightningLoop(expectationVfx[expectColumns[i] - 2]));
            }
		}

		private IEnumerator PlayLightningLoop(Animator animator)
		{
			yield return new WaitForSeconds(.633f);
			animator.Play(EXPECTATION_LOOP_HASH);
		}

		private void BaseGameGridOnColumnExpectationEndEvent(int expectationColumnIndex)
		{

            expectationVfx[expectationColumnIndex - 2].Play(EXPECTATION_OUTRO_HASH);
            /*void PlayCutPs(int i)
            {
                SoundManager.Instance.PlaySingle("SFX_DE_expectation_log_cut");
                expectationCutVfx[i].Play();
                cameraShake.Shake(strength: 1.15f, length: 0.25f);
            }*/
        }
		private void BaseGameGridOnOnExpectationEndEvent(bool isBonus)
		{
			SoundManager.StopSourceDelayed(expectationLoopSFX, 0.1f, true, 0.5f);
			SoundManager.Instance.StopSource(paulExpectationSfxTimeline);

			if (isBonus)
			{
				SoundManager.Instance.PlaySingle("SFX_DE_babe_animation_expectation");
			}

			SoundManager.Instance.PlaySingle(isBonus ? "SFX_DE_expectation_success" : "SFX_DE_expectation_fail");
		}

		private void FadeInSpriteRenderer(Action<UpdateResult<Color>> targetCallback, float duration = 0.35f) => StartCoroutine(CoroutineUtility.ColorRoutine(new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 1f),
				duration, JazzDev.Easing.EaseStyle.BackEaseIn, targetCallback));
		private void DE_Grid_OnColumnRevealInEnded(int columnIndex)
		{
			int extendedPlaysSymbolsCount = baseGameGrid.GetColumnSlots<FH_GridSlotBase>(columnIndex).Where(slotSymbol => slotSymbol.Symbol == SymbolType.bonus3).Count();

			if (extendedPlaysSymbolsCount > 0)
			{
				int sfxCount = revealedExtendedPlaysSymbols + (extendedPlaysSymbolsCount == 1 ? 0 : 1);
				SoundManager.Instance.PlaySingle("SFX_DE_expectation_coin_" + sfxCount);
				revealedExtendedPlaysSymbols += extendedPlaysSymbolsCount;
			}
		}


		[Serializable]
		private class SymbolSFXDefinition
		{
			public CustomAudioClip symbolSFX;
			public SymbolType type;
		}
	}
}

public static class VolumeExtensionMethods
{
	public static Coroutine FadeTo(this Volume volume, MonoBehaviour host, float to, float duration = 1f)
	{
		return host.StartCoroutine(routine());

		IEnumerator routine()
		{
			float from = volume.weight;
			yield return CoroutineUtility.FloatRoutine(from, to, duration, EaseStyle.CubicEaseInOut, onUpdate =>
			{
				volume.weight = onUpdate.value;
			});
		}
	}
}

using com.pilotgames.common.log;
using System.Collections.Generic;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace FH
{
    public class FH_EasyPayTableUI : MonoBehaviour
    {
        private static readonly ILog log = LoggerFactory.getLogger(typeof(FH_EasyPayTableUI));

        [SerializeField] private SymbolOutput[] output;
        private static List<SymbolType> bonusSymbols;
        public static List<SymbolType> BonusSymbols
        {
            get
            {
                if (bonusSymbols == null || bonusSymbols.Count <= 0)
                {
                    bonusSymbols = new List<SymbolType>
                {
                    SymbolType.freeplays,
                    SymbolType.bonus,
                    SymbolType.bonus1,
                    SymbolType.bonus2,
                    SymbolType.bonus3,
                    SymbolType.bonus4
                };
                }

                return bonusSymbols;
            }
        }
        [System.Serializable]
        protected struct SymbolOutput
        {
            public SymbolType type;
            public Text outputText;
            public TMP_Text outputTMPro;
            public List<TMP_Text> outputAuxTMProList;
            public UnityEvent<string> OnTextValueChangeEvent;
            public UnityEvent<int> OnValueChangeEvent;
            public string format;
            public bool includeDecimals;

            public string FormatCash(int value)
            {
                return PulltabsUtility.FormatCash(value, !includeDecimals).Remove(0, 1);
            }

            public void SetText(int prizeValue)
            {
                string formattedText = string.Format(format, FormatCash(prizeValue));
                if (outputText) outputText.text = formattedText;
                if (outputTMPro) outputTMPro.text = formattedText;
                if (outputAuxTMProList != null)
                {
                    for (int i = 0; i < outputAuxTMProList.Count; i++)
                    {
                        outputAuxTMProList[i].text = formattedText;
                    }
                }

                OnValueChangeEvent?.Invoke(prizeValue);
                OnTextValueChangeEvent?.Invoke(formattedText);
            }
        }

        private void Start()
        {
            GameController.Instance.OnGameReadyEvent += OnGameReadyEvent;
        }

        private void OnGameReadyEvent()
        {
            GameController.Instance.OnWagerChangeEvent += OnWagerChange;
        }

        private void OnDestroy()
        {
            AbstractGameController.IfInstanceNotNull((gameController) =>
            {
                gameController.OnWagerChangeEvent -= OnWagerChange;
            });
        }

        private void OnWagerChange(int wager)
        {
            PaytableValues paytable = GameController.Instance.ServerData.GetCurrentPaytable();
            if (paytable != null)
                UpdatePrizes(paytable);
        }

        private void UpdatePrizes(PaytableValues paytable)
        {
            for (int i = 0; i < output.Length; i++)
            {
                PaytableElement element = paytable.GetPaytableElement(output[i].type, true);

                if (element != null)
                {
                    output[i].SetText(element.prize);
                    continue;
                }

                if (!IsBonusSymbol(output[i].type))
                {
                    continue;
                }

                int highestPrizeForBonus = paytable.GetHighestPrizeForBonus(output[i].type);

                if (highestPrizeForBonus == 0)
                {
                    log.PLAYER_DEBUG(LogCategory.IN_GAME, $"Received prize 0 for {output[i].type}");
                }

                output[i].SetText(highestPrizeForBonus);
            }
        }
        public static bool IsBonusSymbol(SymbolType symbol)
        {
            return BonusSymbols.Contains(symbol);
        }
    }
}


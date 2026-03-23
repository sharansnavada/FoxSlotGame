using _Core._Scripts.Utility;
using DG.Tweening;
using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace FH
{
    public class FH_GridSlot : FH_GridSlotBase
    {
        [Header("Expectation Soaring Wilds")]
        [SerializeField] private float expectationAppearScale = 0.75f;
        [SerializeField] private float soaringWildsExpectAnimEndDelay = 0.8f;
        [SerializeField] private float soaringWildsExpectRowDelayMultiplier = 0.2f;
        [SerializeField] private TextMeshPro prizeValue;

        private Vector3 defaultGridSlotScale;
        private int prize = 0;
        public int SlotPrize => prize;
        private SymbolType jackpotType;
        public SymbolType JackpotType => jackpotType;
        public Vector3 PrizeTextPosition => prizeValue.transform.position;
        protected override void Awake()
        {
            base.Awake();
            defaultGridSlotScale = transform.localScale;
        }

        public void SetJackpot(SymbolType type)
        {
            jackpotType = type;
        }
        public override void Appear(bool immediate = false)
        {
            base.Appear(immediate);
            SlotSymbol.renderEnabled = true;
        }

        public override void AppearRaw()
        {
            base.AppearRaw();

            SlotSymbol.renderEnabled = true;

            if(Symbol == SymbolType.bonus3)
                transform.localScale = Vector3.one * expectationAppearScale;
        }

        public void SetSlotColor(Color darkenedColorInCollector)
        {
            SpriteRenderer.color = darkenedColorInCollector;
        }
        public void HighlightSlot(int value)
        {
            ShowPrize(value);

            if (value > 0)
            {
                SetSlotColor(Color.white);
            }
        }
        public void ShowPrize(int value, bool forceHide = false)
        {
            prize = value;
            
            // For jackpot symbols (Mini, Minor, Major), show prize if value > 0 and not forced to hide
            if (Symbol == SymbolType.bonus1)
            {
                if (prizeValue != null)
                {
                    if (!forceHide && value > 0)
                    {
                        prizeValue.gameObject.SetActive(true);
                        prizeValue.text = value.ToString();
                    }
                    else
                    {
                        prizeValue.gameObject.SetActive(false);
                        prizeValue.text = string.Empty;
                    }
                }
                return;
            }
            
            // For coin symbols, show as before
            if (prizeValue != null)
            {
                if (!forceHide && value > 0)
                {
                    prizeValue.gameObject.SetActive(true);
                    prizeValue.text = PulltabsUtility.FormatCash(value).Replace(" ", "\n");
                }
                else
                {
                    prizeValue.gameObject.SetActive(false);
                }
            }
            // If prizeValue is null, silently skip UI updates to avoid NullReferenceException.
        }
        public override void SetSortingOrder(int sortingOrder)
        {
            base.SetSortingOrder(sortingOrder);
            prizeValue.sortingOrder = sortingOrder + 2;
        }
        public void AppearForHnR(bool setDark)
        {
            Appear();
            SetSlotColor(setDark ? darkenColor : Color.white);
        }
        public void HideForHnR()
        {
            Hide();
            SetSlotColor(darkenColor);
        }
        public void FadeOut(float time)
        {
            var color = SpriteRenderer.color;
            DOTween.To(() => color.a, x => color.a = x, 0, time)
            .OnUpdate(() =>
            {
                SpriteRenderer.color = color;
            }).SetEase(Ease.InOutCubic);
        }

        private IEnumerator StartFadeOut()
        {
            while (SpriteRenderer.color.a > 0)
            {
                var color = SpriteRenderer.color;
                color.a -= Time.deltaTime;
                if (color.a < 0)
                    color.a = 0;
                SpriteRenderer.color = color;
                yield return null;
            }
        }

        public override void Expect()
        {
            base.Expect();
            SetFocused(true);
        }

        public void StopExpect()
        {
            FH_GridSlotSymbol symbolSlot = GetSlotSymbol<FH_GridSlotSymbol>();
            symbolSlot.StopExpect();
            SetFocused(true);
        }

        public void PlayIdleBreaker()
        {
            FH_GridSlotSymbol symbolSlot = GetSlotSymbol<FH_GridSlotSymbol>();
            symbolSlot.ResetAnimation();
            symbolSlot.PlayIdleBreaker();
        }

        public void StopIdleBreaker()
        {
            FH_GridSlotSymbol symbolSlot = GetSlotSymbol<FH_GridSlotSymbol>();
            symbolSlot.SetIdleAnimation();
        }

        public bool SymbolHasIdleAnimationBreaker()
        {
            FH_GridSlotSymbol symbolSlot = GetSlotSymbol<FH_GridSlotSymbol>();
            return symbolSlot.HasIdleBreakerAnimation();
        }

        public virtual void Collect()
        {
            FH_GridSlotSymbol wfdGridSlotSymbol = (FH_GridSlotSymbol)SlotSymbol;
            wfdGridSlotSymbol?.Collect();
        }

        public override void ResetAnimation()
        {
            base.ResetAnimation();
            transform.localScale = defaultGridSlotScale;
        }

        public void StopSoaringWildExpectationScale()
        {
            StartCoroutine(animation());

            IEnumerator animation()
            {
                yield return WaitForSecondsCustom.Get(soaringWildsExpectAnimEndDelay + (GetCoords().y * soaringWildsExpectRowDelayMultiplier));
                transform.ScaleTo(this, AnimRoutineConfigVector3.Get(time:0.25f), defaultGridSlotScale, Interpolator.Get(JazzDev.Easing.EaseStyle.BackEaseOut));
            }

        }

        public override void SetFocused(bool value, bool useTransition = true)
        {
            base.SetFocused(value, useTransition);
            prizeValue.color = value? Color.white : darkenColor;
        }

        public bool GetSpriteRenderer()
        {
            // Return whether the SpriteRenderer reference is non-null.
            return SpriteRenderer != null;
        }

        public void SetText(string text)
        {
            if (prizeValue != null)
            {
                prizeValue.text = text;
            }

            prizeValue.gameObject.SetActive(!string.IsNullOrEmpty(text));
        }
    }
}


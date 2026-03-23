namespace FH
{
    using System;
    using System.Collections;
    using DG.Tweening;
    using UnityEngine;

    public class FH_GridSlotBase : SpriteAbstractGridSlot
    {
        public event Action<FH_GridSlotBase, bool> OnSetFocusedEvent;
        private int defaultSortingOrder;
        public override void AppearRaw() {
            isAppearing = false;
            isTriggering = false;
            isHiding = false;
            isExpecting = false;
            if (SlotSymbol != null) {
                SlotSymbol.AppearRaw();
                SlotSymbol.color = Color.white;
            }
        }

        public override void SetFocused(bool value, bool useTransition = true) {
            base.SetFocused(value, useTransition);
            OnSetFocusedEvent?.Invoke(this, value);
        }

        public override void SetCoords(Vector2Int id) {
            base.SetCoords(id);
            defaultSortingOrder = id.x + id.y;
            SlotSymbol.SetSortingOrder(defaultSortingOrder);
        }

        public void ResetSortingOrder() {
            SlotSymbol.SetSortingOrder(defaultSortingOrder);
        }

        public void OffsetSortingOrder(int offsetAmount) {
            SlotSymbol.SetSortingOrder(defaultSortingOrder + offsetAmount);
        }

        public void Darken(bool darken, bool tweenColor) 
        {
            var finalColor = darken ? darkenColor : Color.white;

            void UpdateColor(float val) {
                var col = SlotSymbol.color;
                col = new(val, val, val, 1f);
                SlotSymbol.color = col;
            }

            if (tweenColor) {
                var a = SlotSymbol.color;
                DOTween.To(() => a, y => a = y, finalColor, 1f).OnUpdate(() => UpdateColor(a.r));
            }
            else
                SlotSymbol.color = finalColor;
        }
    }
}

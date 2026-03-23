using JazzDev.Easing;
using System;
using UnityEngine;

namespace FH
{
    public class FH_FrameGridSlotBehaviour : MonoBehaviour
    {

        [SerializeField] private SpriteRenderer frameSpriteRenderer;
        public FH_GridSlotBase slotRef { get; private set; }
      
        public void Setup(FH_GridSlotBase slotRef)
        {
            if (slotRef != null)
            {
                this.slotRef = slotRef;
                transform.position = slotRef.transform.position;
            }

            SetVisible(false);
            gameObject.SetActive(true);
        }

        public void SetVisible(bool visible)
        {
            frameSpriteRenderer.forceRenderingOff = !visible;
        }
    }

}

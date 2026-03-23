using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FH
{
    public class FH_Reel : MonoBehaviour
    {
        [SerializeField] private Vector2 resetPosition;
        [SerializeField] private float minY;
        [SerializeField] private float maxY;
        [SerializeField] private SpriteRenderer[] symbols;
        [SerializeField] private Sprite[] sprites;

        private Vector2 defaultPosition;
        private Coroutine reelSpinCoroutine;
        private WaitForEndOfFrame waitForEndOfFrame = new WaitForEndOfFrame();

        public void SetLoopStatus(bool value) => canLoop = value;
        private bool canLoop;

        private void Start()
        {
            ChangeSymbolSprites();
            defaultPosition = transform.localPosition;
            resetPosition.x = transform.localPosition.x;
        }
        public void StartSpining(float speed, float delay, Action onComplete = null)
        {
            if (reelSpinCoroutine != null)
                StopCoroutine(reelSpinCoroutine);

            reelSpinCoroutine = StartCoroutine(SpinCO(speed, delay, () =>
            {
                transform.localPosition = new(defaultPosition.x, maxY);
            }));
        }

        private IEnumerator SpinCO(float speed, float delay, Action onComplete = null)
        {
            if (delay > 0f)
                yield return new WaitForSeconds(delay);
            transform.localPosition = defaultPosition;
            Vector2 pos = transform.localPosition;
            while (canLoop)
            {
                pos.y -= speed * Time.deltaTime;
                if (pos.y <= minY)
                {
                    pos.y = resetPosition.y + (pos.y - minY);
                    ChangeSymbolSprites();
                }
                transform.localPosition = pos;
                yield return waitForEndOfFrame;
            }
            while (transform.localPosition.y > maxY)
            {
                float moveY = speed * Time.unscaledDeltaTime * 60f;
                pos = transform.localPosition;
                pos.y -= moveY;
                transform.localPosition = pos;
                yield return waitForEndOfFrame;
            }
            transform.localPosition = new Vector2(transform.localPosition.x, maxY);
        }
        private void ChangeSymbolSprites()
        {
            for (int i = 0; i < symbols.Length; i++)
            {
                int rnd = UnityEngine.Random.Range(0, sprites.Length);
                symbols[i].sprite = sprites[rnd];
            }
        }
    }
}


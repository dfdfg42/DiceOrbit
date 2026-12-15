using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 마우스 오버 시 버튼 크기를 조절하는 간단한 스크립트.
    /// pressedScale이 1이 아니면 누르는 동안 그 배율로 눌리고, 떼면 호버/기본 크기로 돌아간다.
    /// </summary>
    public class UIButtonScale : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        [Header("Settings")]
        [SerializeField] private float hoverScale = 1.1f;
        [SerializeField] private float animationDuration = 0.1f;
        [Tooltip("누르는 동안의 배율 (기본 크기 기준). 1 = 눌림 효과 없음")]
        [SerializeField] private float pressedScale = 1f;

        private Vector3 originalScale; // 초기 크기
        private Coroutine scaleCoroutine;
        private Selectable selectable;
        private bool hovered;
        private bool pressed;

        private void Awake()
        {
            originalScale = transform.localScale;
            selectable = GetComponent<Selectable>();
        }

        private void OnEnable()
        {
            // 비활성화되었다가 다시 켜질 때 크기 초기화
            transform.localScale = originalScale;
            hovered = false;
            pressed = false;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            Refresh();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovered = false;
            Refresh();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            if (selectable != null && !selectable.IsInteractable()) return;   // 비활성 버튼은 눌리지 않는다
            pressed = true;
            Refresh();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left) return;
            pressed = false;
            Refresh();
        }

        private void Refresh()
        {
            float factor = 1f;
            if (pressed && !Mathf.Approximately(pressedScale, 1f)) factor = pressedScale;
            else if (hovered) factor = hoverScale;

            StopActiveCoroutine();
            if (!isActiveAndEnabled)
            {
                // 클릭으로 패널이 꺼진 뒤 PointerUp이 오는 경우 — 코루틴을 못 돌리니 바로 맞춘다
                transform.localScale = originalScale * factor;
                return;
            }
            scaleCoroutine = StartCoroutine(AnimateScale(originalScale * factor));
        }

        private void StopActiveCoroutine()
        {
            if (scaleCoroutine != null)
            {
                StopCoroutine(scaleCoroutine);
                scaleCoroutine = null;
            }
        }

        private IEnumerator AnimateScale(Vector3 targetScale)
        {
            float elapsedTime = 0f;
            Vector3 startScale = transform.localScale;

            while (elapsedTime < animationDuration)
            {
                elapsedTime += Time.unscaledDeltaTime; // UI 시간 스케일 영향 방지
                float t = elapsedTime / animationDuration;
                
                // Smooth Step (부드러운 보간)
                t = t * t * (3f - 2f * t);

                transform.localScale = Vector3.Lerp(startScale, targetScale, t);
                yield return null;
            }

            transform.localScale = targetScale;
            scaleCoroutine = null;
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace DiceOrbit.UI
{
    /// <summary>코드로 조립하는 화면의 기본 조각 — 피그마 좌표(왼쪽 위 기준, y는 아래로)를 그대로 쓴다.</summary>
    internal static class FigmaRect
    {
        public static RectTransform New(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>부모 왼쪽 위 기준 자리. 축은 가운데 — 회전·확대해도 제자리.</summary>
        public static void Place(RectTransform rect, Rect box)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(box.width, box.height);
            rect.anchoredPosition = new Vector2(box.center.x, -box.center.y);
        }

        public static Image Picture(string name, RectTransform parent, Rect box, Sprite sprite)
        {
            var rect = New(name, parent);
            Place(rect, box);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.enabled = sprite != null;      // 그림이 없으면 흰 사각형 대신 비워 둔다
            image.raycastTarget = false;
            return image;
        }

        public static Sprite Load(string path)
        {
            var sprite = Resources.Load<Sprite>(path);
            if (sprite == null) Debug.LogError($"[UI] 스프라이트 없음: Resources/{path}");
            return sprite;
        }
    }
}

using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace DiceOrbit.UI.Tutorial
{
    /// <summary>
    /// "튜토리얼을 시작할까요?" 런타임 모달. 씬 배치 불필요 — Show()가 캔버스째 생성.
    /// 모양은 피그마 "tutorial" 프레임(1920x1080 기준, node 917:29) 그대로 — 좌표는 창(870x439) 왼쪽 위 기준의 피그마 px.
    /// 창 바탕·글상자·닫기 X는 설정 패널 스프라이트를 같이 쓰고, 나머지는 Resources/UI/TutorialPrompt
    /// (Tools/make_tutorial_prompt_sprites.py로 생성, 2배 해상도).
    /// </summary>
    public class TutorialPromptUI : MonoBehaviour
    {
        private const string OwnSprites = "UI/TutorialPrompt/";
        private const string SharedSprites = "UI/SettingsPanel/";
        private const string FontPath = "Fonts/Maplestory Light";
        private const float BoxSpriteScale = 2f;       // 상자 스프라이트는 2배 해상도 — 9슬라이스 테두리를 씬 단위로 맞춘다

        // 창 배치 (피그마: 창 525,313 / 화면 중심 960,540)
        private static readonly Vector2 WindowSize = new Vector2(870f, 439f);
        private static readonly Vector2 WindowOffsetFromCenter = new Vector2(0f, 7.5f);

        private static readonly Color Overlay = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color TitleText = Hex(0x520033);
        private static readonly Color ButtonText = Hex(0x6D0044);

        private static TutorialPromptUI _current;

        public static void Show(Action onYes, Action onNo)
        {
            if (_current != null) return;              // 이미 떠 있으면 겹쳐 만들지 않는다
            var go = new GameObject("TutorialPromptUI");
            _current = go.AddComponent<TutorialPromptUI>();
            _current.Build(onYes, onNo);
        }

        private void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        private void Build(Action onYes, Action onNo)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            gameObject.AddComponent<GraphicRaycaster>();

            var root = (RectTransform)transform;
            var font = SettingsPanelBuilder.ResolveFont(Resources.Load<Font>(FontPath));

            // 뒤 화면을 어둡게 + 클릭 차단
            var overlay = NewRect("Overlay", root);
            Stretch(overlay);
            var overlayImage = overlay.gameObject.AddComponent<Image>();
            overlayImage.color = Overlay;

            var window = NewRect("Window", root);
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = WindowSize;
            window.anchoredPosition = WindowOffsetFromCenter;

            // 창 바탕 — 흰 바깥 띠 10이 창 밖으로 나간다
            NewImage("Frame", window, -10f, -10f, WindowSize.x + 20f, WindowSize.y + 20f, SharedSprites + "window", Image.Type.Sliced, BoxSpriteScale);

            var textBox = NewImage("TextBox", window, 61f, 52f, 748f, 216f, SharedSprites + "section_audio", Image.Type.Sliced, BoxSpriteScale);
            var title = NewLabel("Text", textBox.rectTransform, "튜토리얼을 시작할까요?", 55f, TitleText, font);
            Stretch(title.rectTransform);

            MakeButton("Button_Start", window, 94f, "button_start", "icon_play", 30f, "시작", font, () => { Close(); onYes?.Invoke(); });
            MakeButton("Button_Skip", window, 455f, "button_skip", "icon_skip", 51f, "건너뛰기", font, () => { Close(); onNo?.Invoke(); });

            // 닫기 (창 오른쪽 위에 걸친다) — 아무것도 시작하지 않고 메뉴로 돌아간다
            var closeBox = NewImage("Button_Close", window, 771f, -46f, 143f, 143f, OwnSprites + "close_box", Image.Type.Simple, BoxSpriteScale);
            NewImage("Icon", closeBox.rectTransform, 29f, 29f, 86.79f, 86.79f, SharedSprites + "icon_close", Image.Type.Simple, 1f);
            AddButton(closeBox, Close);
        }

        private void Close() => Destroy(gameObject);

        /// <summary>알약 버튼 325x103 — 아이콘과 글자를 간격 15로 묶어 가운데에 둔다.</summary>
        /// <param name="iconWidth">아이콘의 배치 폭 (피그마 상자, 높이 33). 그림은 사방 0.5씩 더 크다.</param>
        private static void MakeButton(string name, RectTransform parent, float x, string sprite, string icon, float iconWidth,
                                       string text, TMP_FontAsset font, Action onClick)
        {
            const float iconHeight = 33f, bleed = 0.5f;

            var image = NewImage(name, parent, x, 298f, 325f, 103f, OwnSprites + sprite, Image.Type.Sliced, BoxSpriteScale);
            AddButton(image, onClick);

            var row = image.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 15f;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            var iconSlot = NewRect("Icon", image.rectTransform);
            var slotSize = iconSlot.gameObject.AddComponent<LayoutElement>();
            slotSize.preferredWidth = iconWidth;
            slotSize.preferredHeight = iconHeight;
            var iconImage = NewImage("Image", iconSlot, 0f, 0f, 0f, 0f, OwnSprites + icon, Image.Type.Simple, 1f);
            Stretch(iconImage.rectTransform, -bleed);

            NewLabel("Text", image.rectTransform, text, 42f, ButtonText, font);   // 폭은 글자 길이대로 (TMP가 레이아웃에 알려 준다)
        }

        /// <summary>호버는 살짝, 누르면 어둡게. 선택 상태는 보통 색 — 설정 창 버튼과 같은 반응.</summary>
        private static void AddButton(Image image, Action onClick)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.onClick.AddListener(() => onClick());
        }

        // ── 기본 조각 ──────────────────────────────────────────

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>부모 왼쪽 위 기준 (x, y)에 w x h로 놓는다 — 피그마 좌표 그대로 (y는 아래로 증가).</summary>
        private static Image NewImage(string name, RectTransform parent, float x, float y, float width, float height,
                                      string spritePath, Image.Type type, float spriteScale)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(spritePath);
            if (image.sprite == null) Debug.LogError($"[TutorialPrompt] 스프라이트 없음: Resources/{spritePath}");
            image.type = type;
            image.pixelsPerUnitMultiplier = spriteScale;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI NewLabel(string name, RectTransform parent, string text, float size, Color color, TMP_FontAsset font)
        {
            var label = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        private static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UI;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 환경설정 창을 코드로 조립한다 — 피그마 "setting" 프레임(1920x1080 기준, node 908:48) 그대로.
    /// 좌표는 전부 창(770x876) 왼쪽 위 기준의 피그마 px이고, 캔버스가 1920x1080 기준 스케일이라 그대로 쓴다.
    /// 상자 스프라이트는 Resources/UI/SettingsPanel (Tools/make_settings_panel_sprites.py로 생성, 2배 해상도).
    /// 동작(저장값·리스너)은 <see cref="SettingsUI"/>가 맡고, 여기서는 모양과 컨트롤 참조만 만든다.
    /// </summary>
    internal static class SettingsPanelBuilder
    {
        public sealed class Refs
        {
            public Slider Bgm, Sfx;
            public TMP_Text BgmValue, SfxValue;
            public TMP_Dropdown Language, Resolution;
            public Toggle Fullscreen;
            public Button Save, Cancel, Close;
        }

        private const string SpriteRoot = "UI/SettingsPanel/";
        private const float SpriteScale = 2f;          // 스프라이트가 2배 해상도 — 9슬라이스 테두리를 씬 단위로 맞춘다

        // 창 배치 (피그마: 창 559,113 / 화면 중심 960,540)
        private static readonly Vector2 WindowSize = new Vector2(770f, 876f);
        private static readonly Vector2 WindowOffsetFromCenter = new Vector2(-16f, -11f);

        private const float RowLeft = 86f;             // 섹션 안 행의 왼쪽
        private const float ControlLeft = 224f;        // 드롭다운·슬라이더의 왼쪽
        private const float SliderWidth = 370f;
        private const float DropdownItemHeight = 50f;

        private static readonly Color Overlay = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color GraphicText = Hex(0x510052);
        private static readonly Color AudioText = Hex(0x520033);
        private static readonly Color ButtonText = Hex(0x6D0044);
        private static readonly Color ItemHighlight = Hex(0xFAE3F5);

        private static readonly Dictionary<Font, TMP_FontAsset> Fonts = new Dictionary<Font, TMP_FontAsset>();

        public static Refs Build(RectTransform canvasRoot, Font fontSource)
        {
            var font = ResolveFont(fontSource);
            var refs = new Refs();

            // 뒤 화면을 어둡게 + 클릭 차단
            var overlay = NewRect("Overlay", canvasRoot);
            Stretch(overlay);
            var overlayImage = overlay.gameObject.AddComponent<Image>();
            overlayImage.color = Overlay;
            overlayImage.raycastTarget = true;

            var window = NewRect("Window", canvasRoot);
            window.anchorMin = window.anchorMax = window.pivot = new Vector2(0.5f, 0.5f);
            window.sizeDelta = WindowSize;
            window.anchoredPosition = WindowOffsetFromCenter;

            // 창 바탕 — 흰 바깥 띠 10이 창 밖으로 나간다
            Sliced("Frame", window, -10f, -10f, WindowSize.x + 20f, WindowSize.y + 20f, "window");
            Label("Title", window, 0f, 63f, WindowSize.x, 67f, "게임 설정", 60f, Color.black, TextAlignmentOptions.Center, font);

            // 닫기 (창 오른쪽 위에 걸친다)
            var closeBox = Simple("Button_Close", window, 666f, -42f, 143f, 143f, "close_box");
            Simple("Icon", closeBox.rectTransform, 29f, 29f, 86.79f, 86.79f, "icon_close");
            refs.Close = MakeButton(closeBox);

            // ── 그래픽 ──
            Sliced("Section_Graphic", window, 47f, 208f, 676f, 218f, "section_graphic");
            Tag("Tag_Graphic", window, 174f, "tag_graphic", "그래픽", Hex(0x340538), font);

            const float row1 = 273f, row2 = 346f, rowHeight = 55f;
            Label("L_Language", window, RowLeft, row1, 130f, rowHeight, "언어", 33f, GraphicText, TextAlignmentOptions.Left, font);
            refs.Language = Dropdown("Dropdown_Language", window, ControlLeft, row1, 198f, rowHeight, font);

            Label("L_Fullscreen", window, 493f, row1, 136f, rowHeight, "전체화면", 33f, GraphicText, TextAlignmentOptions.Left, font);
            refs.Fullscreen = Checkbox("Toggle_Fullscreen", window, 631f, row1, rowHeight);

            Label("L_Resolution", window, RowLeft, row2, 130f, rowHeight, "해상도", 33f, GraphicText, TextAlignmentOptions.Left, font);
            refs.Resolution = Dropdown("Dropdown_Resolution", window, ControlLeft, row2, 462f, rowHeight, font);

            // ── 오디오 ──
            Sliced("Section_Audio", window, 47f, 490f, 676f, 216f, "section_audio");
            Tag("Tag_Audio", window, 456f, "tag_audio", "오디오", Hex(0x380529), font);

            const float bgmRow = 557f, sfxRow = 611f, audioRowHeight = 62f;
            Label("L_Bgm", window, RowLeft, bgmRow, 136f, audioRowHeight, "배경음악", 33f, AudioText, TextAlignmentOptions.Left, font);
            refs.Bgm = MakeSlider("Slider_Bgm", window, ControlLeft, bgmRow, audioRowHeight, 0f, "slider_fill_bgm", "dice_bgm");
            refs.BgmValue = Label("V_Bgm", window, 616f, bgmRow, 100f, audioRowHeight, "50%", 33f, AudioText, TextAlignmentOptions.Left, font);

            // 효과음 행은 피그마에서 막대가 주사위 중심보다 3 아래에 있다
            Label("L_Sfx", window, RowLeft, sfxRow, 136f, audioRowHeight, "효과음", 33f, AudioText, TextAlignmentOptions.Left, font);
            refs.Sfx = MakeSlider("Slider_Sfx", window, ControlLeft, sfxRow, audioRowHeight, 3f, "slider_fill_sfx", "dice_sfx");
            refs.SfxValue = Label("V_Sfx", window, 616f, sfxRow, 100f, audioRowHeight, "100%", 33f, AudioText, TextAlignmentOptions.Left, font);

            // ── 하단 버튼 ──
            refs.Save = TextButton("Button_Save", window, 122.5f, 739.5f, "button_save", "저장", font);
            refs.Cancel = TextButton("Button_Cancel", window, 399.5f, 739.5f, "button_exit", "취소", font);

            return refs;
        }

        // ── 컨트롤 ─────────────────────────────────────────────

        private static void Tag(string name, RectTransform parent, float top, string sprite, string text, Color color, TMP_FontAsset font)
        {
            var tag = Sliced(name, parent, 74f, top, 203f, 79f, sprite);
            var label = Label("Text", tag.rectTransform, 0f, 0f, 203f, 79f, text, 37f, color, TextAlignmentOptions.Center, font);
            Stretch(label.rectTransform);
        }

        private static Button TextButton(string name, RectTransform parent, float x, float y, string sprite, string text, TMP_FontAsset font)
        {
            var image = Sliced(name, parent, x, y, 248f, 96f, sprite);
            var label = Label("Text", image.rectTransform, 0f, 0f, 248f, 96f, text, 45f, ButtonText, TextAlignmentOptions.Center, font);
            Stretch(label.rectTransform);
            return MakeButton(image);
        }

        private static Button MakeButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ApplyTint(button);
            return button;
        }

        /// <summary>호버는 살짝, 누르면 어둡게. 선택 상태는 보통 색 — 클릭 뒤 호버 색이 남지 않게.</summary>
        private static void ApplyTint(Selectable selectable)
        {
            var colors = selectable.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.fadeDuration = 0.08f;
            selectable.colors = colors;
        }

        private static Toggle Checkbox(string name, RectTransform parent, float x, float y, float size)
        {
            var box = Sliced(name, parent, x, y, size, size, "field");
            box.raycastTarget = true;
            var check = Simple("Checkmark", box.rectTransform, 0f, 0f, size, size, "check");

            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = check;
            toggle.isOn = false;
            ApplyTint(toggle);
            return toggle;
        }

        private static TMP_Dropdown Dropdown(string name, RectTransform parent, float x, float y, float width, float height, TMP_FontAsset font)
        {
            var box = Sliced(name, parent, x, y, width, height, "field");
            box.raycastTarget = true;

            var caption = Label("Label", box.rectTransform, 27f, 0f, width - 27f - 45f, height, "", 28f, GraphicText, TextAlignmentOptions.Left, font);
            caption.overflowMode = TextOverflowModes.Ellipsis;
            // 화살표: 피그마에서 19px 상자(오른쪽 여백 20, 위 18) 안의 15x13.25 삼각형
            Simple("Arrow", box.rectTransform, width - 39f + 2f, 18f + 4.75f, 15f, 13.25f, "arrow_down");

            // 펼침 목록 — TMP_Dropdown이 Template을 복제하고 Content 높이를 항목 수에 맞춘다
            var template = Sliced("Template", box.rectTransform, 0f, 0f, width, DropdownItemHeight, "field");
            template.raycastTarget = true;
            var templateRect = template.rectTransform;
            templateRect.anchorMin = new Vector2(0f, 0f);
            templateRect.anchorMax = new Vector2(1f, 0f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.anchoredPosition = new Vector2(0f, 4f);   // 테두리 두께만큼 겹친다
            templateRect.sizeDelta = new Vector2(0f, DropdownItemHeight * 8f);   // 넉넉히 — 펼칠 때 항목 수 높이로 줄어든다 (늘어나지는 않는다)

            var content = NewRect("Content", templateRect);
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, DropdownItemHeight);

            var item = NewRect("Item", content);
            item.anchorMin = new Vector2(0f, 0.5f);
            item.anchorMax = new Vector2(1f, 0.5f);
            item.pivot = new Vector2(0.5f, 0.5f);
            item.anchoredPosition = Vector2.zero;
            item.sizeDelta = new Vector2(0f, DropdownItemHeight);

            var itemBackground = NewRect("Item Background", item);
            Stretch(itemBackground, 6f);
            var itemImage = itemBackground.gameObject.AddComponent<Image>();
            itemImage.color = ItemHighlight;
            itemImage.raycastTarget = true;

            var itemLabel = Label("Item Label", item, 27f, 0f, width - 54f, DropdownItemHeight, "", 28f, GraphicText, TextAlignmentOptions.Left, font);

            var itemToggle = item.gameObject.AddComponent<Toggle>();
            itemToggle.targetGraphic = itemImage;
            itemToggle.isOn = false;
            var itemColors = itemToggle.colors;                    // 보통은 투명, 가리키거나 현재 선택인 항목만 분홍
            itemColors.normalColor = new Color(1f, 1f, 1f, 0f);
            itemColors.highlightedColor = Color.white;
            itemColors.selectedColor = Color.white;
            itemColors.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            itemColors.fadeDuration = 0.05f;
            itemToggle.colors = itemColors;

            template.gameObject.SetActive(false);

            var dropdown = box.gameObject.AddComponent<TMP_Dropdown>();
            dropdown.targetGraphic = box;
            dropdown.template = templateRect;
            dropdown.captionText = caption;
            dropdown.itemText = itemLabel;
            ApplyTint(dropdown);
            return dropdown;
        }

        /// <param name="trackOffset">막대가 행 중심보다 아래로 내려간 거리</param>
        private static Slider MakeSlider(string name, RectTransform parent, float x, float y, float height, float trackOffset,
                                         string fillSprite, string handleSprite)
        {
            const float trackHeight = 26f;
            const float handleWidth = 54.6f;
            const float inset = handleWidth / 2f;      // 주사위가 막대 밖으로 나가지 않게

            var root = NewRect(name, parent);
            Place(root, x, y, SliderWidth, height);

            var track = NewImage("Background", root, "slider_track", Image.Type.Sliced);
            track.raycastTarget = true;                // 막대 아무 곳이나 눌러 값 이동
            Band(track.rectTransform, 0f, trackOffset, trackHeight);

            // 채움의 오른쪽 끝 = 주사위 중심. 왼쪽은 막대 끝까지 닿도록 inset만큼 밖으로 뺀다.
            var fillArea = NewRect("Fill Area", root);
            Band(fillArea, inset, trackOffset, trackHeight);
            var fill = NewImage("Fill", fillArea, fillSprite, Image.Type.Sliced);
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = new Vector2(-inset, 0f);
            fillRect.offsetMax = Vector2.zero;

            var handleArea = NewRect("Handle Slide Area", root);
            handleArea.anchorMin = Vector2.zero;
            handleArea.anchorMax = Vector2.one;
            handleArea.offsetMin = new Vector2(inset, 0f);
            handleArea.offsetMax = new Vector2(-inset, 0f);
            var handle = NewImage("Handle", handleArea, handleSprite, Image.Type.Simple);
            handle.raycastTarget = true;
            var handleRect = handle.rectTransform;
            handleRect.anchorMin = Vector2.zero;
            handleRect.anchorMax = new Vector2(0f, 1f);
            handleRect.sizeDelta = new Vector2(handleWidth, 0f);
            handleRect.anchoredPosition = Vector2.zero;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.targetGraphic = handle;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            ApplyTint(slider);
            return slider;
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
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>부모 가로를 (좌우 inset만 빼고) 채우는 높이 height의 띠. 세로 중심에서 down만큼 아래.</summary>
        private static void Band(RectTransform rect, float inset, float down, float height)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.offsetMin = new Vector2(inset, -down - height / 2f);
            rect.offsetMax = new Vector2(-inset, -down + height / 2f);
        }

        private static Image NewImage(string name, RectTransform parent, string sprite, Image.Type type)
        {
            var rect = NewRect(name, parent);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(sprite);
            image.type = type;
            image.pixelsPerUnitMultiplier = SpriteScale;
            image.raycastTarget = false;
            return image;
        }

        private static Image Sliced(string name, RectTransform parent, float x, float y, float width, float height, string sprite)
        {
            var image = NewImage(name, parent, sprite, Image.Type.Sliced);
            Place(image.rectTransform, x, y, width, height);
            return image;
        }

        private static Image Simple(string name, RectTransform parent, float x, float y, float width, float height, string sprite)
        {
            var image = NewImage(name, parent, sprite, Image.Type.Simple);
            Place(image.rectTransform, x, y, width, height);
            return image;
        }

        /// <summary>한 줄 글자. 상자(= CSS 줄 상자) 안에서 세로 가운데 — 피그마의 줄 높이 normal과 같은 중심이 된다.</summary>
        private static TextMeshProUGUI Label(string name, RectTransform parent, float x, float y, float width, float height,
                                             string text, float size, Color color, TextAlignmentOptions alignment, TMP_FontAsset font)
        {
            var rect = NewRect(name, parent);
            Place(rect, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;               // Left/Center = 세로 가운데 포함
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static Sprite LoadSprite(string name)
        {
            var sprite = Resources.Load<Sprite>(SpriteRoot + name);
            if (sprite == null) Debug.LogError($"[SettingsPanel] 스프라이트 없음: Resources/{SpriteRoot}{name}");
            return sprite;
        }

        /// <summary>런타임에 조립하는 UI의 기본 글꼴 — Resources/Fonts의 Maplestory Light. &lt;b&gt;는 Maplestory Bold로 그린다.</summary>
        internal static TMP_FontAsset DefaultFont
        {
            get
            {
                var light = ResolveFont(Resources.Load<Font>("Fonts/Maplestory Light"));
                var bold = ResolveFont(Resources.Load<Font>("Fonts/Maplestory Bold"));
                // 폴백으로 떨어졌을 때 프로젝트 공용 기본 폰트 에셋은 건드리지 않는다
                if (light != TMP_Settings.defaultFontAsset && bold != TMP_Settings.defaultFontAsset)
                    light.fontWeightTable[BoldWeightIndex].regularTypeface = bold;
                return light;
            }
        }

        /// <summary>큰 제목·이름용 글꼴 — ONE Mobile POP.</summary>
        internal static TMP_FontAsset TitleFont => ResolveFont(Resources.Load<Font>("Fonts/ONE Mobile POP OTF"));

        private const int BoldWeightIndex = 7;     // TMP 굵기 표에서 700(Bold) 자리

        /// <summary>
        /// 폰트 파일에서 동적 TMP 폰트 에셋을 한 번 만들어 재사용한다 (글자는 쓰일 때 아틀라스에 추가).
        /// 원본이 없거나 실패하면 TMP 기본 폰트로 떨어진다.
        /// </summary>
        internal static TMP_FontAsset ResolveFont(Font source)
        {
            if (source == null) return TMP_Settings.defaultFontAsset;
            if (Fonts.TryGetValue(source, out var cached) && cached != null) return cached;

            var created = TMP_FontAsset.CreateFontAsset(source, 64, 6, GlyphRenderMode.SDFAA, 1024, 1024);
            if (created != null)
            {
                created.name = source.name + " (Runtime SDF)";
                var fallback = TMP_Settings.defaultFontAsset;
                if (fallback != null)
                {
                    // CreateFontAsset은 Shader.Find로 모바일 SDF 셰이더를 찾는데, 빌드에 그 셰이더가 안 들어가 있을 수 있다.
                    // 기본 폰트가 쓰는 셰이더는 빌드에 반드시 포함되므로 그쪽으로 맞춘다 (머티리얼 속성 이름은 같다).
                    if (fallback.material != null && fallback.material.shader != null)
                        created.material.shader = fallback.material.shader;
                    // 런타임에 만든 폰트 에셋은 fallback 목록이 null이라 직접 만들어 줘야 한다.
                    if (created.fallbackFontAssetTable == null)
                        created.fallbackFontAssetTable = new List<TMP_FontAsset>();
                    created.fallbackFontAssetTable.Add(fallback);   // 폰트에 없는 글자는 기본 폰트로
                }
            }
            else
            {
                Debug.LogWarning($"[SettingsPanel] '{source.name}'로 TMP 폰트를 만들지 못해 기본 폰트를 씁니다.");
            }

            return Fonts[source] = created != null ? created : TMP_Settings.defaultFontAsset;
        }

        private static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

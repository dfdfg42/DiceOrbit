using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 캐릭터 선택 화면의 모양 — 피그마 "character_select_screen" 프레임(1920x1080 기준, node 970:133) 그대로.
    /// 배경(병 아래)과 장식·제목·말풍선(병 위)을 코드로 조립하고, 병 하나의 생김새(병·실루엣·구름)를 정해 준다.
    /// 좌표는 전부 화면 왼쪽 위 기준의 피그마 px. 스프라이트는 Resources/UI/CharacterSelect
    /// (Tools/make_character_select_sprites.py로 정리). 동작은 <see cref="CharacterSelectionUI"/>가 맡는다.
    /// </summary>
    internal static class CharacterSelectStage
    {
        public sealed class Refs
        {
            /// <summary>말풍선 첫 줄 — "함께할 캐릭터를 n마리".</summary>
            public TMP_Text TalkLine1;
            /// <summary>말풍선 묶음 — 상세 화면에서는 왼쪽으로 옮겨 온 병을 가리므로 숨긴다.</summary>
            public GameObject Talk;
        }

        /// <summary>병 하나의 생김새. 실루엣·구름 위치는 병 왼쪽 위 기준.</summary>
        public struct BottleLook
        {
            public Sprite Bottle, Line, Cloud;
            public Rect LineRect, CloudRect;
        }

        private const string SpriteRoot = "UI/CharacterSelect/";
        private static readonly Vector2 ScreenSize = new Vector2(1920f, 1080f);

        // 병 배치 (피그마: 병 385.774 x 502.196, 왼쪽 356 / 756.77 / 1157.55, 위 461)
        public static readonly Vector2 BottleSize = new Vector2(385.774f, 502.196f);
        private const float BottlePitch = 400.775f;
        private static readonly Vector2 MiddleBottleCenter = new Vector2(949.657f, 712.098f);

        private static readonly Color Background = Hex(0xDACDFC);
        private static readonly Color Ink = Hex(0x520033);
        private const string CountColor = "#B22659";

        private static readonly Vector2 CloudSize = new Vector2(321.642f, 88.797f);
        private static readonly string[] BottleColors = { "pink", "purple", "blue" };

        // 캐릭터마다 정해진 병 색과 실루엣 (피그마 alch / mage / rogue 묶음)
        private static readonly Dictionary<string, (string color, string line, Rect lineRect)> KnownLooks =
            new Dictionary<string, (string, string, Rect)>
            {
                { "연금술사", ("pink", "line_alchemist", new Rect(51.3f, 229.89f, 286.124f, 231.859f)) },
                { "마법사", ("purple", "line_mage", new Rect(48.35f, 209.17f, 278.231f, 255.538f)) },
                { "도적", ("blue", "line_rogue", new Rect(74.98f, 206.21f, 235.805f, 255.538f)) },
            };

        // 피그마에 없는 전사: 남는 병 색을 쓰고, 그 색으로 구운 실루엣을 다른 실루엣과 같은 바닥선에 놓는다.
        private const string WarriorName = "전사";
        private static readonly Rect WarriorLineRect = new Rect(49.9f, 233f, 286f, 229f);

        // ── 배치 ───────────────────────────────────────────────

        /// <summary>병들을 담는 영역을 피그마 위치(가운데 병 기준)에 맞춘다. 병은 이 영역 중심 기준으로 놓는다.</summary>
        public static void PlaceBottleArea(RectTransform area)
        {
            area.anchorMin = area.anchorMax = area.pivot = new Vector2(0.5f, 0.5f);
            area.sizeDelta = new Vector2(BottlePitch * 2f + BottleSize.x, BottleSize.y);
            area.anchoredPosition = new Vector2(MiddleBottleCenter.x - ScreenSize.x / 2f, ScreenSize.y / 2f - MiddleBottleCenter.y);
        }

        /// <summary>count개 중 index번째 병의 중심 (병 영역 중심 기준). 3개면 피그마 자리 그대로, 적으면 가운데로 모은다.</summary>
        public static Vector2 BottlePosition(int index, int count)
            => new Vector2((index - (count - 1) / 2f) * BottlePitch, 0f);

        /// <summary>선택지 순서대로 병 생김새를 정한다. 정해진 색이 없는 캐릭터는 이번 선택지에서 남는 색을 쓴다.</summary>
        public static BottleLook[] ResolveLooks(IReadOnlyList<string> characterNames)
        {
            var colors = new string[characterNames.Count];
            var free = new List<string>(BottleColors);
            for (int i = 0; i < colors.Length; i++)
            {
                if (characterNames[i] != null && KnownLooks.TryGetValue(characterNames[i], out var known))
                {
                    colors[i] = known.color;
                    free.Remove(known.color);
                }
            }

            var looks = new BottleLook[colors.Length];
            int spare = 0;
            for (int i = 0; i < colors.Length; i++)
            {
                string line = null;
                var lineRect = WarriorLineRect;
                if (colors[i] != null)
                {
                    var known = KnownLooks[characterNames[i]];
                    line = known.line;
                    lineRect = known.lineRect;
                }
                else
                {
                    colors[i] = free.Count > 0 ? free[spare++ % free.Count] : BottleColors[spare++ % BottleColors.Length];
                    if (characterNames[i] == WarriorName) line = "line_warrior_" + colors[i];
                    else Debug.LogWarning($"[CharacterSelect] '{characterNames[i]}'의 실루엣이 없어 빈 병으로 보여 줍니다.");
                }

                looks[i] = new BottleLook
                {
                    Bottle = LoadSprite("bottle_" + colors[i]),
                    Cloud = LoadSprite("cloud_" + colors[i]),
                    Line = line != null ? LoadSprite(line) : null,
                    LineRect = lineRect,
                    // 분홍 병만 구름이 1 아래에 있다
                    CloudRect = new Rect(32.56f, colors[i] == "pink" ? 393.67f : 392.68f, CloudSize.x, CloudSize.y),
                };
            }
            return looks;
        }

        // ── 조립 ───────────────────────────────────────────────

        /// <summary>
        /// 병 영역(bottleArea) 바로 아래에 배경을, 바로 위에 장식·제목·말풍선을 만든다.
        /// 배경이 불투명이라 같은 캔버스의 앞쪽 형제(예전 배경·제목)는 가려진다.
        /// </summary>
        public static Refs Build(RectTransform canvasRoot, RectTransform bottleArea)
        {
            var refs = new Refs();
            var font = SettingsPanelBuilder.DefaultFont;

            // ── 병 아래 ──
            var back = NewRect("StageBack", canvasRoot);
            Stretch(back);
            back.SetSiblingIndex(bottleArea.GetSiblingIndex());

            var color = NewRect("Color", back);      // 16:9보다 넓거나 높은 화면의 남는 자리까지 채우고, 뒤쪽 클릭을 막는다
            Stretch(color);
            var colorImage = color.gameObject.AddComponent<Image>();
            colorImage.color = Background;
            colorImage.raycastTarget = true;

            var art = Board("Art", back);
            Picture("Rainbow", art, 134.44f, -126f, 2033.35f, 1389f, "rainbow");
            Picture("CloudBack", art, 0f, 0f, 1920f, 1080f, "cloud_bg");
            Picture("Character", art, 145f, 0f, 1749f, 984f, "char");
            Picture("Cushion", art, 25f, 3f, 1749f, 983.813f, "cushion");
            Picture("Hand", art, 574.3f, 396.52f, 752f, 168f, "hand");
            Picture("Desk", art, 109f, 714f, 1700f, 412f, "desk");
            Picture("CloudFront", art, 0f, 0f, 1920f, 1080f, "cloud_front");
            Picture("BottleShadow", art, 352f, 855f, 1196f, 126f, "bottle_shadow");

            // ── 병 위 ──
            var front = Board("StageFront", canvasRoot);
            front.SetSiblingIndex(bottleArea.GetSiblingIndex() + 1);

            Picture("Sparkles", front, 147f, 75f, 1687f, 333f, "sparkles");
            Picture("StarsLeft", front, 44f, 857f, 221f, 204f, "stars_left");
            Picture("StarsRight", front, 1707f, 857f, 178f, 204f, "stars_right");

            Picture("TitleChip", front, 33f, 25f, 404f, 126f, "title_chip");
            Label("Title", front, 196f, 51f, 230f, 74f, "캐릭터 선택", 38f, font);

            // 말풍선: 줄 높이 42인 두 줄
            var talk = Board("Talk", front);
            refs.Talk = talk.gameObject;
            Picture("Bubble", talk, 33f, 169f, 442f, 153f, "talk_bubble");
            refs.TalkLine1 = Label("Line1", talk, 85f, 204f, 330f, 42f, "", 33f, font);
            Label("Line2", talk, 85f, 246f, 330f, 42f, "선택해주세요!", 33f, font);

            Picture("ZSmall", front, 1558.04f, 82.63f, 52f, 70f, "z_small");
            Picture("ZBig", front, 1630.07f, 45.57f, 61f, 88f, "z_big");
            Picture("LightLeft", front, 47.48f, 551.73f, 62.04f, 67.53f, "light_left");
            Picture("LightTop", front, 1654f, 341f, 84f, 100f, "light_top");
            Picture("LightRight", front, 1827f, 551f, 67.2f, 80f, "light_right");

            return refs;
        }

        /// <summary>말풍선 첫 줄 글자 — 골라야 할 수만 강조색.</summary>
        public static string TalkLine(int remaining)
            => $"함께할 캐릭터를 <color={CountColor}>{remaining}마리</color>";

        // ── 기본 조각 ──────────────────────────────────────────

        private static RectTransform NewRect(string name, RectTransform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = parent.gameObject.layer;
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>부모 가운데에 놓인 1920x1080 판 — 이 안에서는 피그마 좌표를 그대로 쓴다.</summary>
        private static RectTransform Board(string name, RectTransform parent)
        {
            var rect = NewRect(name, parent);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = ScreenSize;
            rect.anchoredPosition = Vector2.zero;
            return rect;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        /// <summary>부모 왼쪽 위 기준 (x, y)에 w x h로 놓는다 — 피그마 좌표 그대로 (y는 아래로 증가).</summary>
        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, -y);
        }

        private static void Picture(string name, RectTransform parent, float x, float y, float width, float height, string sprite)
        {
            var rect = NewRect(name, parent);
            Place(rect, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = LoadSprite(sprite);
            image.raycastTarget = false;
        }

        /// <summary>한 줄 글자. 상자(= CSS 줄 상자) 안에서 왼쪽·세로 가운데.</summary>
        private static TextMeshProUGUI Label(string name, RectTransform parent, float x, float y, float width, float height,
                                             string text, float size, TMP_FontAsset font)
        {
            var rect = NewRect(name, parent);
            Place(rect, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = Ink;
            label.alignment = TextAlignmentOptions.Left;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private static Sprite LoadSprite(string name)
        {
            var sprite = Resources.Load<Sprite>(SpriteRoot + name);
            if (sprite == null) Debug.LogError($"[CharacterSelect] 스프라이트 없음: Resources/{SpriteRoot}{name}");
            return sprite;
        }

        private static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

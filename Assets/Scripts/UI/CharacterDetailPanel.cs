using System.Collections;
using System.Collections.Generic;
using System.Linq;
using DiceOrbit.Data.Skills;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 병을 고른 뒤의 캐릭터 상세 화면 — 피그마 984:28(마법사) / 987:456(연금술사) / 987:616(전사) / 987:776(도적) 그대로.
    /// 틀은 한 번만 조립하고, <see cref="Show"/>가 캐릭터별 그림·색과 프리셋의 실제 수치·스킬 문구를 채운다.
    /// 좌표는 1920x1080 화면 왼쪽 위 기준의 피그마 px. 스프라이트는 Resources/UI/CharacterDetail
    /// (Tools/make_character_detail_sprites.mjs). 열고 닫는 흐름은 <see cref="CharacterSelectionUI"/>가 맡는다.
    /// </summary>
    internal sealed class CharacterDetailPanel
    {
        /// <summary>캐릭터마다 다른 그림과 자리. Rect는 각자의 틀 왼쪽 위 기준, Art·Sparkles만 화면 기준.</summary>
        private sealed class Look
        {
            public string Key;                 // 스프라이트 접미사
            public string PassiveIcon, ActiveIcon;
            public Rect Face, Passive, Active; // 네모 틀 안의 그림
            public float PassiveTilt;          // 시계 방향 각도
            public Rect Art;                   // 전신 그림 900x1200이 놓이는 자리 (그림자 여백 제외)
            public Color LevelText;            // 이름 옆 알약 글자
            public string PassivePill;
            public Rect[] Sparkles;
        }

        private const string SpriteRoot = "UI/CharacterDetail/";
        private const string FrameSprite = "UI/SettingsPanel/window";
        private const string CloseBoxSprite = "UI/TutorialPrompt/close_box";
        private const string CloseIconSprite = "UI/SettingsPanel/icon_close";
        private const float BoxSpriteScale = 2f;        // 상자 스프라이트는 2배 해상도
        private const float ArtMargin = 30f / 900f;     // art_*에 그림자용으로 더한 여백 (그림 폭 대비)

        private const float BodyLeft = 193f;            // 스킬 줄에서 아이콘 오른쪽 글 영역의 왼쪽
        private const float BodyWidth = 690f;
        private const int MaxPoints = 3;

        private static readonly Vector2 ScreenSize = new Vector2(1920f, 1080f);
        private static readonly Rect WindowRect = new Rect(93f, 164.5f, 1031f, 751f);
        private static readonly Rect SelectRect = new Rect(1227.5f, 895f, 524f, 132f);     // 피그마(875)보다 20 아래 — 캐릭터 발과 간격

        // ── 등장 연출 (제자리 근처에서 짧게 미끄러지며 나타난다) ──
        private static readonly Vector2 WindowFrom = new Vector2(-140f, 0f);
        private static readonly Vector2 SelectFrom = new Vector2(0f, -60f);
        private static readonly Vector2 ArtFrom = new Vector2(150f, 0f);
        private const float OverlayFadeTime = 0.2f;
        private const float NextStartRatio = 0.4f;      // 앞 요소가 이만큼 진행되면 다음 요소가 출발한다
        private const float FadeRatio = 0.5f;           // 이동 시간 중 앞쪽 이만큼 동안 선명해진다
        private const float ButtonFadeRatio = 0.8f;     // 버튼은 더 길고 부드럽게 선명해진다
        private const float SparkleTime = 0.26f;
        private const float SparkleStagger = 0.06f;
        private const float MaxFrameStep = 1f / 30f;    // 첫 로딩으로 프레임이 밀려도 연출을 건너뛰지 않게

        private static readonly Color Overlay = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color NameText = Hex(0x721D71);
        private static readonly Color SkillText = Hex(0x5D1D72);
        private static readonly Color ActiveTagText = Hex(0x721D1D);
        private static readonly Color BodyText = Hex(0x510052);

        private static readonly Dictionary<string, Look> Looks = new Dictionary<string, Look>
        {
            { "연금술사", new Look {
                Key = "alch", LevelText = Hex(0x721D71), PassivePill = "pill_passive_alch",
                Face = new Rect(0f, 0.5f, 188f, 188f),
                Passive = new Rect(21f, 21f, 123f, 123f), Active = new Rect(6f, 4.93f, 153f, 152.84f),
                Art = new Rect(1196f, 85.8f, 598f, 797.35f),
                Sparkles = new[] { new Rect(1184f, 429f, 83f, 95f), new Rect(1683f, 321f, 62f, 70f), new Rect(1755f, 436f, 78f, 88f) } } },
            { "전사", new Look {
                Key = "warr", LevelText = Hex(0x721D1D), PassivePill = "pill_mage",
                PassiveIcon = "방진", ActiveIcon = "대검베기",
                Face = new Rect(21f, 28.5f, 146f, 146f),
                Passive = new Rect(14.59f, 18.04f, 127.531f, 128.393f), Active = new Rect(27f, 26.5f, 112f, 112f),
                Art = new Rect(1196.5f, 86f, 597f, 796f),
                Sparkles = new[] { new Rect(1204f, 499f, 83f, 95f), new Rect(1696f, 646f, 62f, 70f), new Rect(1745f, 436f, 78f, 88f) } } },
            { "마법사", new Look {
                Key = "mage", LevelText = Hex(0x5D1D72), PassivePill = "pill_mage",
                PassiveIcon = "마력회로", ActiveIcon = "마력콤보",
                Face = new Rect(7f, 8f, 172f, 172f),
                Passive = new Rect(10f, 9f, 145f, 145f), Active = new Rect(10f, 9.5f, 146f, 146f),
                Art = new Rect(1171f, 48.6f, 648f, 864f),
                Sparkles = new[] { new Rect(1204f, 499f, 83f, 95f), new Rect(1299f, 153f, 62f, 70f), new Rect(1731f, 436f, 78f, 88f) } } },
            { "도적", new Look {
                Key = "rogue", LevelText = Hex(0x1D5672), PassivePill = "pill_mage",
                Face = new Rect(-3f, -0.5f, 185f, 185f),
                Passive = new Rect(19f, 29f, 128f, 112f), Active = new Rect(12.49f, 11.25f, 141.03f, 140.5f),
                Art = new Rect(1167.5f, 41.45f, 655f, 872.5f),
                Sparkles = new[] { new Rect(1204f, 432f, 83f, 95f), new Rect(1665f, 250f, 62f, 70f), new Rect(1747f, 358f, 78f, 88f) } } },
        };

        public Button Close { get; private set; }
        public Button Select { get; private set; }
        /// <summary>상세 화면의 왼쪽 정보 창.</summary>
        public RectTransform Window { get; private set; }

        private GameObject _root;
        private Image _overlay;
        private CanvasGroup _windowGroup, _selectGroup, _artGroup;
        private TMP_FontAsset _titleFont, _bodyFont;

        private Image _faceBox, _face, _levelPill, _passiveIcon, _passivePill, _activeIcon, _art;
        private RectTransform _statPill;
        private TMP_Text _name, _stat, _hp, _passiveName, _activeName;
        private readonly GameObject[] _pointRows = new GameObject[MaxPoints];
        private readonly TMP_Text[] _points = new TMP_Text[MaxPoints];
        private RectTransform _conditionChip, _damageChip;
        private TMP_Text _condition, _damage;
        private readonly RectTransform[] _sparkles = new RectTransform[3];

        public void SetVisible(bool visible) => _root.SetActive(visible);

        // ── 내용 채우기 ─────────────────────────────────────────

        public void Show(Core.CharacterPreset preset)
        {
            SetVisible(true);      // 꺼진 TMP는 글자 폭을 재지 못한다 — 먼저 켠다

            if (!Looks.TryGetValue(preset.CharacterName ?? string.Empty, out var look))
            {
                Debug.LogWarning($"[CharacterDetail] '{preset.CharacterName}'의 상세 그림이 없어 프리셋 그림으로 보여 줍니다.");
                look = Looks["마법사"];
                ApplyLook(look);
                SetSprite(_face, preset.Portrait);
                SetSprite(_art, preset.CharacterWindowSprite != null ? preset.CharacterWindowSprite : preset.Portrait);
                _passiveIcon.enabled = _activeIcon.enabled = false;
            }
            else ApplyLook(look);

            _name.text = preset.CharacterName;
            _stat.text = $"공격력 {preset.Attack}";
            _hp.text = $"{preset.MaxHP}/{preset.MaxHP}";
            // 알약은 이름 길이를 따라간다 (피그마: 이름 끝에서 30)
            float pillWidth = _stat.preferredWidth + 62f;
            Place(_statPill, 210f + _name.preferredWidth + 30f, 29f, pillWidth, 55f);

            var passive = preset.StartingPassives?.FirstOrDefault(p => p != null);
            _passiveName.text = passive != null ? passive.PassiveName : "없음";
            var points = passive != null ? passive.GetSelectionPoints() : null;
            for (int i = 0; i < MaxPoints; i++)
            {
                bool used = points != null && i < points.Count && !string.IsNullOrWhiteSpace(points[i]);
                _pointRows[i].SetActive(used);
                if (used) _points[i].text = points[i];
            }

            var active = preset.StartingActives?.FirstOrDefault(a => a != null);
            _activeName.text = active != null ? active.SkillName : "없음";
            float x = FillChip(_conditionChip, _condition, Emphasize(active?.FormatDiceCondition()), BodyLeft, 70f);
            FillChip(_damageChip, _damage, active?.GetSelectionDamageText(), x, 70f);
        }

        /// <summary>
        /// 등장 연출: 정보 창(왼쪽) → Select 버튼(아래) → 캐릭터(오른쪽) → 반짝이.
        /// 앞 요소가 끝나기 전에 다음 요소가 출발해 한 흐름으로 이어진다. <see cref="Show"/> 다음에 부른다.
        /// </summary>
        public IEnumerator PlayEntranceRoutine(float panelDuration, float buttonDuration, float characterDuration)
        {
            float buttonDelay = panelDuration * NextStartRatio;
            float characterDelay = buttonDelay + buttonDuration * NextStartRatio;
            float sparkleDelay = characterDelay + characterDuration * NextStartRatio;
            float total = Mathf.Max(
                Mathf.Max(OverlayFadeTime, panelDuration),
                Mathf.Max(buttonDelay + buttonDuration, characterDelay + characterDuration),
                sparkleDelay + SparkleStagger * (_sparkles.Length - 1) + SparkleTime);

            var select = (RectTransform)Select.transform;
            var art = _art.rectTransform;
            // 시작 위치에서 누적하지 않고 늘 제자리를 기준으로 계산한다 — 도중에 끊겨도 어긋나지 않는다
            var windowRest = CenterOf(WindowRect);
            var selectRest = CenterOf(SelectRect);
            var artRest = art.anchoredPosition;     // Show가 캐릭터별 자리에 놓아 둔 상태

            for (float elapsed = 0f; ; elapsed += Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep))
            {
                _overlay.color = new Color(Overlay.r, Overlay.g, Overlay.b, Overlay.a * Progress(elapsed, 0f, OverlayFadeTime));

                float panel = Progress(elapsed, 0f, panelDuration);
                Slide(Window, _windowGroup, windowRest, WindowFrom, panel, UiMotion.EaseOutCubic(panel));

                float button = Progress(elapsed, buttonDelay, buttonDuration);
                // 되튐 없이 감속만 한다. 선명해지는 것도 이동과 함께 끝나야 중간에 멈춘 듯 보이지 않는다
                Slide(select, _selectGroup, selectRest, SelectFrom, button, UiMotion.EaseOutCubic(button));
                _selectGroup.alpha = Mathf.SmoothStep(0f, 1f, button / ButtonFadeRatio);

                float character = Progress(elapsed, characterDelay, characterDuration);
                Slide(art, _artGroup, artRest, ArtFrom, character, UiMotion.EaseOutCubic(character));

                for (int i = 0; i < _sparkles.Length; i++)
                {
                    float pop = Progress(elapsed, sparkleDelay + SparkleStagger * i, SparkleTime);
                    _sparkles[i].localScale = Vector3.one * UiMotion.EaseOutBack(pop);
                }

                if (elapsed >= total) yield break;      // 마지막 값(제자리)을 적용한 뒤 끝낸다
                yield return null;
            }
        }

        private static void Slide(RectTransform rect, CanvasGroup group, Vector2 rest, Vector2 from, float progress, float eased)
        {
            rect.anchoredPosition = rest + from * (1f - eased);
            group.alpha = Mathf.Clamp01(progress / FadeRatio);
        }

        private static float Progress(float elapsed, float delay, float duration)
            => duration > 0f ? Mathf.Clamp01((elapsed - delay) / duration) : (elapsed >= delay ? 1f : 0f);

        private void ApplyLook(Look look)
        {
            SetSprite(_faceBox, Load("box_" + look.Key));
            SetSprite(_face, Load("face_" + look.Key));
            Place(_face.rectTransform, look.Face);

            SetSprite(_levelPill, Load("pill_" + look.Key));
            _stat.color = look.LevelText;

            SetSprite(_passivePill, Load(look.PassivePill));
            SetSprite(_passiveIcon, Load(look.PassiveIcon ?? "passive_" + look.Key));
            PlaceCentered(_passiveIcon.rectTransform, look.Passive);
            _passiveIcon.rectTransform.localEulerAngles = new Vector3(0f, 0f, -look.PassiveTilt);

            SetSprite(_activeIcon, Load(look.ActiveIcon ?? "active_" + look.Key));
            Place(_activeIcon.rectTransform, look.Active);

            SetSprite(_art, Load("art_" + look.Key));
            float margin = look.Art.width * ArtMargin;
            Place(_art.rectTransform, look.Art.x - margin, look.Art.y - margin, look.Art.width + margin * 2f, look.Art.height + margin * 2f);

            SetSprite((Image)Select.targetGraphic, Load("select_" + look.Key));

            for (int i = 0; i < _sparkles.Length; i++)
            {
                // 피그마에서 그림이 틀보다 크게 들어가 있다 (126% x 121%)
                var s = look.Sparkles[i];
                PlaceCentered(_sparkles[i], new Rect(s.x - s.width * 0.127f, s.y - s.height * 0.1095f, s.width * 1.2619f, s.height * 1.2117f));
            }
        }

        /// <summary>글자 폭에 맞춰 칩을 놓고 다음 칩의 x를 돌려준다. 글이 없으면 숨긴다.</summary>
        private static float FillChip(RectTransform chip, TMP_Text label, string text, float x, float y)
        {
            const float padding = 25f, iconAndGap = 53f, spacing = 18f;
            bool used = !string.IsNullOrWhiteSpace(text);
            chip.gameObject.SetActive(used);
            if (!used) return x;

            label.text = text;
            float width = padding * 2f + iconAndGap + label.preferredWidth;
            Place(chip, x, y, width, 65f);
            return x + width + spacing;
        }

        /// <summary>"주사위 눈 4 이상" → 숫자부터 굵게. 숫자가 없으면("홀수 눈") 전체를 굵게.</summary>
        internal static string Emphasize(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            int digit = 0;
            while (digit < text.Length && !char.IsDigit(text[digit])) digit++;
            if (digit == text.Length) digit = 0;
            return $"{text.Substring(0, digit)}<b>{text.Substring(digit)}</b>";
        }

        // ── 조립 ───────────────────────────────────────────────

        public static CharacterDetailPanel Build(RectTransform canvasRoot)
        {
            var panel = new CharacterDetailPanel
            {
                _titleFont = SettingsPanelBuilder.TitleFont,
                _bodyFont = SettingsPanelBuilder.DefaultFont,
            };
            panel.BuildAll(canvasRoot);
            panel.SetVisible(false);
            return panel;
        }

        private void BuildAll(RectTransform canvasRoot)
        {
            var root = NewRect("CharacterDetail", canvasRoot);
            Stretch(root);
            _root = root.gameObject;

            // 뒤 화면을 어둡게 + 클릭 차단
            _overlay = root.gameObject.AddComponent<Image>();
            _overlay.color = Overlay;
            _overlay.raycastTarget = true;

            var board = NewRect("Board", root);
            board.anchorMin = board.anchorMax = board.pivot = new Vector2(0.5f, 0.5f);
            board.sizeDelta = ScreenSize;

            BuildWindow(board);

            _art = Picture("Art", board, default, null);
            _artGroup = _art.gameObject.AddComponent<CanvasGroup>();
            var select = Picture("Button_Select", board, SelectRect, null);
            PlaceCentered(select.rectTransform, SelectRect);
            _selectGroup = select.gameObject.AddComponent<CanvasGroup>();
            Select = MakeButton(select);
            for (int i = 0; i < _sparkles.Length; i++)
                _sparkles[i] = Picture("Sparkle" + i, board, default, Load("sparkle")).rectTransform;
        }

        private void BuildWindow(RectTransform board)
        {
            Window = NewRect("Window", board);
            PlaceCentered(Window, WindowRect);
            _windowGroup = Window.gameObject.AddComponent<CanvasGroup>();

            // 흰 바깥 띠 10이 창 밖으로 나간다
            Box("Frame", Window, new Rect(-10f, 24f, 998f, 737f), Resources.Load<Sprite>(FrameSprite));
            Line("LineTop", Window, new Rect(8f, 275f, 962f, 6f), Hex(0x6D0044));
            Line("LineMiddle", Window, new Rect(39f, 520f, 900f, 3f), Hex(0xA97F99));

            // ── 얼굴·이름·체력 ──
            var info = NewRect("Info", Window);
            Place(info, 40f, 69f, 541f, 188f);
            _faceBox = Box("FaceBox", info, new Rect(11f, 10f, 165f, 164f), null);
            _face = Picture("Face", info, default, null);
            _name = Label("Name", info, new Rect(210f, 26f, 400f, 61f), 55f, NameText, _titleFont);
            _levelPill = Box("Stat", info, default, null);
            _statPill = _levelPill.rectTransform;
            _stat = CenterLabel(_statPill, 30f, NameText);
            Label("HpTitle", info, new Rect(217f, 110f, 60f, 39f), 35f, NameText, _titleFont).text = "HP";
            Picture("Heart", info, new Rect(276f, 89f, 60f, 70f), Load("heart"));
            _hp = Label("Hp", info, new Rect(346f, 110f, 300f, 39f), 35f, NameText, _titleFont);

            // ── 패시브 ──
            var passive = SkillRow("Passive", 312f, "패시브", SkillText, out _passivePill, out _passiveIcon, out _passiveName);
            for (int i = 0; i < MaxPoints; i++)
            {
                var row = NewRect("Point" + i, passive);
                Place(row, BodyLeft, 70f + 39.5f * i, BodyWidth, 31.5f);
                Picture("Bullet", row, new Rect(0f, 2.25f, 27f, 27f), Load("bullet"));
                _points[i] = Label("Text", row, new Rect(38f, 0f, BodyWidth - 38f, 31.5f), 28f, BodyText, _bodyFont);
                // 틀보다 긴 문구는 창 밖으로 나가지 않게 줄인다
                _points[i].enableAutoSizing = true;
                _points[i].fontSizeMin = 18f;
                _points[i].fontSizeMax = 28f;
                _pointRows[i] = row.gameObject;
            }

            // ── 액티브 ──
            var active = SkillRow("Active", 551f, "액티브", ActiveTagText, out var activePill, out _activeIcon, out _activeName);
            SetSprite(activePill, Load("pill_warr"));      // 붉은 알약 — 전사 색과 같다
            // 아이콘은 피그마에서 43 틀보다 크게 들어가 있고 넘친 부분은 투명하다
            _conditionChip = Chip("Condition", active, "icon_dice", new Rect(13.02f, -1.02f, 68.14f, 68.14f), out _condition);
            _damageChip = Chip("Damage", active, "icon_hit", new Rect(16.61f, 3.6f, 60.6f, 60.6f), out _damage);

            // ── 닫기 (창 오른쪽 위에 걸친다) ──
            var close = Picture("Button_Close", Window, new Rect(879f, -9f, 143f, 143f), Resources.Load<Sprite>(CloseBoxSprite));
            Picture("Icon", close.rectTransform, new Rect(29f, 29f, 86.79f, 86.79f), Resources.Load<Sprite>(CloseIconSprite));
            Close = MakeButton(close);
        }

        private RectTransform SkillRow(string name, float y, string tag, Color tagColor, out Image pill, out Image icon, out TMP_Text title)
        {
            var row = NewRect(name, Window);
            Place(row, 51f, y, BodyLeft + BodyWidth, 164f);
            var box = Box("IconBox", row, new Rect(0f, 0f, 165f, 164f), Load("box_icon"));
            icon = Picture("Icon", box.rectTransform, default, null);
            pill = Box("Tag", row, new Rect(BodyLeft, 0f, 155f, 55f), null);
            CenterLabel(pill.rectTransform, 30f, tagColor).text = tag;
            title = Label("Title", row, new Rect(BodyLeft + 173f, 0f, BodyWidth - 173f, 55f), 50f, SkillText, _titleFont);
            return row;
        }

        private RectTransform Chip(string name, RectTransform parent, string icon, Rect iconRect, out TMP_Text label)
        {
            var chip = Box(name, parent, default, Load("field"));
            Picture("Icon", chip.rectTransform, iconRect, Load(icon));
            label = Label("Text", chip.rectTransform, new Rect(78f, 0f, BodyWidth, 65f), 28f, BodyText, _bodyFont);
            return chip.rectTransform;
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

        private static void Place(RectTransform rect, Rect box) => Place(rect, box.x, box.y, box.width, box.height);

        /// <summary>Place와 같은 자리지만 중심을 축으로 — 회전하거나 커지는 것에 쓴다.</summary>
        private static void PlaceCentered(RectTransform rect, Rect box)
        {
            Place(rect, box);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = CenterOf(box);
        }

        private static Vector2 CenterOf(Rect box) => new Vector2(box.center.x, -box.center.y);

        private static Image Picture(string name, RectTransform parent, Rect box, Sprite sprite)
        {
            var rect = NewRect(name, parent);
            Place(rect, box);
            var image = rect.gameObject.AddComponent<Image>();
            SetSprite(image, sprite);
            image.raycastTarget = false;
            return image;
        }

        private static Image Box(string name, RectTransform parent, Rect box, Sprite sprite)
        {
            var image = Picture(name, parent, box, sprite);
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = BoxSpriteScale;
            return image;
        }

        private static void Line(string name, RectTransform parent, Rect box, Color color)
        {
            var image = Picture(name, parent, box, null);
            image.color = color;
            image.enabled = true;
        }

        private static void SetSprite(Image image, Sprite sprite)
        {
            image.sprite = sprite;
            image.enabled = sprite != null;      // 그림이 없으면 흰 사각형 대신 비워 둔다
        }

        private static Button MakeButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(0.94f, 0.94f, 0.94f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white;
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            return button;
        }

        /// <summary>한 줄 글자. 상자 안에서 왼쪽·세로 가운데.</summary>
        private static TMP_Text Label(string name, RectTransform parent, Rect box, float size, Color color, TMP_FontAsset font)
        {
            var rect = NewRect(name, parent);
            Place(rect, box);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAlignmentOptions.Left;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Overflow;
            label.raycastTarget = false;
            return label;
        }

        private TMP_Text CenterLabel(RectTransform parent, float size, Color color)
        {
            var label = Label("Text", parent, default, size, color, _titleFont);
            Stretch(label.rectTransform);
            label.alignment = TextAlignmentOptions.Center;
            return label;
        }

        private static Sprite Load(string name)
        {
            var sprite = Resources.Load<Sprite>(SpriteRoot + name);
            if (sprite == null) Debug.LogError($"[CharacterDetail] 스프라이트 없음: Resources/{SpriteRoot}{name}");
            return sprite;
        }

        private static Color Hex(int rgb)
            => new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, 1f);
    }
}

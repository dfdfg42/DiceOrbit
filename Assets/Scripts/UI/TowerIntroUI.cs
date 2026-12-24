using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 새 런이 시작될 때 노드 지도 위에서 한 번 재생하는 탑 도입 연출 (피그마 1012:82 ~ 1018:398).
    ///   그림자 → 형태가 드러남 → 확대 → 빛남 → 하얗게 → 시점이 긴 탑을 꼭대기에서 아래로 빠르게 훑어 내려옴 → 캐릭터 등장 → 배경색 변화 → 드래그·휠 대기
    /// 화면 상태는 전부 시각 하나로 정해진다(<see cref="Apply"/>) — 건너뛰기는 시각만 옮기면 된다.
    ///
    /// 마지막 캐릭터 화면은 지도 맨 아래 1080px와 같은 그림이라, 그 위에서 흐려지며 지도로 넘어간다.
    /// 드래그·휠을 스크롤에도 그대로 넘겨, 첫 동작으로 화면이 바뀌면서 바로 위로 이어진다.
    /// 좌표는 1920x1080 피그마 px. 스프라이트는 Resources/UI/TowerIntro (Tools/make_tower_intro_sprites.mjs).
    /// </summary>
    internal sealed class TowerIntroUI : MonoBehaviour, IPointerClickHandler, IInitializePotentialDragHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
    {
        private const string Root = "UI/TowerIntro/";
        private const float W = 1920f, H = 1080f;

        // ── 시간표 (초) ──
        private const float OpenTime = 0.4f;                            // 흰 화면에서 열린다
        private const float RevealAt = 1.3f, RevealTime = 0.9f;         // 그림자 → 색
        private const float ZoomAt = 2.3f, ZoomTime = 2.1f;             // 탑으로 다가간다
        private const float GlowAt = 4.5f, GlowTime = 0.8f;             // 탑이 빛난다
        private const float WhiteAt = 5.1f, WhiteTime = 0.55f;          // 화면이 하얗게
        private const float TopAt = 5.75f, TopFade = 0.35f;             // 흰 화면이 걷히며 탑 꼭대기가 보인다
        private const float PanAt = 5.95f, PanTime = 1.2f;              // 시점이 꼭대기에서 1층까지 내려온다
        private const float BaseAt = PanAt + PanTime;                   // 탑 앞에 도착
        private const float BlendTime = 0.3f;                           // 긴 탑 그림의 아랫단이 도착 화면에 섞인다
        private const float PlatformAt = 7.1f, PlatformTime = 0.45f;
        private const float CharactersAt = 7.4f, CharactersTime = 0.45f;
        private const float DayAt = 8.2f, DayTime = 0.9f;               // 배경색 변화
        private const float PromptAt = 8.6f, PromptTime = 0.35f;
        private const float ReadyAt = PromptAt + PromptTime;            // 이때부터 드래그·휠을 받는다
        private const float LeaveTime = 0.55f;
        private const float MaxFrameStep = 1f / 30f;                    // 로딩으로 프레임이 밀려도 연출을 건너뛰지 않게

        /// <summary>노드 화면의 탑이 캐릭터 화면보다 이만큼 아래에 그려져 있다 — 넘어갈 때 맞춰 내려간다.</summary>
        private const float MapTowerDrop = 175f;

        /// <summary>긴 탑 그림이 도착 화면 위로 솟은 높이 = 시점이 내려오는 거리. 굽기 도구의 TALL_TOP·TALL_HEIGHT와 같다.</summary>
        private const float TallTop = 2340f, TallHeight = 2496f;

        /// <summary>확대되는 층 하나: 먼 화면 자리 → 가까운 화면 자리.</summary>
        private struct Zoomed { public RectTransform Rect; public Rect Far, Near; }

        // 속도선: x, y, 폭, 높이
        private static readonly Rect[] StreakRects =
        {
            new Rect(303f, 107f, 63f, 465f), new Rect(1611f, 345f, 63f, 409f), new Rect(648f, 345f, 21f, 620f),
            new Rect(1439f, -105f, 21f, 423f), new Rect(1747f, 62f, 21f, 423f), new Rect(1294f, 153f, 11f, 663f),
            new Rect(502f, -79f, 11f, 398f), new Rect(215f, 325f, 11f, 430f), new Rect(1533f, 460f, 16f, 620f),
        };

        private ScrollRect _map;
        private System.Action _onLeave;
        private float _time, _leave = -1f;
        private bool _dragging;

        private RectTransform _cutscene, _far, _base, _prompt;
        private CanvasGroup _baseGroup, _promptGroup;
        private Image _hitArea, _white;
        private Zoomed[] _zoomed;
        private RectTransform _cloudNear;
        private Image _skyGlow, _farBack, _farMid, _glowBack, _glowMid, _towerShadow, _towerColor, _towerBig, _towerWhite, _starsFar, _tallTower;
        private RectTransform _platform, _characters, _arrow;
        private RectTransform _streakLayer;
        private Image[] _streaks;
        private Image _baseDawn, _baseDay, _charactersImage;

        // ── 조립 ───────────────────────────────────────────────

        /// <param name="onLeave">노드 화면으로 넘어가기 시작할 때 한 번.</param>
        public static TowerIntroUI Play(RectTransform canvasRoot, ScrollRect map, System.Action onLeave)
        {
            var rect = FigmaRect.New("TowerIntro", canvasRoot);
            FigmaRect.Stretch(rect);
            var intro = rect.gameObject.AddComponent<TowerIntroUI>();
            intro._map = map;
            intro._onLeave = onLeave;
            intro.Build(rect);
            intro.Apply(0f);
            return intro;
        }

        private static Image Pic(string name, RectTransform parent, Rect box, string sprite)
            => FigmaRect.Picture(name, parent, box, FigmaRect.Load(Root + sprite));

        private void Build(RectTransform root)
        {
            // 연출 내내 아래 노드를 못 누르게 막고, 드래그·휠·클릭을 받는다
            _hitArea = gameObject.AddComponent<Image>();
            _hitArea.color = Color.clear;

            BuildBase(root);

            _cutscene = FigmaRect.New("Cutscene", root);
            Center(_cutscene);
            BuildFar();
            BuildStreaks(root);
            BuildPrompt(root);

            var white = FigmaRect.New("White", root);
            FigmaRect.Stretch(white);
            _white = white.gameObject.AddComponent<Image>();
            _white.raycastTarget = false;
        }

        private void BuildFar()
        {
            _far = FigmaRect.New("Far", _cutscene);
            Center(_far);
            var full = new Rect(0f, 0f, W, H);

            Pic("Sky", _far, full, "sky_dawn");
            _skyGlow = Pic("SkyGlow", _far, full, "sky_glow");
            _farBack = Pic("CloudBack", _far, full, "far_back");
            _glowBack = Pic("CloudBackGlow", _far, full, "glow_back");
            _farMid = Pic("CloudMid", _far, full, "far_mid");
            _glowMid = Pic("CloudMidGlow", _far, full, "glow_mid");
            var light = Pic("Light", _far, full, "light");
            // 피그마는 5% 더하기(plus-lighter). 밝은 하늘 위에서는 흰색 20% 덮기가 같은 밝기다
            SetAlpha(light, 0.2f);
            _towerShadow = Pic("TowerShadow", _far, full, "tower_shadow");
            _towerColor = Pic("TowerColor", _far, full, "tower_color");
            _towerBig = Pic("TowerBig", _far, full, "tower_big");
            _towerWhite = Pic("TowerWhite", _far, full, "tower_white");
            var cloudWhite = Pic("CloudWhite", _far, full, "cloud_white");
            var cloudNear = Pic("CloudNear", _far, full, "cloud_near");
            _starsFar = Pic("Stars", _far, new Rect(156f, 140f, 1660f, 380f), "stars_far");

            Rect backNear = new Rect(-353f, -302f, 2509f, 1412f);
            Rect midFar = new Rect(0f, 63f, W, H), midNear = new Rect(-353f, -176f, 2509f, 1411f);
            Rect towerFar = new Rect(796f, 289f, 328f, 501f), towerNear = new Rect(588f, 76f, 747f, 1139f);
            _zoomed = new[]
            {
                Layer(_farBack, full, backNear), Layer(_glowBack, full, backNear),
                Layer(_farMid, midFar, midNear), Layer(_glowMid, midFar, midNear),
                Layer(light, new Rect(744f, 0f, 431f, 1091f), new Rect(470f, -581f, 980f, 2481f)),
                Layer(_towerShadow, towerFar, towerNear), Layer(_towerColor, towerFar, towerNear), Layer(_towerWhite, towerFar, towerNear),
                // 가까운 화면의 탑 그림은 아래가 잘려 있어 높이만 다르다 (윗변은 같다)
                Layer(_towerBig, new Rect(796f, 289f, 328f, 441.6f), new Rect(588f, 76f, 747f, 1004f)),
                Layer(cloudWhite, full, new Rect(-1386f, -748f, 4221f, 2404f)),
            };
            _cloudNear = cloudNear.rectTransform;
        }

        /// <summary>내려오는 동안 화면에 스치는 속도선 — 탑과 달리 화면에 붙어 있다.</summary>
        private void BuildStreaks(RectTransform root)
        {
            _streakLayer = FigmaRect.New("Streaks", root);
            Center(_streakLayer);
            var streak = FigmaRect.Load(Root + "streak");
            _streaks = new Image[StreakRects.Length];
            for (int i = 0; i < _streaks.Length; i++)
                _streaks[i] = FigmaRect.Picture("Streak" + i, _streakLayer, StreakRects[i], streak);
        }

        private void BuildBase(RectTransform root)
        {
            _base = FigmaRect.New("Base", root);
            _base.anchorMin = _base.anchorMax = _base.pivot = new Vector2(0.5f, 0f);
            _base.sizeDelta = new Vector2(W, H);
            _baseGroup = _base.gameObject.AddComponent<CanvasGroup>();

            // 도착 화면 위로 이어지는 하늘과 탑
            Pic("TallSky", _base, new Rect(0f, -TallTop, W, TallTop + 4f), "tall_sky");
            var full = new Rect(0f, 0f, W, H);
            _baseDawn = Pic("Dawn", _base, full, "base_dawn");
            _baseDay = Pic("Day", _base, full, "base_day");
            _tallTower = Pic("TallTower", _base, new Rect(0f, -TallTop, W, TallHeight), "tall_tower");
            _platform = Pic("Platform", _base, new Rect(341f, 778f, 1216f, 304f), "platform").rectTransform;
            _charactersImage = Pic("Characters", _base, new Rect(390f, 438f, 1148f, 496f), "characters");
            _characters = _charactersImage.rectTransform;
            _characters.pivot = new Vector2(0.5f, 0f);       // 발을 축으로 커진다
            Pic("CloudFront", _base, full, "base_front");
        }

        private void BuildPrompt(RectTransform root)
        {
            _prompt = FigmaRect.New("Prompt", root);
            _prompt.anchorMin = _prompt.anchorMax = _prompt.pivot = new Vector2(0.5f, 1f);
            _prompt.sizeDelta = new Vector2(W, 290f);
            _promptGroup = _prompt.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.blocksRaycasts = false;

            Pic("Window", _prompt, new Rect(677f, 65f, 768f, 216f), "prompt");
            _arrow = Pic("Arrow", _prompt, new Rect(493f, 108.5f, 152f, 120f), "arrow").rectTransform;

            var rect = FigmaRect.New("Text", _prompt);
            FigmaRect.Place(rect, new Rect(697f, 85f, 727f, 174f));
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = SettingsPanelBuilder.DefaultFont;
            text.text = "드래그해서 탑의 정상부를\n확인하세요";
            text.fontSize = 55f;
            text.color = new Color(0x52 / 255f, 0f, 0x33 / 255f, 1f);
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
        }

        private static void Center(RectTransform rect)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(W, H);
        }

        private static Zoomed Layer(Image image, Rect far, Rect near)
            => new Zoomed { Rect = image.rectTransform, Far = far, Near = near };

        // ── 재생 ───────────────────────────────────────────────

        private void Update()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, MaxFrameStep);
            _time += step;
            if (_leave < 0f) _map.verticalNormalizedPosition = 0f;      // 넘어가기 전에는 늘 지도 맨 아래
            if (_leave >= 0f) _leave += step;
            Apply(_time);
            if (_leave >= LeaveTime && !_dragging) Destroy(gameObject);
        }

        private void Apply(float t)
        {
            // 16:9보다 세로로 긴 화면은 그만큼 키워 덮는다
            float cover = Mathf.Max(1f, ((RectTransform)transform).rect.height / H);
            _cutscene.localScale = _streakLayer.localScale = Vector3.one * cover;

            bool cutscene = t < TopAt;
            if (_cutscene.gameObject.activeSelf != cutscene) _cutscene.gameObject.SetActive(cutscene);
            if (cutscene)
            {
                ApplyFar(t);
            }

            float white = t < TopAt
                ? Mathf.Max(1f - Part(t, 0f, OpenTime), Smooth(Part(t, WhiteAt, WhiteTime)))
                : 1f - Smooth(Part(t, TopAt, TopFade));
            SetAlpha(_white, white);
            ApplyStreaks(t);

            ApplyBase(t, cover);
        }

        private void ApplyFar(float t)
        {
            _far.localScale = Vector3.one * Mathf.Lerp(1.05f, 1f, UiMotion.EaseOutCubic(Part(t, 0f, ZoomAt)));

            float reveal = Smooth(Part(t, RevealAt, RevealTime));
            float zoom = Part(t, ZoomAt, ZoomTime);
            float near = UiMotion.EaseInOutCubic(zoom);
            float sharp = Smooth(Part(zoom, 0.3f, 0.4f));       // 확대 도중 가까운 화면의 밝은 탑 그림으로
            float glow = Smooth(Part(t, GlowAt, GlowTime));

            foreach (var layer in _zoomed)
                FigmaRect.Place(layer.Rect, Lerp(layer.Far, layer.Near, near));
            // 맨 앞 구름은 화면 아래로 지나쳐 간다. 흰 구름이 화면을 다 덮을 만큼 커진 뒤에 비켜야 그 아랫단이 드러나지 않는다
            float pass = Part(near, 0.4f, 0.6f);
            FigmaRect.Place(_cloudNear, Lerp(new Rect(0f, 0f, W, H), new Rect(-1920f, -900f, 5760f, 3240f), pass * pass));

            // 피그마 45% — Linear 색 공간에서는 어두운 반투명이 옅어져 60%가 같은 짙기다
            SetAlpha(_towerShadow, 0.6f * (1f - reveal));
            SetAlpha(_towerColor, reveal * (1f - Part(sharp, 0.6f, 0.4f)));
            SetAlpha(_towerBig, sharp);
            SetAlpha(_towerWhite, glow);
            SetAlpha(_skyGlow, glow);
            SetAlpha(_farBack, 0.18f * (1f - glow));
            SetAlpha(_glowBack, 0.12f * glow);
            SetAlpha(_farMid, 0.85f * (1f - glow));
            SetAlpha(_glowMid, 0.49f * glow);
            SetAlpha(_starsFar, Twinkle(t));
        }

        private void ApplyStreaks(float t)
        {
            float pan = Part(t, PanAt, PanTime);
            bool moving = pan > 0f && pan < 1f;
            if (_streakLayer.gameObject.activeSelf != moving) _streakLayer.gameObject.SetActive(moving);
            if (!moving) return;

            // 시점이 빠른 만큼 진하게 — 출발과 도착에서는 저절로 사라진다
            float slow = Mathf.Abs(2f * pan - 1f);
            float speed = (1f - slow) * (1f - slow);
            for (int i = 0; i < _streaks.Length; i++)
            {
                var box = StreakRects[i];
                float span = H + box.height;
                box.y = Mathf.Repeat(box.y + box.height - (t - PanAt) * 5200f, span) - box.height;
                FigmaRect.Place(_streaks[i].rectTransform, box);
                SetAlpha(_streaks[i], (box.width > 30f ? 0.5f : 0.4f) * speed);
            }
        }

        private void ApplyBase(float t, float cover)
        {
            float leave = Mathf.Clamp01(_leave / LeaveTime);
            bool visible = t >= TopAt && leave < 1f;
            if (_base.gameObject.activeSelf != visible) _base.gameObject.SetActive(visible);
            _promptGroup.alpha = Part(t, PromptAt, PromptTime) * (1f - Part(leave, 0f, 0.4f));
            if (!visible) return;

            // 넘어갈 때는 내려가는 만큼 키워 윗변이 드러나지 않게 한다
            float drop = MapTowerDrop * UiMotion.EaseInOutCubic(leave);
            _base.localScale = Vector3.one * (cover * (1f + drop / H));
            // 탑은 가만히 있고 시점만 내려온다: 꼭대기를 비추다가 1층 앞에 부드럽게 멈춘다
            float above = TallTop * (1f - UiMotion.EaseInOutCubic(Part(t, PanAt, PanTime)));
            _base.anchoredPosition = new Vector2(0f, -(above + drop) * cover);
            float blend = 1f - Part(t, BaseAt - 0.03f, BlendTime);
            SetAlpha(_tallTower, blend);
            _tallTower.enabled = blend > 0f;
            _baseGroup.alpha = 1f - Smooth(leave);

            _platform.anchoredPosition = new Vector2(341f + 608f, -(778f + 152f) - 330f * (1f - UiMotion.EaseOutCubic(Part(t, PlatformAt, PlatformTime))));

            float pop = Part(t, CharactersAt, CharactersTime);
            _characters.localScale = Vector3.one * Mathf.LerpUnclamped(0.55f, 1f, UiMotion.EaseOutBack(pop));
            _characters.anchoredPosition = new Vector2(390f + 574f, -(438f + 496f));
            SetAlpha(_charactersImage, Part(pop, 0f, 0.35f));

            float day = Smooth(Part(t, DayAt, DayTime));
            SetAlpha(_baseDay, day);
            _baseDawn.enabled = day < 1f;       // 사라질 때 밑그림이 비치지 않게

            float shown = UiMotion.EaseOutBack(Part(t, PromptAt, PromptTime));
            _prompt.anchoredPosition = new Vector2(0f, 60f * (1f - shown));
            _arrow.anchoredPosition = new Vector2(569f, -168.5f + 12f * Mathf.Abs(Mathf.Sin((t - PromptAt) * 3.2f)));
        }

        private void OnDestroy()
        {
            Resources.UnloadUnusedAssets();     // 큰 그림들은 런마다 한 번만 쓴다
        }

        // ── 입력 ───────────────────────────────────────────────

        private bool Ready => _time >= ReadyAt;

        /// <summary>노드 화면으로 넘어간다. 이후의 드래그는 스크롤이 받는다.</summary>
        private void Leave()
        {
            if (_leave >= 0f) return;
            _leave = 0f;
            _hitArea.raycastTarget = false;
            _onLeave?.Invoke();
        }

        /// <summary>클릭하면 연출을 건너뛴다: 탑 앞에 도착 → 안내 표시.</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (_time < BaseAt) _time = BaseAt;
            else if (!Ready) _time = ReadyAt;
        }

        public void OnInitializePotentialDrag(PointerEventData e)
        {
            if (Ready) _map.OnInitializePotentialDrag(e);
        }

        public void OnBeginDrag(PointerEventData e)
        {
            if (!Ready) return;
            _dragging = true;       // 드래그 도중에 사라지면 스크롤이 끝난 줄 모른다 — 놓을 때까지 남는다
            _map.OnBeginDrag(e);
            Leave();
        }

        public void OnDrag(PointerEventData e)
        {
            if (_dragging) _map.OnDrag(e);
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;
            _map.OnEndDrag(e);
        }

        public void OnScroll(PointerEventData e)
        {
            if (!Ready) return;
            _map.OnScroll(e);
            Leave();
        }

        // ── 계산 ───────────────────────────────────────────────

        /// <summary>start부터 duration 동안 0 → 1.</summary>
        private static float Part(float t, float start, float duration) => Mathf.Clamp01((t - start) / duration);

        private static float Smooth(float k) => k * k * (3f - 2f * k);

        private static float Twinkle(float t) => 0.8f + 0.2f * Mathf.Sin(t * 3f);

        private static Rect Lerp(Rect a, Rect b, float k) => new Rect(
            Mathf.LerpUnclamped(a.x, b.x, k), Mathf.LerpUnclamped(a.y, b.y, k),
            Mathf.LerpUnclamped(a.width, b.width, k), Mathf.LerpUnclamped(a.height, b.height, k));

        private static void SetAlpha(Image image, float alpha) => image.color = new Color(1f, 1f, 1f, alpha);
    }
}

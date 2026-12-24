using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using DiceOrbit.Core;
using DiceOrbit.Core.Run;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 노드맵 화면 (GameState.Map) — 피그마 select_Node(1069:15). 탑을 오르는 진행: 맨 아래 출발 → 꼭대기 보스.
    /// 1920x3305 한 장을 휠·드래그로 훑어본다. 새 런의 첫 화면에서는 <see cref="TowerIntroUI"/>가 먼저 재생된다.
    /// RunManager의 MapGraph를 그리고, 선택 가능 노드 클릭 → GameFlowManager.OnNodeSelected.
    ///
    /// 씬에서는 캔버스만 쓰고 나머지는 처음 열 때 코드가 조립한다 (좌표는 피그마 px).
    /// 스프라이트는 Resources/UI/NodeMap (Tools/make_tower_intro_sprites.mjs).
    /// </summary>
    public class NodeMapUI : MonoBehaviour
    {
        public static NodeMapUI Instance { get; private set; }

        [Header("슬롯 (씬에서 배치 후 배선)")]
        [SerializeField] private GameObject rootCanvas;
        [Header("예전 두루마리 화면 — 새 지도가 대신하므로 꺼 둔다 (에디터 메뉴 Rebuild Node Map … 이 참조)")]
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private Image backgroundImage;

        [Header("조작")]
        [Tooltip("휠 한 칸에 움직이는 정도")]
        [SerializeField] private float wheelSensitivity = 60f;

        private const string SpriteRoot = "UI/NodeMap/";
        private const float MapWidth = 1920f, MapHeight = 3305f;
        private const float CenterX = 983f;

        // 디자인의 7줄 (아래 출발 → 위 보스). 층수가 다르면 이 사이를 고르게 나눈다
        private static readonly float[] DesignRows = { 2763.5f, 2416.5f, 2069.5f, 1702.5f, 1352.5f, 1014.5f, 582.5f };
        private const float DesignRowGap = 338f;        // 가장 좁은 줄 간격 — 이보다 좁아지면 노드를 줄인다
        private const float MaxRowWidth = 1180f;        // 한 줄이 차지하는 최대 폭
        private const float NodeWidth = 250f;

        private const float EdgeInset = 125f, BossEdgeInset = 155f;     // 노드 중심에서 점이 시작하는 높이
        private const float DotSize = 16f, DotStep = 40f;       // 길을 잇는 동그란 점의 지름과 간격

        private static readonly Color EdgeColor = Color.white;
        private static readonly Color PathColor = new Color(1f, 0.85f, 0.35f);      // 지나온 길 · 지금 갈 수 있는 길

        private ScrollRect _scroll;         // 처음 열 때 조립
        private RectTransform _nodes;
        private TowerIntroUI _intro;
        private Sprite _dot;

        private static bool _introRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public static void EnsureInstance()
        {
            if (Instance != null) return;
            Instance = FindFirstObjectByType<NodeMapUI>(FindObjectsInactive.Include);
            if (Instance == null)
                Debug.LogError("[NodeMapUI] 씬에 NodeMapUI가 없습니다 — 씬 배치 전용입니다 (런타임 생성 없음).");
        }

        // ── 공개 API ──────────────────────────────────────────

        /// <summary>다음에 지도를 열 때 탑 도입 연출을 먼저 재생한다 (새 런 시작).</summary>
        public static void RequestIntro() => _introRequested = true;

        public void Show()
        {
            if (rootCanvas == null)
            {
                Debug.LogError("[NodeMapUI] rootCanvas 미배선 — 씬에서 슬롯을 연결하세요 (런타임 생성 없음).");
                return;
            }
            rootCanvas.SetActive(true);
            BattleInfoPanelUI.SetVisible(false);
            EnsureBuilt();
            Rebuild();

            bool playIntro = _introRequested;
            _introRequested = false;
            if (playIntro)
            {
                _scroll.verticalNormalizedPosition = 0f;
                RunHudUI.SetSuppressed(true);
                _intro = TowerIntroUI.Play((RectTransform)rootCanvas.transform, _scroll, () => RunHudUI.SetSuppressed(false));
            }
        }

        public void Hide()
        {
            if (_intro != null) Destroy(_intro.gameObject);
            _intro = null;
            RunHudUI.SetSuppressed(false);

            if (rootCanvas != null) rootCanvas.SetActive(false);
            BattleInfoPanelUI.SetVisible(true);
        }

        /// <summary>맵 그래프를 다시 그린다 (노드 상태 변화 시 호출).</summary>
        public void Rebuild()
        {
            if (_nodes == null) return;

            for (int i = _nodes.childCount - 1; i >= 0; i--)
                Destroy(_nodes.GetChild(i).gameObject);

            var run = RunManager.Instance;
            if (run == null || !run.RunActive)
            {
                Debug.LogWarning("[NodeMapUI] RunManager가 없거나 런이 시작되지 않았습니다.");
                return;
            }

            var map = run.Map;
            var positions = Layout(map, out float nodeScale);

            var selectableIds = new HashSet<int>();
            foreach (var s in run.GetSelectableNodes()) selectableIds.Add(s.Id);
            int currentId = run.CurrentNode?.Id ?? -1;

            // 간선 (노드 아래 레이어)
            foreach (var node in map.Nodes)
            {
                foreach (int nextId in node.Next)
                {
                    var next = map.Get(nextId);
                    if (next == null) continue;
                    bool open = node.Id == currentId && selectableIds.Contains(nextId);
                    bool traveled = node.Visited && next.Visited;
                    float topInset = (next.Type == MapNodeType.Boss ? BossEdgeInset : EdgeInset) * nodeScale;
                    CreateEdge(positions[node.Id], positions[nextId], EdgeInset * nodeScale, topInset, open || traveled ? PathColor : EdgeColor);
                }
            }

            foreach (var node in map.Nodes)
                CreateNode(node, positions[node.Id], nodeScale, selectableIds.Contains(node.Id), node.Id == currentId);

            // 현재 위치로 자동 스크롤 (출발 전이면 맨 아래)
            int currentFloor = run.CurrentNode?.Floor ?? 0;
            ScrollTo(RowY(currentFloor, map.FloorCount));
        }

        // ── 배치 ──────────────────────────────────────────────

        /// <summary>노드 중심 자리(지도 왼쪽 위 기준, y는 아래로)와, 겹치지 않게 줄인 노드 배율.</summary>
        private static Dictionary<int, Vector2> Layout(MapGraph map, out float nodeScale)
        {
            var positions = new Dictionary<int, Vector2>();
            nodeScale = 1f;
            for (int f = 0; f < map.FloorCount; f++)
            {
                var row = map.GetFloor(f);
                float y = RowY(f, map.FloorCount);
                float step = LaneStep(row.Count);
                for (int i = 0; i < row.Count; i++)
                    positions[row[i].Id] = new Vector2(CenterX + (i - (row.Count - 1) * 0.5f) * step, y);

                if (row.Count > 1) nodeScale = Mathf.Min(nodeScale, step / (NodeWidth * 1.05f));
                if (f > 0) nodeScale = Mathf.Min(nodeScale, (RowY(f - 1, map.FloorCount) - y) / DesignRowGap);
            }
            return positions;
        }

        private static float LaneStep(int count)
            => count <= 2 ? 300f : count == 3 ? 325f : MaxRowWidth / count;

        private static float RowY(int floor, int floorCount)
        {
            float at = floorCount > 1 ? (float)floor / (floorCount - 1) * (DesignRows.Length - 1) : 0f;
            int below = Mathf.Clamp(Mathf.FloorToInt(at), 0, DesignRows.Length - 2);
            return Mathf.Lerp(DesignRows[below], DesignRows[below + 1], at - below);
        }

        /// <summary>그 높이가 화면 가운데보다 조금 아래에 오게 — 앞으로 오를 길이 더 보인다.</summary>
        private void ScrollTo(float y)
        {
            Canvas.ForceUpdateCanvases();
            float viewHeight = _scroll.viewport.rect.height;
            float range = MapHeight - viewHeight;
            _scroll.StopMovement();
            _scroll.verticalNormalizedPosition = range > 0f ? 1f - Mathf.Clamp01((y - viewHeight * 0.62f) / range) : 1f;
        }

        // ── 조립 ──────────────────────────────────────────────

        private void EnsureBuilt()
        {
            if (_scroll != null) return;

            var canvasRoot = (RectTransform)rootCanvas.transform;
            foreach (Transform old in canvasRoot) old.gameObject.SetActive(false);      // 예전 두루마리 화면

            var view = FigmaRect.New("TowerMap", canvasRoot);
            FigmaRect.Stretch(view);
            view.gameObject.AddComponent<RectMask2D>();

            var content = FigmaRect.New("Content", view);
            content.anchorMin = content.anchorMax = content.pivot = new Vector2(0.5f, 1f);
            content.sizeDelta = new Vector2(MapWidth, MapHeight);

            var background = FigmaRect.Picture("Background", content, new Rect(0f, 0f, MapWidth, MapHeight), FigmaRect.Load(SpriteRoot + "background"));
            background.raycastTarget = true;        // 빈 곳을 잡고 끌 수 있게

            _nodes = FigmaRect.New("Nodes", content);
            FigmaRect.Stretch(_nodes);

            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = view;
            _scroll.content = content;
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = wheelSensitivity;

            _dot = FigmaRect.Load(SpriteRoot + "dot");
        }

        private void CreateEdge(Vector2 from, Vector2 to, float fromInset, float toInset, Color color)
        {
            // 길은 두 줄 사이 빈 곳에만 있고, 가로로는 중심선의 가운데 절반을 지난다
            var start = new Vector2(Mathf.Lerp(from.x, to.x, 0.25f), from.y - fromInset);
            var end = new Vector2(Mathf.Lerp(from.x, to.x, 0.75f), to.y + toInset);
            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length < DotSize) return;

            int count = Mathf.FloorToInt((length - DotSize) / DotStep) + 1;
            float first = (length - (count - 1) * DotStep) * 0.5f;
            for (int i = 0; i < count; i++)
            {
                Vector2 at = start + delta * ((first + i * DotStep) / length);
                FigmaRect.Picture("Dot", _nodes, Around(at, DotSize, DotSize), _dot).color = color;
            }
        }

        private void CreateNode(MapNode node, Vector2 at, float scale, bool isSelectable, bool isCurrent)
        {
            var (sprite, size) = NodeArt(node.Type);
            var image = FigmaRect.Picture($"Node_{node.Id}", _nodes, Around(at, size.x * scale, size.y * scale), FigmaRect.Load(SpriteRoot + sprite));

            // 상태는 밝기로: 갈 수 있는 노드 = 원색, 현재 위치 = 어둡게, 지나온/잠긴 노드 = 그 사이
            image.color = isSelectable ? Color.white
                        : isCurrent ? new Color(0.42f, 0.42f, 0.48f)
                        : node.Visited ? new Color(0.50f, 0.50f, 0.55f, 0.85f)
                        : new Color(0.65f, 0.65f, 0.70f);

            // 클릭은 갈 수 있는 노드만 — 나머지는 버튼이 없고, 눌러도 지도 끌기로 넘어간다
            if (!isSelectable) return;

            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = ColorBlock.defaultColorBlock;
            colors.normalColor = colors.highlightedColor = colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;

            image.gameObject.AddComponent<NodeHoverPop>();
            int id = node.Id;
            button.onClick.AddListener(() => GameFlowManager.Instance?.OnNodeSelected(id));
        }

        private static Rect Around(Vector2 center, float width, float height)
            => new Rect(center.x - width * 0.5f, center.y - height * 0.5f, width, height);

        /// <summary>종류별 그림과 디자인 크기. 엘리트는 전용 그림이 없어 전투와 같은 그림을 쓴다 (예전 지도도 같았다).</summary>
        private static (string sprite, Vector2 size) NodeArt(MapNodeType type)
        {
            switch (type)
            {
                case MapNodeType.Shop:  return ("node_shop", new Vector2(245f, 221f));
                case MapNodeType.Rest:  return ("node_rest", new Vector2(182f, 237f));
                case MapNodeType.Event: return ("node_event", new Vector2(193f, 220f));
                case MapNodeType.Boss:  return ("node_boss", new Vector2(309f, 259f));
                default:                return ("node_battle", new Vector2(NodeWidth, 211f));
            }
        }

        /// <summary>마우스 오버 시 노드가 살짝 커지는 팝 효과 (선택 가능 노드에만 부착).</summary>
        private class NodeHoverPop : MonoBehaviour,
            UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
        {
            private Vector3 _target = Vector3.one;

            public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => _target = Vector3.one * 1.12f;
            public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => _target = Vector3.one;

            private void Update()
                => transform.localScale = Vector3.Lerp(transform.localScale, _target, Time.unscaledDeltaTime * 14f);
        }
    }
}

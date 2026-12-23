using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace DiceOrbit.UI
{
    /// <summary>
    /// 캐릭터 선택 UI (유리병 3개 → 선택 시 detail 화면).
    /// 상세 화면은 <see cref="CharacterDetailPanel"/>이 조립한다.
    /// 선택 화면의 배경·제목·말풍선·병 모양은 처음 열 때 <see cref="CharacterSelectStage"/>가 코드로 조립한다 (피그마 character_select_screen).
    /// </summary>
    public class CharacterSelectionUI : MonoBehaviour
    {
        [Header("Character Presets")]
        [SerializeField] private List<Core.CharacterPreset> allCharacters = new List<Core.CharacterPreset>();

        /// <summary>전체 캐릭터 풀 (상점 교체 후보 등 외부 조회용 — ShopUI).</summary>
        public IReadOnlyList<Core.CharacterPreset> AllCharacters => allCharacters;

        /// <summary>튜토리얼 step 13 — 아직 골라야 할 캐릭터 수 (0이면 선택 완료).</summary>
        public int RemainingToSelect => Mathf.Max(0, sessionTargetCount - selectedCount);
        /// <summary>튜토리얼 step 13 하이라이트 대상 — 카드 컨테이너.</summary>
        public RectTransform CardContainerRect => cardContainer as RectTransform;

        [Header("Card UI References")]
        [SerializeField] private Transform cardContainer;
        [SerializeField] private GameObject characterCardPrefab;
        [SerializeField] private Canvas selectionCanvas;
        [Tooltip("예전 상단 제목 칩 글자 — 새 화면에서는 칩째 숨긴다 (제목·말풍선은 CharacterSelectStage가 만든다)")]
        [SerializeField] private TextMeshProUGUI titleText;

        [Header("Detail UI References")]
        [Tooltip("예전 상세 화면 묶음 — 새 상세 화면(CharacterDetailPanel)이 대신하므로 꺼 둔다")]
        [SerializeField] private GameObject detailRoot;

        [Header("Spawner")]
        [SerializeField] private Core.CharacterSpawner characterSpawner;

        [Header("Settings")]
        [SerializeField] private int numberOfChoices = 3;
        [Tooltip("시작 시 고를 캐릭터 수 (이 횟수만큼 선택을 반복)")]
        [SerializeField] private int charactersToSelect = 2;
        [Tooltip("상세 Panel이 일자에서 위아래로 펼쳐지는 시간(초)")]
        [SerializeField] private float panelUnfoldDuration = 0.3f;

        private List<Core.CharacterPreset> currentChoices = new List<Core.CharacterPreset>();
        private List<CharacterCard> currentCards = new List<CharacterCard>();
        private CharacterCard activeDetailCard;
        private Core.CharacterPreset activeDetailPreset;
        private bool isTransitioning;
        private Coroutine activeTransitionRoutine;
        private Coroutine _unfoldCo;
        private CharacterSelectStage.Refs _stage;   // 처음 선택지를 만들 때 조립
        private CharacterDetailPanel _detail;

        private int selectedCount;
        private int sessionTargetCount = 1;
        private readonly List<Core.CharacterPreset> pickedPresets = new List<Core.CharacterPreset>();

        private void Start()
        {
            if (selectionCanvas == null)
            {
                selectionCanvas = GetComponentInParent<Canvas>();
            }

            if (detailRoot != null) detailRoot.SetActive(false);
            if (titleText == null)
                Debug.LogError("[CharacterSelectionUI] titleText 슬롯이 비어 있습니다 — 씬 RecuritUI/TitleChip/Title을 배선하세요.", this);

            HideDetail();
            ResetSelectionSession();
            GenerateRandomChoices();
        }

        private void ResetSelectionSession()
        {
            selectedCount = 0;
            pickedPresets.Clear();

            // 파티가 비어있으면 첫 시작 → charactersToSelect명 선택,
            // 이미 파티원이 있으면 (웨이브 후 영입 등) → 1명만 선택.
            int partySize = Core.PartyManager.Instance != null ? Core.PartyManager.Instance.PartySize : 0;
            sessionTargetCount = (partySize == 0) ? Mathf.Max(1, charactersToSelect) : 1;
        }

        public void Show()
        {
            if (selectionCanvas != null)
            {
                selectionCanvas.gameObject.SetActive(true);
            }
            else
            {
                gameObject.SetActive(true);
            }

            DiceUI.Instance?.SetPanelVisible(false);
            BattleInfoPanelUI.SetVisible(false);   // 캐릭터 선택/모집 동안 정보 패널 숨김
            HideDetail();
            ResetSelectionSession();
            GenerateRandomChoices();
        }

        public void Hide()
        {
            if (selectionCanvas != null)
            {
                selectionCanvas.gameObject.SetActive(false);
            }
            else
            {
                gameObject.SetActive(false);
            }

            DiceUI.Instance?.SetPanelVisible(true);
            BattleInfoPanelUI.SetVisible(true);    // 전투 복귀 시 정보 패널 복원
        }

        /// <summary>선택 화면(배경·제목·말풍선)을 한 번만 조립하고, 병 영역을 피그마 자리에 맞춘다.</summary>
        private void EnsureStage()
        {
            if (_stage != null) return;

            var bottleArea = (RectTransform)cardContainer;
            var canvasRoot = (RectTransform)bottleArea.parent;

            // 병 자리는 코드로 정한다 — 씬의 가로 정렬은 끈다
            var layout = bottleArea.GetComponent<LayoutGroup>();
            if (layout != null) layout.enabled = false;
            CharacterSelectStage.PlaceBottleArea(bottleArea);

            _stage = CharacterSelectStage.Build(canvasRoot, bottleArea);
            _detail = CharacterDetailPanel.Build(canvasRoot);      // 맨 위
            _detail.Close.onClick.AddListener(OnCancelClicked);
            _detail.Select.onClick.AddListener(OnConfirmClicked);

            // 예전 배경·제목 칩은 새 배경에 가려진다 — 그리지 않게 끈다
            if (titleText != null && titleText.transform.parent != canvasRoot) titleText.transform.parent.gameObject.SetActive(false);
            var oldBackground = canvasRoot.Find("BackGround");
            if (oldBackground != null && oldBackground.TryGetComponent<Image>(out var oldImage)) oldImage.enabled = false;
        }

        /// <summary>말풍선 — 앞으로 몇 마리를 더 골라야 하는지.</summary>
        private void UpdateTitle()
        {
            if (_stage?.TalkLine1 == null) return;
            _stage.TalkLine1.text = CharacterSelectStage.TalkLine(RemainingToSelect);
        }

        private void GenerateRandomChoices()
        {
            EnsureStage();
            UpdateTitle();

            foreach (Transform child in cardContainer)
            {
                Destroy(child.gameObject);
            }

            currentChoices.Clear();
            currentCards.Clear();
            activeDetailCard = null;
            activeDetailPreset = null;
            isTransitioning = false;

            // 이미 고른 캐릭터는 다음 선택지에서 제외
            var pool = allCharacters.Where(c => c != null && !pickedPresets.Contains(c)).ToList();
            if (pool.Count >= numberOfChoices)
            {
                currentChoices = pool.OrderBy(x => Random.value).Take(numberOfChoices).ToList();
            }
            else
            {
                currentChoices = pool;
            }

            var looks = CharacterSelectStage.ResolveLooks(currentChoices.Select(c => c.CharacterName).ToList());
            var spawnedCards = new List<CharacterCard>();
            for (int i = 0; i < currentChoices.Count; i++)
            {
                var card = CreateCharacterCard(currentChoices[i], looks[i], CharacterSelectStage.BottlePosition(i, currentChoices.Count));
                if (card != null)
                {
                    spawnedCards.Add(card);
                    currentCards.Add(card);
                }
            }

            if (spawnedCards.Count > 0)
            {
                StartCoroutine(PlayCharacterCardIntro(spawnedCards));
            }
        }

        private CharacterCard CreateCharacterCard(Core.CharacterPreset character, CharacterSelectStage.BottleLook look, Vector2 position)
        {
            if (characterCardPrefab == null)
            {
                Debug.LogError("Character Card Prefab not assigned!");
                return null;
            }

            var cardObj = Instantiate(characterCardPrefab, cardContainer);
            var card = cardObj.GetComponent<CharacterCard>();

            if (card != null)
            {
                card.Setup(character, OnCharacterSelectedRequested);
                card.ApplyBottleLook(look);

                var cardRect = (RectTransform)card.transform;
                cardRect.anchorMin = cardRect.anchorMax = cardRect.pivot = new Vector2(0.5f, 0.5f);
                cardRect.anchoredPosition = position;
            }

            return card;
        }

        private IEnumerator PlayCharacterCardIntro(List<CharacterCard> cards)
        {
            yield return null;

            const float staggerDelay = 0.08f;

            for (int i = 0; i < cards.Count; i++)
            {
                var card = cards[i];
                if (card == null) continue;

                card.CaptureIntroTargetPosition();
                card.PlayIntro(i * staggerDelay);
            }
        }

        private void OnCharacterSelectedRequested(CharacterCard selectedCard, Core.CharacterPreset character)
        {
            if (isTransitioning) return;
            if (selectedCard == null || character == null) return;

            if (activeTransitionRoutine != null) StopCoroutine(activeTransitionRoutine);
            activeTransitionRoutine = StartCoroutine(EnterDetailRoutine(selectedCard, character));
        }

        private IEnumerator EnterDetailRoutine(CharacterCard selectedCard, Core.CharacterPreset character)
        {
            isTransitioning = true;
            activeDetailCard = selectedCard;
            activeDetailPreset = character;

            foreach (var card in currentCards)
            {
                if (card == null) continue;
                card.SetSelectionLocked(true);
                if (card != selectedCard)
                {
                    card.SetDimmed(true);
                }
            }

            yield return StartCoroutine(selectedCard.PlayDetailEntryRoutine());

            ShowDetail(character);
            isTransitioning = false;
            activeTransitionRoutine = null;
        }

        private void ShowDetail(Core.CharacterPreset character)
        {
            _detail.Show(character);
            _detail.Close.interactable = true;
            _detail.Select.interactable = true;

            // 정보 창을 가로선(일자)에서 위아래로 펼치는 연출 (center pivot → 위아래 양방향).
            var window = _detail.Window;
            window.localScale = new Vector3(1f, 0f, 1f);
            if (_unfoldCo != null) StopCoroutine(_unfoldCo);
            _unfoldCo = StartCoroutine(UnfoldPanel(window, Vector3.one, panelUnfoldDuration));
        }

        /// <summary>패널을 세로 스케일 0 → full 로 펼침 (EaseOutBack 살짝 튕김).</summary>
        private IEnumerator UnfoldPanel(RectTransform panel, Vector3 full, float duration)
        {
            if (panel == null) yield break;
            if (duration <= 0f) { panel.localScale = full; _unfoldCo = null; yield break; }
            float e = 0f;
            while (e < duration)
            {
                e += Time.unscaledDeltaTime;
                float k = EaseOutBack(Mathf.Clamp01(e / duration));
                panel.localScale = new Vector3(full.x, k * full.y, full.z);
                yield return null;
            }
            panel.localScale = full;
            _unfoldCo = null;
        }

        private static float EaseOutBack(float x)
        {
            const float c1 = 1.70158f, c3 = 1.70158f + 1f;
            return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
        }

        private void HideDetail()
        {
            _detail?.SetVisible(false);
        }

        private void OnCancelClicked()
        {
            if (isTransitioning) return;
            if (activeDetailCard == null) return;

            if (activeTransitionRoutine != null) StopCoroutine(activeTransitionRoutine);
            activeTransitionRoutine = StartCoroutine(CancelDetailRoutine());
        }

        private IEnumerator CancelDetailRoutine()
        {
            isTransitioning = true;
            HideDetail();

            var returningCard = activeDetailCard;
            activeDetailCard = null;
            activeDetailPreset = null;

            yield return StartCoroutine(returningCard.PlayDetailReturnRoutine());

            foreach (var card in currentCards)
            {
                if (card == null) continue;
                card.SetDimmed(false);
                card.SetSelectionLocked(false);
            }

            isTransitioning = false;
            activeTransitionRoutine = null;
        }

        private void OnConfirmClicked()
        {
            if (isTransitioning) return;
            if (activeDetailCard == null || activeDetailPreset == null) return;

            if (activeTransitionRoutine != null) StopCoroutine(activeTransitionRoutine);
            activeTransitionRoutine = StartCoroutine(ConfirmDetailRoutine());
        }

        private IEnumerator ConfirmDetailRoutine()
        {
            isTransitioning = true;

            _detail.Close.interactable = false;
            _detail.Select.interactable = false;

            var preset = activeDetailPreset;
            var card = activeDetailCard;

            HideDetail();

            yield return StartCoroutine(card.PlayConfirmFallRoutine());

            FinalizeSelection(preset);
        }

        private void FinalizeSelection(Core.CharacterPreset preset)
        {
            // 전체 타일을 최대 파티 인원으로 균등 분할해 배치 (현재 파티 인원 = 슬롯 인덱스)
            int slotIndex = Core.PartyManager.Instance != null ? Core.PartyManager.Instance.PartySize : selectedCount;
            int slotCount = Core.PartyManager.Instance != null ? Core.PartyManager.Instance.MaxPartySize : 4;
            characterSpawner?.Spawn(preset, slotIndex, slotCount);

            pickedPresets.Add(preset);
            selectedCount++;

            // 아직 더 골라야 하면 선택지를 새로 생성하고 선택 화면 유지
            if (selectedCount < sessionTargetCount)
            {
                HideDetail();
                GenerateRandomChoices();
                return;
            }

            // 모두 선택 완료 → 화면 닫고 진행
            if (selectionCanvas != null)
                selectionCanvas.gameObject.SetActive(false);
            else
                transform.parent.gameObject.SetActive(false);

            DiceUI.Instance?.SetPanelVisible(true);
            // 첫 영입이면 Combat으로, 웨이브 클리어 후 영입이면 Reward로 라우팅.
            Core.GameFlowManager.Instance?.OnRecruitComplete();
        }
    }
}

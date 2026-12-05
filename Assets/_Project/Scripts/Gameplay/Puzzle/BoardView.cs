using System;
using System.Collections;
using System.Collections.Generic;
using ProjectP.Core; // 보드에 즉시 적용할 저장된 연출 옵션
using ProjectP.Data;
using UnityEngine;
using UnityEngine.UI;

namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// Board를 화면에 그린다. 보드를 읽기만 하고 수정하지 않는다.
    /// 칸 배치는 BoardLayout을 따른다 (보드 중심 = 0, 행 0 = 맨 아래).
    ///
    /// 연출:
    /// - 연결 선택 강조 (ConnectionView가 호출)
    /// - 사용한 보석 제거 → 남은 보석 낙하 → 새 보석이 위에서 떨어짐 (PuzzleManager가 호출)
    /// - 턴을 쓴 뒤 다음 턴 대기 상태면 보드를 어둡게
    /// - 강화 보석 구분용 금빛 결정 테두리와 은은한 번짐, 생성 시 튀어 오르는 연출
    /// 칸 오브젝트는 제자리에 두고 내용만 바꾼 뒤, 떨어져 온 거리만큼 위에서 출발시켜 낙하를 표현한다.
    /// 보드 밖에서 출발하는 새 보석은 보드 영역 마스크(RectMask2D)로 가린다.
    /// </summary>
    public class BoardView : MonoBehaviour
    {
        private const float SelectedScale = 1.08f;
        private const float PopDuration = 0.18f;
        private const float FallBaseDuration = 0.1f;
        private const float FallPerRowDuration = 0.05f;
        private const float LandDuration = 0.08f;
        private const float LockedAlpha = 0.55f;
        private const float BirthDuration = 0.32f;
        private const float PulseSpeed = 3f;

        [SerializeField] private RectTransform cellRoot;
        [SerializeField] private Sprite tileSprite;
        [SerializeField] private Sprite outlineSprite;
        [SerializeField] private Sprite shadowSprite;
        [Tooltip("특수 보석 뒤에 깔리는 번짐. 기획서 5.6")]
        [SerializeField] private Sprite glowSprite;
        [SerializeField] private Sprite enhancedGemSprite; // 강화 보석 전용 금빛 결정 테두리
        [SerializeField] private Color specialColor = new Color32(242, 193, 78, 255);
        [SerializeField] private float cellSize = 92f;
        [SerializeField] private float spacing = 4f;
        [SerializeField, Range(0.3f, 0.9f)] private float iconScale = 0.58f;

        private readonly List<CellView> cells = new List<CellView>();
        private readonly HashSet<int> selected = new HashSet<int>();
        private CanvasGroup group;

        /// <summary>현재 보드의 배치 계산. 첫 Render 전에는 null.</summary>
        public BoardLayout Layout { get; private set; }

        // Unity 오브젝트에는 ?? 연산자를 쓰지 않는다(Unity의 null 판정을 거치지 않음).
        private CanvasGroup Group
        {
            get
            {
                if (group == null) group = GetComponent<CanvasGroup>();
                if (group == null) group = gameObject.AddComponent<CanvasGroup>();
                return group;
            }
        }

        public void Render(Board board, Func<GemType, GemData> gemLookup)
        {
            StopAllCoroutines();
            if (Layout == null || Layout.Rows != board.Rows || Layout.Columns != board.Columns) Rebuild(board.Rows, board.Columns);

            ShowAll(board, gemLookup);
            SetSelection(Array.Empty<BoardPosition>());
        }

        private void ShowAll(Board board, Func<GemType, GemData> gemLookup)
        {
            for (var i = 0; i < cells.Count; i++)
            {
                var position = board.FromIndex(i);
                cells[i].ResetMotion();
                cells[i].Show(gemLookup(board[position]), board.IsSpecial(position));
            }
            RefreshGemLocks(board); // 보석 이동과 재생성 후 잠금 표시 갱신
        }

        public void RefreshGemLocks(Board board) // 현재 보석 잠금만 갱신
        { // 잠금 표시 갱신 시작
            for (var i = 0; i < cells.Count; i++) cells[i].SetGemLocked(board.IsLocked(board.FromIndex(i))); // 각 보석의 잠금 여부 표시
        } // 잠금 표시 갱신 끝

        // 특수 보석 번짐이 천천히 밝아졌다 어두워진다.
        private void Update()
        {
            var pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * PulseSpeed);
            foreach (var cell in cells) cell.Pulse(pulse);
        }

        /// <summary>칸 중심 위치 (cellRoot 기준 로컬 좌표).</summary>
        public Vector2 GetCellCenter(BoardPosition position)
        {
            var (x, y) = Layout.CellCenter(position);
            return new Vector2(x, y);
        }

        internal Vector3 WorldCellCenter(BoardPosition position) => cellRoot.TransformPoint(GetCellCenter(position)); // 보석 시범이 따라갈 실제 화면 중심

        /// <summary>경로에 든 칸만 강조한다. 나머지는 원래대로 돌린다.</summary>
        public void SetSelection(IReadOnlyList<BoardPosition> positions)
        {
            if (Layout == null) return;

            selected.Clear();
            foreach (var position in positions) selected.Add(ToIndex(position));
            for (var i = 0; i < cells.Count; i++) cells[i].SetSelected(selected.Contains(i));
        }

        /// <summary>다음 턴 대기 중이면 보드를 어둡게 해 지금은 조작할 수 없음을 보여준다.</summary>
        public void SetLocked(bool locked) => Group.alpha = locked ? LockedAlpha : 1f;

        /// <summary>
        /// 사용한 보석을 터뜨리고, 바뀐 보드(board)대로 보석을 떨어뜨린다. 끝나면 onComplete를 부른다.
        /// board는 BoardGravity.Collapse가 이미 바꿔 놓은 상태여야 한다.
        /// createdSpecial: 이번에 생긴 특수 보석의 도착 칸. 착지 뒤 한 번 튀어 오른다.
        /// </summary>
        public void PlayResolve(IReadOnlyList<BoardPosition> removed, IReadOnlyList<GemDrop> drops, Board board,
            Func<GemType, GemData> gemLookup, BoardPosition? createdSpecial, Action onComplete)
        {
            if (GameServices.Save?.Settings.reduceMotion == true) // 제거 섬광과 낙하 애니메이션을 줄인 상태
            { // 줄인 연출의 즉시 보드 변경 시작
                ShowAll(board, gemLookup); // 최종 보드와 새 강화 보석을 즉시 표시
                onComplete(); // 정상 전투와 같은 보충 완료 알림
                return; // 움직임을 줄인 옵션에서 애니메이션 생략
            } // 줄인 연출의 즉시 보드 변경 끝
            StartCoroutine(ResolveRoutine(removed, drops, board, gemLookup, createdSpecial, onComplete));
        }

        private IEnumerator ResolveRoutine(IReadOnlyList<BoardPosition> removed, IReadOnlyList<GemDrop> drops, Board board,
            Func<GemType, GemData> gemLookup, BoardPosition? createdSpecial, Action onComplete)
        {
            // 1) 사용한 보석: 하얗게 번쩍이며 부풀었다가 사라진다.
            var popped = new List<CellView>();
            foreach (var position in removed) popped.Add(cells[ToIndex(position)]);

            for (var time = 0f; time < PopDuration; time += Time.unscaledDeltaTime)
            {
                var t = time / PopDuration;
                var scale = t < 0.35f ? Mathf.Lerp(1f, 1.2f, t / 0.35f) : Mathf.Lerp(1.2f, 0f, (t - 0.35f) / 0.65f);
                foreach (var cell in popped) cell.SetPop(scale, 0.85f * (1f - t));
                yield return null;
            }

            // 2) 바뀐 보드 내용을 칸에 채우고, 움직인 칸은 출발 위치에서 떨어뜨린다.
            ShowAll(board, gemLookup);

            var falling = new List<(CellView cell, float height, float duration)>();
            var longest = 0f;
            foreach (var drop in drops)
            {
                var duration = FallBaseDuration + FallPerRowDuration * drop.Distance;
                falling.Add((cells[ToIndex(drop.To)], drop.Distance * Layout.Pitch, duration));
                longest = Mathf.Max(longest, duration);
            }

            for (var time = 0f; time < longest + LandDuration; time += Time.unscaledDeltaTime)
            {
                foreach (var (cell, height, duration) in falling)
                {
                    if (time < duration)
                    {
                        var t = time / duration;
                        cell.SetFall(height * (1f - t * t), 1f); // 점점 빨라지는 낙하(ease-in)
                    }
                    else
                    {
                        var land = Mathf.Clamp01((time - duration) / LandDuration);
                        cell.SetFall(0f, 1f - 0.12f * Mathf.Sin(land * Mathf.PI)); // 착지 때 살짝 눌림
                    }
                }

                yield return null;
            }

            foreach (var cell in cells) cell.ResetMotion();

            // 3) 새 특수 보석: 하얗게 번쩍이며 한 번 튀어 오른다.
            if (createdSpecial.HasValue)
            {
                var born = cells[ToIndex(createdSpecial.Value)];
                born.Root.transform.SetAsLastSibling();
                for (var time = 0f; time < BirthDuration; time += Time.unscaledDeltaTime)
                {
                    var t = time / BirthDuration;
                    born.SetPop(1f + 0.3f * Mathf.Sin(t * Mathf.PI), 0.9f * (1f - t));
                    yield return null;
                }

                born.ResetMotion();
            }

            onComplete?.Invoke();
        }

        private int ToIndex(BoardPosition position) => position.Row * Layout.Columns + position.Column;

        private void Rebuild(int rows, int columns)
        {
            foreach (var cell in cells) Destroy(cell.Root);
            cells.Clear();

            Layout = new BoardLayout(rows, columns, cellSize, spacing);
            cellRoot.sizeDelta = new Vector2(Layout.Width, Layout.Height);

            // Board 칸 번호 순서(행 0부터, 각 행은 열 0부터)와 같은 순서로 만든다.
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < columns; column++)
                {
                    var position = new BoardPosition(row, column);
                    cells.Add(CreateCell($"Cell {row},{column}", GetCellCenter(position)));
                }
            }
        }

        private CellView CreateCell(string cellName, Vector2 home)
        {
            var root = new GameObject(cellName, typeof(RectTransform));
            var rect = (RectTransform)root.transform;
            rect.SetParent(cellRoot, false);
            rect.sizeDelta = new Vector2(cellSize, cellSize);
            rect.anchoredPosition = home;

            var shadow = CreateImage("Shadow", rect, shadowSprite, new Color(0f, 0f, 0f, 0.45f));
            shadow.type = Image.Type.Sliced;
            Stretch(shadow.rectTransform, cellSize * 0.17f);
            shadow.rectTransform.anchoredPosition = new Vector2(0f, -4f);

            // 강화 보석의 타일 뒤 번짐과 앞쪽 결정 테두리
            var glow = CreateImage("SpecialGlow", rect, glowSprite, specialColor);
            Stretch(glow.rectTransform, cellSize * 0.18f); // 칸 간격이 좁아 이웃 칸에 덜 가리도록 조금만 넘친다
            glow.enabled = false;

            var tile = CreateImage("Tile", rect, tileSprite, Color.white);
            Stretch(tile.rectTransform, 0f);

            var icon = CreateImage("Icon", rect, null, Color.white);
            icon.preserveAspect = true;
            icon.rectTransform.sizeDelta = new Vector2(cellSize * iconScale, cellSize * iconScale);

            var hasEnhancedArtwork = enhancedGemSprite != null; // 전용 테두리 이미지의 연결 여부
            var ringArtwork = hasEnhancedArtwork ? enhancedGemSprite : outlineSprite; // 강화 보석 전용 또는 기본 테두리
            var ringColor = hasEnhancedArtwork ? Color.white : specialColor; // 전용 이미지의 금색 보존
            var ring = CreateImage("SpecialRing", rect, ringArtwork, ringColor); // 보석 문양 위의 투명 테두리
            Stretch(ring.rectTransform, hasEnhancedArtwork ? 0f : -2f); // 칸 안에 맞춘 테두리 크기
            ring.enabled = false;

            var flash = CreateImage("Flash", rect, tileSprite, new Color(1f, 1f, 1f, 0f));
            Stretch(flash.rectTransform, 0f);

            var outline = CreateImage("Outline", rect, outlineSprite, Color.white);
            Stretch(outline.rectTransform, 3f);
            outline.enabled = false;

            return new CellView(rect, home, tile, icon, flash, outline, glow, ring, specialColor);
        }

        private static Image CreateImage(string imageName, RectTransform parent, Sprite sprite, Color color)
        {
            var go = new GameObject(imageName, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var image = go.GetComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Stretch(RectTransform rect, float expand)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(-expand, -expand);
            rect.offsetMax = new Vector2(expand, expand);
        }

        private sealed class CellView
        {
            private readonly RectTransform rect;
            private readonly Vector2 home;
            private readonly Image tile;
            private readonly Image icon;
            private readonly Image flash;
            private readonly Image outline;
            private readonly Image specialGlow;
            private readonly Image specialRing;
            private readonly Color specialColor;
            private readonly Vector2 defaultIconSize; // 기존 보석 아이콘의 배치 크기
            private readonly Sprite defaultOutline; // 선택 효과가 없는 보석의 기존 테두리
            private GameObject gemLock; // 잠긴 보석에만 추가하는 화면 표시

            public CellView(RectTransform rect, Vector2 home, Image tile, Image icon, Image flash, Image outline,
                Image specialGlow, Image specialRing, Color specialColor)
            {
                this.rect = rect;
                this.home = home;
                this.tile = tile;
                this.icon = icon;
                this.flash = flash;
                this.outline = outline;
                this.specialGlow = specialGlow;
                this.specialRing = specialRing;
                this.specialColor = specialColor;
                defaultIconSize = icon.rectTransform.sizeDelta; // 기존 아이콘과 플레이 화면의 기본 크기 보관
                defaultOutline = outline.sprite; // 신규 선택 효과 적용 전 기본 테두리 보관
            }

            public GameObject Root => rect.gameObject;

            public void SetGemLocked(bool locked) // 어두운 보석 배경과 교차 표시로 입력 잠금 안내
            { // 잠금 표시 처리 시작
                if (gemLock == null && locked) // 실제 잠긴 칸에서만 표시를 처음 생성
                { // 보석 잠금 표시 생성 시작
                    var shade = CreateImage("GemLock", rect, null, new Color32(29, 15, 52, 192)); // 보석을 읽을 수 있는 반투명 잠금 배경
                    Stretch(shade.rectTransform, -2f); // 보석 바깥에 여백을 둔 가림 효과
                    AddLockBar(shade.rectTransform, -45f); // 교차 표시의 첫 선
                    AddLockBar(shade.rectTransform, 45f); // 교차 표시의 두 번째 선
                    gemLock = shade.gameObject; // 다음 잠금에 다시 쓸 표시 보관
                } // 보석 잠금 표시 생성 끝

                if (gemLock != null) gemLock.SetActive(locked); // 잠금 해제 후 이전 표시 숨김
            } // 잠금 표시 처리 끝

            private static void AddLockBar(RectTransform parent, float rotation) // 잠금 교차 표시 선 그리기
            { // 잠금 선 그리기 시작
                var bar = CreateImage("Bar", parent, null, new Color32(246, 226, 255, 255)); // 어두운 배경과 대비되는 밝은 선
                bar.rectTransform.sizeDelta = new Vector2(36f, 5f); // 칸 가운데에서 읽을 수 있는 선 크기
                bar.rectTransform.localRotation = Quaternion.Euler(0f, 0f, rotation); // 교차 각도 적용
            } // 잠금 선 그리기 끝

            public void Show(GemData gem, bool isSpecial)
            {
                specialGlow.enabled = isSpecial && specialGlow.sprite != null;
                specialRing.enabled = isSpecial;
                var impact = gem != null ? gem.SelectionImpact : null; // 현재 칸 종류에 해당하는 투명 선택 효과
                outline.sprite = impact != null ? impact : defaultOutline; // 그래픽 없는 보석은 기존 테두리로 강조
                outline.preserveAspect = impact != null; // 투명 효과 원형의 비율 유지

                if (gem == null)
                {
                    // 정의가 없는 보석은 눈에 띄게 표시해 데이터 누락을 바로 알 수 있게 한다.
                    tile.color = Color.magenta;
                    icon.enabled = false;
                    return;
                }

                var artwork = gem.BoardArtwork; // 현재 보석에 연결된 독립 그림
                var hasArtwork = artwork != null; // 기존 아이콘과 신규 보석 그림의 배치 선택
                tile.color = hasArtwork ? Color.Lerp(new Color32(26, 30, 42, 255), gem.Color, 0.23f) : gem.Color; // 어두운 바탕에서 보석 모양과 색 구분
                icon.sprite = hasArtwork ? artwork : gem.Icon; // 정식 보석 그림 또는 기존 아이콘 표시
                icon.rectTransform.sizeDelta = hasArtwork ? rect.sizeDelta * 0.83f : defaultIconSize; // 보석별 투명 여백을 제외한 실제 그림 크기
                icon.color = hasArtwork ? Color.white : gem.IconColor; // Drive 그림의 색 보존
                icon.enabled = icon.sprite != null; // 그릴 원본이 없는 경우만 숨김
            }

            /// <summary>특수 보석 번짐 밝기. pulse는 0~1.</summary>
            public void Pulse(float pulse)
            {
                if (!specialRing.enabled) return;

                specialGlow.color = new Color(specialColor.r, specialColor.g, specialColor.b, 0.35f + 0.45f * pulse);
                var ringColor = specialRing.color; // 테두리의 현재 색상
                ringColor.a = 0.75f + 0.25f * pulse; // 기존 색을 보존한 투명도 변화
                specialRing.color = ringColor; // 테두리에 투명도 적용
            }

            public void SetSelected(bool isSelected)
            {
                outline.enabled = isSelected;
                rect.localScale = Vector3.one * (isSelected ? SelectedScale : 1f);
                if (isSelected) rect.SetAsLastSibling(); // 커진 칸이 이웃 칸에 가려지지 않게 맨 위로
            }

            public void SetPop(float scale, float flashAlpha)
            {
                outline.enabled = false;
                rect.localScale = Vector3.one * scale;
                flash.color = new Color(1f, 1f, 1f, flashAlpha);
            }

            public void SetFall(float height, float squash)
            {
                rect.anchoredPosition = home + new Vector2(0f, height);
                rect.localScale = new Vector3(2f - squash, squash, 1f);
            }

            public void ResetMotion()
            {
                rect.anchoredPosition = home;
                rect.localScale = Vector3.one;
                flash.color = new Color(1f, 1f, 1f, 0f);
                outline.enabled = false;
            }
        }
    }
}

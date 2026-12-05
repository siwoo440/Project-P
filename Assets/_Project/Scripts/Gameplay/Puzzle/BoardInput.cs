using ProjectP.Core; // 입력에 적용할 저장된 조작 옵션
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// 보드 마우스 입력. 기획서 5.3 / 9.6
    ///
    /// - 왼쪽 버튼을 누른 채 드래그하고 보드 안에서 놓아 경로를 확정한다.
    /// - 보드 바깥에서 놓거나 우클릭·ESC를 누르면 턴을 유지한다. 바깥에서는 취소 표시를 켠다.
    /// - 칸마다 버튼을 두지 않고 보드 영역 하나에서 마우스 위치를 계산해 칸을 찾는다.
    ///   칸 중심의 hitRatio 원 안에 들어가야 선택되므로 대각선으로 그을 때 옆 칸이 잘못 잡히지 않는다.
    /// 이 오브젝트에는 입력을 받을 투명 Graphic(raycastTarget)이 있어야 한다.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class BoardInput : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [SerializeField] private PuzzleManager puzzle;
        [SerializeField] private BoardView boardView;
        [SerializeField, Range(0.5f, 1f)] private float hitRatio = 0.8f;
        [SerializeField] private CancelOverlay cancelOverlay;

        private RectTransform rect;
        private bool dragging;
        private Vector2 lastPoint;

        private void Awake() => rect = (RectTransform)transform;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (eventData.button != PointerEventData.InputButton.Left || boardView.Layout == null) return;
            if (!TryGetBoardPoint(eventData, out var point)) return;
            if (!boardView.Layout.TryHit(point.x, point.y, hitRatio, out var position)) return;

            dragging = puzzle.BeginConnection(position);
            lastPoint = point;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (!dragging || eventData.button != PointerEventData.InputButton.Left) return;

            if (!TryGetBoardPoint(eventData, out var point)) return; // 현재 위치 변환
            ShowCancelState(!boardView.Layout.ContainsPoint(point.x, point.y)); // 보드 바깥 취소 표시
            ExtendToPoint(point); // 현재 위치까지 경로 추적
        } // 드래그 처리 끝

        private void ExtendToPoint(Vector2 point) // 마지막 위치부터 현재 위치까지 경로 추적
        { // 경로 추적 시작
            var layout = boardView.Layout; // 현재 보드 배치
            var path = puzzle.Connection; // 이미 선택한 경로
            if (layout.TryHit(point.x, point.y, hitRatio, out var closest)) // 현재 포인터에 가장 가까운 판정 칸
            { // 기존 경로 직접 되돌리기 확인
                for (var i = path.Count - 2; i >= 0; i--) // 마지막 칸을 제외한 이전 선택 검색
                { // 이전 선택 비교 시작
                    if (path[i] != closest) continue; // 포인터 아래의 칸만 비교
                    puzzle.ExtendConnection(closest); // 가장 가까운 이전 칸으로 한 번에 복귀
                    lastPoint = point; // 다음 이동의 시작 위치 갱신
                    return; // 건너간 중간 칸의 추가 선택 방지
                } // 이전 선택 비교 끝
            } // 기존 경로 확인 끝

            // 한 프레임에 여러 칸을 건너뛰어도 지나간 칸을 순서대로 처리한다.
            foreach (var position in layout.HitsAlong(lastPoint.x, lastPoint.y, point.x, point.y, hitRatio)) // 빠른 드래그 경로 추적
            {
                puzzle.ExtendConnection(position);
            }

            lastPoint = point;
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (!dragging || eventData.button != PointerEventData.InputButton.Left) return;

            var insideBoard = TryGetBoardPoint(eventData, out var point) && boardView.Layout.ContainsPoint(point.x, point.y); // 놓기 위치의 보드 경계 판정
            dragging = false;
            ShowCancelState(false);
            if (insideBoard) // 확정 가능한 위치에서만 마지막 이동 반영
            { // 놓기 직전 경로 확인 시작
                ExtendToPoint(point); // 드래그 콜백 없이 들어온 마지막 이동 반영
            } // 놓기 직전 경로 확인 끝

            var singleClick = insideBoard && !eventData.dragging && puzzle.Connection.Count == 1 // 단순 누름과 드래그 구분
                && boardView.Layout.TryHit(point.x, point.y, hitRatio, out var released) && released == puzzle.Connection[0]; // 처음 누른 칸에서 놓은 클릭만 허용
            puzzle.EndConnection(!insideBoard, allowSingleRainbow: singleClick); // 경계 취소와 무지개 클릭 처리
        }

        private void Update()
        {
            if (!dragging) return;

            var rightClicked = GameServices.Save?.Settings.rightClickCancels != false && Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame; // 설정에서 허용한 우클릭 취소
            var escapePressed = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (!rightClicked && !escapePressed) return;

            CancelDrag(playerRequested: true); // 설정에서 허용한 명시적인 취소 입력
        }

        private void OnDisable()
        {
            if (dragging) CancelDrag();
        }

        private void CancelDrag(bool playerRequested = false) // 키 입력 또는 화면 전환으로 드래그 정리
        { // 드래그 취소 시작
            dragging = false; // 현재 마우스 드래그 상태 초기화
            ShowCancelState(false); // 화면의 보드 밖 표시 숨김
            puzzle.CancelConnection(playerRequested); // 키 입력 때만 첫 플레이 조작 완료로 전달
        } // 드래그 취소 끝

        private void ShowCancelState(bool visible)
        {
            if (cancelOverlay != null) cancelOverlay.SetVisible(visible);
        }

        /// <summary>화면 좌표를 보드 중심 기준 좌표(BoardLayout과 같은 기준)로 바꾼다.</summary>
        private bool TryGetBoardPoint(PointerEventData eventData, out Vector2 point)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, eventData.position, eventData.pressEventCamera, out var local))
            {
                point = default;
                return false;
            }

            point = local - rect.rect.center;
            return true;
        }
    }
}

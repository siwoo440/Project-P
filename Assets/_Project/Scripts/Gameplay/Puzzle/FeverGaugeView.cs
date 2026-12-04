using TMPro; // 피버 문구 표시
using UnityEngine; // 화면과 게이지 부품

namespace ProjectP.Gameplay.Puzzle // 퍼즐 HUD 영역
{ // 퍼즐 영역 시작
    public sealed class FeverGaugeView : MonoBehaviour // 피버 게이지 읽기 전용 화면
    { // 게이지 화면 시작
        [SerializeField] private PuzzleManager puzzle; // 퍼즐 상태 참조
        [SerializeField] private RectTransform fill; // 게이지의 채워지는 영역
        [SerializeField] private TMP_Text label; // 충전량과 지속 턴 표시

        private void OnEnable() // HUD 활성화 처리
        { // 활성화 처리 시작
            puzzle.TurnStateChanged += Refresh; // 퍼즐 턴 상태 구독
            Refresh(); // 현재 게이지 즉시 표시
        } // 활성화 처리 끝

        private void OnDisable() => puzzle.TurnStateChanged -= Refresh; // 비활성 상태 갱신 해제

        private void Refresh() // 현재 피버 상태 표시
        { // 상태 표시 시작
            var gauge = puzzle.FeverGauge; // 현재 충전량 읽기
            var left = puzzle.FeverTurnsRemaining; // 피버 남은 턴 읽기
            fill.anchorMax = new Vector2((float)gauge / PuzzleTurn.MaxFeverGauge, 1f); // 충전량 비율 적용
            label.text = left > 0 ? $"피버 · 남은 {left}턴"
                : gauge == PuzzleTurn.MaxFeverGauge ? "피버 · 다음 턴 발동" : $"피버 {gauge} / {PuzzleTurn.MaxFeverGauge}"; // 피버 단계별 상태 문구
        } // 상태 표시 끝
    } // 게이지 화면 끝
} // 퍼즐 영역 끝

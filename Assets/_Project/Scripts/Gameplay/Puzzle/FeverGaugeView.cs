using ProjectP.UI; // 세로 피버의 공용 숫자 이미지
using TMPro; // 피버 문구 표시
using UnityEngine; // 화면과 게이지 부품
using UnityEngine.UI; // 세로 게이지의 진행 색

namespace ProjectP.Gameplay.Puzzle // 퍼즐 HUD 영역
{ // 퍼즐 영역 시작
    public sealed class FeverGaugeView : MonoBehaviour // 피버 게이지 읽기 전용 화면
    { // 게이지 화면 시작
        [SerializeField] private PuzzleManager puzzle; // 퍼즐 상태 참조
        [SerializeField] private RectTransform fill; // 게이지의 채워지는 영역
        [SerializeField] private TMP_Text label; // 충전량과 지속 턴 표시
        [SerializeField] private bool vertical; // 아래에서 위로 차오르는 게이지 선택
        [SerializeField] private HudNumberView gaugeValue; // 세로 피버 수치가 들어가는 숫자 그림
        [SerializeField] private FeverSpectrumGraphic spectrum; // 세로 게이지의 무지개색 채움
        [SerializeField] private FeverSpectrumGraphic screenEdge; // 피버가 발동했을 때만 그리는 화면 테두리
        private Image fillImage; // 세로형 채움의 상태별 색을 바꿀 이미지

        private void OnEnable() // HUD 활성화 처리
        { // 활성화 처리 시작
            if (vertical) fillImage = fill.GetComponent<Image>(); // 세로 피버의 채움 이미지 연결
            puzzle.TurnStateChanged += Refresh; // 퍼즐 턴 상태 구독
            Refresh(); // 현재 게이지 즉시 표시
        } // 활성화 처리 끝

        private void OnDisable() // 전투 화면 종료 시 피버 효과 정리
        { // 표시 종료 시작
            puzzle.TurnStateChanged -= Refresh; // 비활성 상태에서 턴 갱신 해제
            if (screenEdge != null) screenEdge.gameObject.SetActive(false); // 전투 종료나 씬 이동 시 화면 효과 숨김
        } // 표시 종료 끝

        private void Refresh() // 현재 피버 상태 표시
        { // 상태 표시 시작
            var gauge = puzzle.FeverGauge; // 현재 충전량 읽기
            var left = puzzle.FeverTurnsRemaining; // 피버 남은 턴 읽기
            var ratio = (float)gauge / PuzzleTurn.MaxFeverGauge; // 최대치에 대한 충전 비율
            fill.anchorMax = vertical ? new Vector2(1f, ratio) : new Vector2(ratio, 1f); // 세로는 높이, 가로는 너비를 충전
            if (vertical) // 좁은 전투 패널에 맞는 두 줄 상태 표시
            { // 세로형 피버 상태 시작
                var active = left > 0; // 실제 피버 발동 여부
                if (screenEdge != null) screenEdge.gameObject.SetActive(active); // 충전 대기에서 숨기고 발동 턴에만 화면 효과 표시
                fillImage.enabled = spectrum == null; // 무지개 그래픽을 연결한 씬에서는 기존 채움 숨김
                if (spectrum != null) // 세로 막대에 무지개색을 적용한 경우
                { // 무지개 막대 갱신 시작
                    spectrum.SetFlow(active); // 발동 중에는 막대의 색도 흐르게 표시
                    spectrum.gameObject.SetActive(gauge > 0); // 충전량이 있는 영역에만 무지개색 표시
                } // 무지개 막대 갱신 끝
                else fillImage.color = active ? new Color32(255, 177, 63, 255) // 기본 막대의 발동 색
                    : gauge == PuzzleTurn.MaxFeverGauge ? new Color32(250, 220, 121, 255) : new Color32(83, 204, 242, 255); // 기본 막대의 준비와 충전 색
                gaugeValue.Show(left > 0 ? left : gauge); // 충전량 또는 남은 피버 턴을 숫자 그림으로 표시
                label.text = left > 0 ? "남은 턴" // 발동한 동안에는 표시 수치의 단위 안내
                    : gauge == PuzzleTurn.MaxFeverGauge ? "준비" : $"/ {PuzzleTurn.MaxFeverGauge}"; // 발동 대기 또는 최대 충전량 표시
                return; // 세로형 문구 적용 완료
            } // 세로형 피버 상태 끝
            label.text = left > 0 ? $"피버 · 남은 {left}턴"
                : gauge == PuzzleTurn.MaxFeverGauge ? "피버 · 다음 턴 발동" : $"피버 {gauge} / {PuzzleTurn.MaxFeverGauge}"; // 피버 단계별 상태 문구
        } // 상태 표시 끝
    } // 게이지 화면 끝
} // 퍼즐 영역 끝

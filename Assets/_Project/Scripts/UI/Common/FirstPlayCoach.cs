using System.Collections.Generic; // 보드 위 손 시범의 경로 좌표
using ProjectP.Core; // 첫 플레이 진행과 연출 옵션
using ProjectP.Data; // 조작 안내에서 저장할 단계
using TMPro; // 리아 말풍선의 제목과 대사
using UnityEngine; // 게임 화면 좌표와 시범 이동
using UnityEngine.UI; // 안내 조작 버튼과 강조 영역

namespace ProjectP.UI // 공통 첫 플레이 화면
{ // 튜토리얼 표시 시작
    internal enum FirstPlayLesson // 우주선과 전투의 표시용 안내 페이지
    { // 안내 페이지 시작
        Welcome, Planet, Enter, Move, Target, Connect, Correct, Pass, Gems, Skill, Combo, Rainbow, Fever, Victory, Shop, Settlement, Growth // 대사 에셋을 조회할 고정 이름
    } // 안내 페이지 끝

    public sealed class FirstPlayCoach : MonoBehaviour // 리아 대사와 실제 조작 위치의 손 시범
    { // 안내 화면 시작
        [SerializeField] private RectTransform canvas; // 화면 전체를 채우는 공통 안내 좌표
        [SerializeField] private RectTransform layer; // 현재 조작을 안내하는 화면 장식
        [SerializeField] private RectTransform panel; // 선택 대상에 맞춰 옮길 말풍선
        [SerializeField] private TMP_Text title; // 현재 학습 제목
        [SerializeField] private TMP_Text dialogue; // 현재 리아 대사
        [SerializeField] private RectTransform hand; // 실제 목표를 가리키는 손 그림
        [SerializeField] private RectTransform focus; // 밝게 구분할 목표 테두리
        [SerializeField] private RectTransform[] shades; // 목표 바깥 네 방향의 반투명 가림막
        [SerializeField] private Button next; // 우주선 첫 인사를 넘기는 버튼
        [SerializeField] private Button skip; // 현재 진행을 저장하고 안내 숨김
        [SerializeField] private Button reopen; // 허브에서 안내를 직접 다시 열기
        private readonly Vector3[] corners = new Vector3[4]; // 위치를 변환할 목표 사각형의 꼭짓점
        private FirstPlayLesson? page; // 마지막으로 표시한 대사 페이지
        private float shownAt; // 손 애니메이션이 시작된 시간
        private bool manual; // 자동 안내 설정과 별개로 직접 연 안내
        private bool suppressed; // 현재 화면에서 당장 숨긴 안내

        internal bool CanShow => FirstPlayProgress.Enabled && !suppressed && (manual || FirstPlayProgress.ShowAutomatically); // 현재 씬에서 안내를 보여줄 수 있는지 확인
        internal bool IsVisible => layer.gameObject.activeSelf; // 현재 안내를 실제로 열어둔 상태

        private void Awake() // 말풍선의 확인과 건너뛰기 연결
        { // 안내 버튼 등록 시작
            next.onClick.AddListener(() => FirstPlayProgress.Record(FirstPlayStep.Welcome)); // 첫 인사 대사를 확인했을 때만 기록
            skip.onClick.AddListener(Dismiss); // 진행은 유지하고 안내만 닫기
            if (reopen != null) reopen.onClick.AddListener(Resume); // 허브의 다시 보기 버튼 연결
        } // 안내 버튼 등록 끝

        internal void Resume() // 저장한 단계에서 조작 안내 다시 열기
        { // 안내 재개 시작
            manual = true; // 자동 안내가 꺼져 있어도 명시적인 요청 존중
            suppressed = false; // 현재 씬에서 다시 말풍선 표시 허용
            FirstPlayProgress.SetHidden(false); // 이어하기 때도 다시 안내할 상태 저장
        } // 안내 재개 끝

        internal void Dismiss() // 건너뛰기 후 게임 화면을 유지
        { // 안내 숨김 시작
            suppressed = true; // 현재 씬에서 다시 자동 표시하지 않도록 차단
            manual = false; // 수동으로 연 안내 상태 정리
            FirstPlayProgress.SetHidden(true); // 이어하기에 보존할 건너뛰기 상태
            Hide(); // 인터랙션 뒤 말풍선과 손 가림
        } // 안내 숨김 끝

        internal void OfferResume() // 허브에서 닫은 안내의 진입점 표시
        { // 허브 다시 보기 상태 시작
            if (reopen != null) reopen.gameObject.SetActive(FirstPlayProgress.Enabled && !FirstPlayProgress.Has(FirstPlayStep.All) && !CanShow); // 숨긴 미완료 안내에만 다시 보기 제공
        } // 허브 다시 보기 상태 끝

        internal void Hide() => layer.gameObject.SetActive(false); // 안내가 없는 장면의 말풍선과 강조 제거

        internal void Show(FirstPlayLesson lesson, RectTransform target = null, IReadOnlyList<Vector3> route = null, RectTransform context = null, IReadOnlyList<RectTransform> tour = null) // 조작과 보조 정보의 대사·손 위치 표시
        { // 실제 안내 표시 시작
            if (!CanShow) // 건너뛰거나 표시할 수 없는 플레이어
            { // 안내 비표시 처리 시작
                Hide(); // 지난 단계의 말풍선과 손 제거
                return; // 현재 단계 그리기 종료
            } // 안내 비표시 처리 끝
            if (!layer.gameObject.activeSelf || page != lesson) // 새로 나타났거나 다른 단계일 때만 대사 교체
            { // 단계 전환 시작
                var key = "FIRST_PLAY_" + lesson.ToString().ToUpperInvariant(); // 페이지별 대사 문구 키
                var database = GameServices.Data.Database; // 게임에 등록한 안내 텍스트
                title.text = database.GetUiText(key + "_TITLE"); // 현재 학습 제목 적용
                dialogue.text = database.GetUiText(key + "_BODY"); // 현재 말풍선 대사 적용
                next.gameObject.SetActive(lesson == FirstPlayLesson.Welcome); // 인사에서만 조작 없이 다음으로 이동
                page = lesson; // 화면 갱신에서 마지막 대사 페이지 기억
                shownAt = Time.unscaledTime; // 새 단계 손 시범의 시작 시간
                layer.gameObject.SetActive(true); // 말풍선과 포인터가 사용할 레이어 열기
            } // 단계 전환 끝
            var elapsed = Time.unscaledTime - shownAt; // 프레임 속도와 무관한 시범 진행 시간
            var reduced = GameServices.Save.Settings.reduceMotion; // 접근성 설정의 연출 줄이기 확인
            if (tour != null && tour.Count > 0) target = tour[reduced ? 0 : Mathf.FloorToInt(elapsed / 1.1f) % tour.Count]; // 첫 인사에서 편성 네 자리를 차례로 소개
            if (context != null && !reduced && Mathf.Repeat(elapsed, 4f) >= 3f) // 실제 입력을 먼저 충분히 보여 준 뒤 참고 대상 강조
            { // 보조 대상 안내 시작
                target = context; // 미니맵·행동 예고 등의 실제 정보 영역
                route = null; // 보조 정보 강조 중 손의 드래그 시범 일시 정지
            } // 보조 대상 안내 끝
            DrawTarget(target, route, elapsed, reduced); // 위치와 화면비에 따라 강조·손 시범 갱신
        } // 실제 안내 표시 끝

        private void DrawTarget(RectTransform target, IReadOnlyList<Vector3> route, float elapsed, bool reduced) // 버튼 또는 보석 경로의 화면 강조
        { // 목표 그리기 시작
            var pathCount = route?.Count ?? 0; // 실제로 시범을 그릴 보석 좌표 수
            var hasTarget = target != null && target.gameObject.activeInHierarchy; // 숨겼거나 처치된 입력 대상 제외
            focus.gameObject.SetActive(pathCount > 0 || hasTarget); // 화면에 실제 목표가 있을 때만 테두리 표시
            hand.gameObject.SetActive(focus.gameObject.activeSelf); // 목표가 없는 대사에서 손 숨김
            if (!focus.gameObject.activeSelf) // 별도 입력을 요구하지 않는 대사
            { // 초점 없는 말풍선 처리 시작
                foreach (var shade in shades) shade.gameObject.SetActive(false); // 뒤쪽을 그대로 보여 주는 대사
                panel.anchoredPosition = new Vector2(-522f, 363f); // 기본 왼쪽 위 말풍선
                return; // 손 시범이나 강조 영역 계산 생략
            } // 초점 없는 말풍선 처리 끝
            var bounds = pathCount > 0 ? BoundsOfRoute(route) : BoundsOfTarget(target); // 강조할 버튼 또는 보석 경로의 화면 경계
            focus.anchoredPosition = bounds.center; // 위치가 달라지는 대상의 가운데에 테두리 맞춤
            focus.sizeDelta = bounds.size; // 입력 영역의 실제 크기를 강조
            SetShades(bounds); // 목표 바깥만 가볍게 어둡게 표시
            var position = pathCount > 0 ? RoutePosition(route, reduced ? 0f : Mathf.Repeat(elapsed / 2.4f, 1f)) : bounds.center; // 보석 경로 이동 또는 버튼 중심
            var tap = pathCount > 0 || reduced ? 0f : Mathf.Sin(elapsed * 8f) * 6f; // 버튼 클릭을 흉내 내는 짧은 상하 움직임
            var horizontal = position.x > canvas.rect.xMax - 125f ? -1f : 1f; // 화면 오른쪽에서는 손바닥을 안쪽으로 배치
            var bottomThreshold = Mathf.Max(canvas.rect.yMin + 130f, -410f); // 기준 화면과 화면비가 다른 경우의 아래쪽 손 여백
            var vertical = position.y < bottomThreshold ? -1f : 1f; // 아래쪽 보석에서도 손 전체가 보이도록 위로 반전
            hand.localScale = new Vector3(horizontal, vertical, 1f); // 손끝을 바꾸지 않고 그림 방향만 전환
            hand.anchoredPosition = position + new Vector2(45f * horizontal, -52f * vertical + tap); // 배치 방향에 맞게 손끝을 실제 위치에 고정
            var left = new Rect(-870f, 258f, 696f, 210f); // 기본 말풍선 사각형
            var right = new Rect(174f, 258f, 696f, 210f); // 왼쪽 목표를 피할 오른쪽 사각형
            var destination = !left.Overlaps(bounds) ? left.center : !right.Overlaps(bounds) ? right.center : new Vector2(-522f, 90f); // 실제 안내 대상과 겹치지 않는 말풍선 위치
            panel.anchoredPosition = destination; // 현재 조작을 읽을 수 있는 말풍선 자리
        } // 목표 그리기 끝

        private Rect BoundsOfTarget(RectTransform target) // 화면에서 버튼에 맞춘 강조 범위
        { // 버튼 범위 계산 시작
            target.GetWorldCorners(corners); // 실제 레이아웃의 화면 꼭짓점
            var min = (Vector2)canvas.InverseTransformPoint(corners[0]) - Vector2.one * 6f; // 버튼 왼쪽 아래 여백
            var max = (Vector2)canvas.InverseTransformPoint(corners[2]) + Vector2.one * 6f; // 버튼 오른쪽 위 여백
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y); // 실제 클릭 영역 바깥에 맞춘 강조 사각형
        } // 버튼 범위 계산 끝

        private Rect BoundsOfRoute(IReadOnlyList<Vector3> route) // 모든 안내 보석을 포함하는 강조 범위
        { // 보석 강조 경계 계산 시작
            var first = (Vector2)canvas.InverseTransformPoint(route[0]); // 경로 첫 보석의 화면 위치
            var minimum = first; // 보석 경로의 왼쪽 아래 경계
            var maximum = first; // 보석 경로의 오른쪽 위 경계
            foreach (var node in route) // 모든 강조 대상 보석의 위치 확장
            { // 보석 경계 누적 시작
                var local = (Vector2)canvas.InverseTransformPoint(node); // 현재 보석의 화면상 중심
                minimum = Vector2.Min(minimum, local); // 작은 가로·세로 값 반영
                maximum = Vector2.Max(maximum, local); // 큰 가로·세로 값 반영
            } // 보석 경계 누적 끝
            return Rect.MinMaxRect(minimum.x - 37f, minimum.y - 37f, maximum.x + 37f, maximum.y + 37f); // 보석 크기에 맞춘 강조 영역
        } // 보석 강조 경계 계산 끝

        private Vector2 RoutePosition(IReadOnlyList<Vector3> route, float time) // 드래그를 보여 주는 손의 현재 좌표
        { // 손 경로 계산 시작
            if (route.Count == 1) return canvas.InverseTransformPoint(route[0]); // 클릭하는 한 칸의 정지 시범
            var position = Mathf.Clamp01((time - 0.16f) / 0.65f) * (route.Count - 1); // 처음 누르고 마지막에 놓는 간격 적용
            var index = Mathf.Min(Mathf.FloorToInt(position), route.Count - 2); // 현재 이동 구간의 시작 보석
            return canvas.InverseTransformPoint(Vector3.Lerp(route[index], route[index + 1], position - index)); // 인접 보석 사이를 따라가는 손 위치
        } // 손 경로 계산 끝

        private void SetShades(Rect hole) // 밝힌 목표를 둘러싸는 네 사각형 계산
        { // 반투명 가림막 계산 시작
            var full = canvas.rect; // 현재 화면의 실제 가장자리
            var left = Mathf.Clamp(hole.xMin, full.xMin, full.xMax); // 유효한 목표의 왼쪽 경계
            var right = Mathf.Clamp(hole.xMax, full.xMin, full.xMax); // 유효한 목표의 오른쪽 경계
            var bottom = Mathf.Clamp(hole.yMin, full.yMin, full.yMax); // 유효한 목표의 아래 경계
            var top = Mathf.Clamp(hole.yMax, full.yMin, full.yMax); // 유효한 목표의 위 경계
            PlaceShade(shades[0], Rect.MinMaxRect(full.xMin, full.yMin, left, full.yMax)); // 화면 왼쪽의 가림막
            PlaceShade(shades[1], Rect.MinMaxRect(right, full.yMin, full.xMax, full.yMax)); // 화면 오른쪽의 가림막
            PlaceShade(shades[2], Rect.MinMaxRect(left, full.yMin, right, bottom)); // 목표 아래쪽의 가림막
            PlaceShade(shades[3], Rect.MinMaxRect(left, top, right, full.yMax)); // 목표 위쪽의 가림막
        } // 반투명 가림막 계산 끝

        private static void PlaceShade(RectTransform shade, Rect bounds) // 계산한 여백에 반투명 UI 배치
        { // 반투명 UI 배치 시작
            shade.gameObject.SetActive(bounds.width > 0f && bounds.height > 0f); // 너비나 높이가 없는 영역 숨김
            shade.anchoredPosition = bounds.center; // 가림막의 정확한 가운데 위치
            shade.sizeDelta = bounds.size; // 버튼을 가리지 않는 배경 범위
        } // 반투명 UI 배치 끝
    } // 안내 화면 끝
} // 튜토리얼 표시 끝

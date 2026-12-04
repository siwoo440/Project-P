using System.Collections; // 플레이 모드 대기
using System.Linq; // 보드 상태 비교
using NUnit.Framework; // 검증 도구
using ProjectP.Data; // 보석 종류
using ProjectP.Gameplay.Puzzle; // 퍼즐 장면 부품
using UnityEditor.SceneManagement; // 개발 씬 열기
using UnityEngine; // Unity 객체와 좌표
using UnityEngine.EventSystems; // 보드 포인터 이벤트
using UnityEngine.TestTools; // 플레이 모드 전환 테스트
using UnityEngine.UI; // 턴 넘기기 버튼

namespace ProjectP.Tests.EditMode // Unity 퍼즐 통합 검증
{ // 테스트 영역 시작
    public class PuzzleSceneTests // 개발 퍼즐 씬의 실제 조립 검증
    { // 씬 검증 시작
        [UnityTest] // 에디터에서 플레이 모드로 전환하는 테스트
        public IEnumerator DevPuzzle_ReleaseBacktrackRefillAndFever() // 입력부터 피버 종료까지 검증
        { // 플레이 검증 시작
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Dev/Dev_PuzzleTest.unity"); // 저장된 개발 씬 열기
            yield return new EnterPlayMode(); // 실제 Boot와 화면 초기화 실행
            var deadline = Time.realtimeSinceStartup + 15f; // 초기화 대기 시간 제한
            var puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // 초기 퍼즐 컴포넌트 검색
            while ((puzzle == null || puzzle.Board == null) && Time.realtimeSinceStartup < deadline) // 보드가 만들어질 때까지 대기
            { // 초기화 대기 시작
                yield return null; // 다음 프레임 대기
                puzzle = Object.FindFirstObjectByType<PuzzleManager>(); // Boot 복귀 뒤 퍼즐 컴포넌트 검색
            } // 초기화 대기 끝

            Assert.IsNotNull(puzzle); // 개발 퍼즐 컴포넌트 표시 확인
            Assert.IsNotNull(puzzle.Board); // 보드 초기화 확인
            Assert.IsNotNull(Object.FindFirstObjectByType<FeverGaugeView>()); // 피버 HUD가 조립된 씬 확인
            Assert.AreEqual((108, 48, 1040), (puzzle.Stats.PhysicalAttack, puzzle.Stats.MagicAttack, puzzle.Stats.MaxHealth)); // 시작 편성 CH001의 실제 보석 계산 스탯 확인
            puzzle.AutoNextTurn = false; // 플레이어 턴 수동 진행
            Canvas.ForceUpdateCanvases(); // 포인터 변환에 필요한 화면 배치 갱신
            var input = Object.FindFirstObjectByType<BoardInput>(); // 실제 씬의 보드 입력 참조
            var layout = Object.FindFirstObjectByType<BoardView>().Layout; // 실제 보드 좌표 배치
            var rect = (RectTransform)input.transform; // 보드 입력의 실제 사각형
            var first = ScreenPoint(rect, layout, new BoardPosition(0, 0)); // 첫 보석의 포인터 위치
            var second = ScreenPoint(rect, layout, new BoardPosition(0, 1)); // 두 번째 보석의 포인터 위치
            var fourth = ScreenPoint(rect, layout, new BoardPosition(0, 3)); // 빠른 드래그 목표 위치
            var initialBoard = Snapshot(puzzle.Board); // 취소가 변경하면 안 되는 보드 상태
            input.OnPointerDown(Pointer(first)); // 보석 하나 선택
            input.OnPointerUp(Pointer(first)); // 같은 위치에서 놓아 취소
            Assert.AreEqual(1, puzzle.TurnNumber); // 한 개 선택은 턴 유지
            Assert.IsTrue(puzzle.CanAct); // 취소 후 조작 가능

            input.OnPointerDown(Pointer(first)); // 경로 시작
            input.OnDrag(Pointer(fourth)); // 여러 칸을 한 번에 지나가는 드래그
            Assert.AreEqual(4, puzzle.Connection.Count); // 지나간 보석 순서대로 선택
            input.OnDrag(Pointer(first)); // 시작 위치에 포인터 복귀
            Assert.AreEqual(1, puzzle.Connection.Count); // 이전 보석 이후 전체 제거
            input.OnDrag(Pointer(second)); // 발동 가능한 길이로 다시 연결
            var aboveBoard = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center + new Vector2(0f, layout.Height / 2f + 20f))); // 보드 위쪽 바깥 위치
            input.OnPointerUp(Pointer(aboveBoard)); // 보드 위쪽에서 경로 취소
            Assert.IsTrue(puzzle.CanAct); // 두 보석 연결이어도 보드 밖이면 턴 유지
            Assert.AreEqual(0, puzzle.FeverGauge); // 취소한 연결로 게이지 충전 없음
            CollectionAssert.AreEqual(initialBoard, Snapshot(puzzle.Board)); // 취소 전과 동일한 보드

            input.OnPointerDown(Pointer(first)); // 놓기 직전 움직임 검증 시작
            input.OnPointerUp(Pointer(second)); // 드래그 콜백 없이 두 번째 보석에서 놓기
            Assert.IsTrue(puzzle.IsResolving); // 마지막 움직임까지 반영한 정상 확정
            yield return WaitForRefill(puzzle); // 실제 낙하·보충 종료 확인
            puzzle.Regenerate(100); // 피버 검증용 고정 시드와 새 턴

            var chain = new[] { new BoardPosition(1, 0), new BoardPosition(0, 0), new BoardPosition(0, 1), new BoardPosition(0, 2), new BoardPosition(0, 3), new BoardPosition(1, 3) }; // 한 열에 마지막 보석과 제거 대상이 겹친 경로
            for (var i = 0; i < 3; i++) // 피버 게이지 충전을 위한 세 플레이어 턴
            { // 충전 경로 반복 시작
                SetPath(puzzle, chain); // 물리 다섯 개와 마지막 마법 보석 준비
                Assert.AreEqual(GemType.Physical, puzzle.PreviewEffects().CreatedSpecial); // 마지막 칸의 종류와 무관한 강화 생성
                puzzle.EndConnection(false); // 생성한 강화 보석을 포함한 경로 적용
                Assert.AreEqual(0, puzzle.FeverTurnsRemaining); // 충전한 턴에는 피버 발동 전
                yield return WaitForRefill(puzzle); // 보충까지 완료된 보드 대기
                Assert.AreEqual(GemType.Physical, puzzle.Board[chain[4]]); // 생성한 물리 강화 보석의 낙하 위치
                Assert.IsTrue(puzzle.Board.IsSpecial(chain[4])); // 마지막 칸에서 만든 강화 표시의 낙하
                if (i < 2) puzzle.StartTurn(); // 다음 충전 경로를 위한 턴 시작
            } // 충전 경로 반복 끝

            Assert.AreEqual(100, puzzle.FeverGauge); // 경로 세 번으로 게이지 포화
            puzzle.StartTurn(); // 첫 피버 턴
            Assert.AreEqual(9, puzzle.ActionPointLimit); // 기본 행동력 6에 피버 보너스 3
            var feverBoard = Snapshot(puzzle.Board); // 턴 넘기기 전 보드
            var turnButton = GameObject.Find("NextTurnButton").GetComponent<Button>(); // 개발 씬에 연결된 실제 턴 버튼
            turnButton.onClick.Invoke(); // 버튼에서 보석 사용 없이 첫 피버 턴 소비
            Assert.IsFalse(puzzle.CanAct); // 수동 모드의 다음 턴 대기
            CollectionAssert.AreEqual(feverBoard, Snapshot(puzzle.Board)); // 턴 넘기기에서 제거·낙하·보충 생략
            puzzle.StartTurn(); // 두 번째 피버 턴
            Assert.AreEqual(1, puzzle.FeverTurnsRemaining); // 턴 넘기기에 따른 피버 소모

            SetPath(puzzle, chain); // 두 번째 피버 턴의 연속 경로 준비
            Assert.AreEqual(puzzle.Stats.PhysicalAttack * 0.25m * 1.5m, puzzle.PreviewEffects().Events[0].Amount); // 실제 피버 피해 배율 확인
            puzzle.EndConnection(false); // 피버 중 경로 확정
            yield return WaitForRefill(puzzle); // 피버 경로의 낙하 종료 확인
            puzzle.StartTurn(); // 피버 종료 뒤 다음 플레이어 턴
            Assert.AreEqual(0, puzzle.FeverGauge); // 피버 경로는 다음 게이지에 미반영
            Assert.AreEqual(6, puzzle.ActionPointLimit); // 피버 이후 기본 행동력 복귀
            yield return new ExitPlayMode(); // 에디터 모드로 복귀
        } // 플레이 검증 끝

        private static void SetPath(PuzzleManager puzzle, BoardPosition[] path) // 재현할 고정 연결 준비
        { // 고정 연결 준비 시작
            for (var i = 0; i < path.Length; i++) // 연결할 보석의 종류 설정
            { // 보석 준비 시작
                puzzle.Board[path[i]] = i < path.Length - 1 ? GemType.Physical : GemType.Magic; // 물리 다섯 개와 끝의 마법 보석
                puzzle.Board.SetSpecial(path[i], false); // 이전 턴의 강화 상태 제거
            } // 보석 준비 끝

            Assert.IsTrue(puzzle.BeginConnection(path[0])); // 실제 퍼즐 입력 경로 시작
            for (var i = 1; i < path.Length; i++) Assert.AreEqual(ConnectionResult.Added, puzzle.ExtendConnection(path[i])); // 보석 인접 규칙을 거치는 연결
        } // 고정 연결 준비 끝

        private static IEnumerator WaitForRefill(PuzzleManager puzzle) // 애니메이션과 보드 갱신 완료 대기
        { // 보충 대기 시작
            var deadline = Time.realtimeSinceStartup + 10f; // 해소 대기 시간 제한
            while (puzzle.IsResolving && Time.realtimeSinceStartup < deadline) yield return null; // 낙하와 보충 완료까지 프레임 대기
            Assert.IsFalse(puzzle.IsResolving); // 조작 잠금의 정상 해제
        } // 보충 대기 끝

        private static PathGem[] Snapshot(Board board) => Enumerable.Range(0, board.CellCount).Select(i => board.GetPathGem(board.FromIndex(i))).ToArray(); // 종류와 강화 여부를 포함한 보드 복사

        private static PointerEventData Pointer(Vector2 position) => new PointerEventData(EventSystem.current) { position = position, button = PointerEventData.InputButton.Left }; // 실제 Unity 보드 입력용 이벤트

        private static Vector2 ScreenPoint(RectTransform rect, BoardLayout layout, BoardPosition cell) // 칸 중심을 화면 포인터 위치로 변환
        { // 포인터 좌표 변환 시작
            var (x, y) = layout.CellCenter(cell); // 보드 중심 기준 칸 좌표
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center + new Vector2(x, y))); // 화면 좌표 반환
        } // 포인터 좌표 변환 끝
    } // 씬 검증 끝
} // 테스트 영역 끝

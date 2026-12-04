using NUnit.Framework;
using ProjectP.Gameplay.Puzzle;

namespace ProjectP.Tests.EditMode
{
    /// <summary>퍼즐 턴과 피버 규칙 자동 테스트. 기획서 4.1.3~4.1.7.</summary>
    public class PuzzleTurnTests
    {
        [Test]
        public void StartTurn_IncrementsNumberAndResetsAction()
        {
            var turn = new PuzzleTurn(new ActionPoints(6));
            Assert.IsFalse(turn.CanAct, "첫 턴 시작 전에는 행동할 수 없다");

            turn.StartTurn();
            Assert.AreEqual(1, turn.Number);
            Assert.IsTrue(turn.CanAct);
            Assert.AreEqual(6, turn.ActionPoints.Current);
        }

        [Test]
        public void OnlyOneActionPerTurn()
        {
            var turn = new PuzzleTurn(new ActionPoints(6));
            turn.StartTurn();
            turn.MarkActed();
            Assert.IsFalse(turn.CanAct, "한 턴에 한 번만");

            turn.StartTurn();
            Assert.IsTrue(turn.CanAct, "다음 턴에는 다시 가능");
            Assert.AreEqual(2, turn.Number);
        }

        [Test]
        public void Release_OutsideBoard_IsCanceledRegardlessOfLength() // 보드 밖 놓기 기준 검증
        {
            Assert.AreEqual(ReleaseOutcome.Canceled, PuzzleTurn.DecideRelease(1, 2, outsideBoard: true)); // 보석 한 개로 바깥에서 취소
            Assert.AreEqual(ReleaseOutcome.Canceled, PuzzleTurn.DecideRelease(6, 2, outsideBoard: true)); // 충분한 개수도 바깥에서 취소
        }

        [Test]
        public void Release_BelowMinimum_CancelsWithoutSpendingTurn() // 최소 연결 미달 취소 검증
        {
            Assert.AreEqual(ReleaseOutcome.Canceled, PuzzleTurn.DecideRelease(1, 2, outsideBoard: false)); // 한 칸 경로 취소 결과
        }

        [Test]
        public void Release_AtOrAboveMinimum_Confirms()
        {
            Assert.AreEqual(ReleaseOutcome.Confirmed, PuzzleTurn.DecideRelease(2, 2, outsideBoard: false)); // 최소 연결 성공
            Assert.AreEqual(ReleaseOutcome.Confirmed, PuzzleTurn.DecideRelease(6, 2, outsideBoard: false)); // 충분한 길이의 연결 성공
        }

        [Test]
        public void PathLimit_FollowsActionPoints()
        {
            var turn = new PuzzleTurn(new ActionPoints(6));
            turn.StartTurn();
            var path = new ConnectionPath(new Board(6, 12), 2, turn.ActionPoints.Current);

            path.Begin(new BoardPosition(0, 0));
            for (var column = 1; column < 6; column++) Assert.AreEqual(ConnectionResult.Added, path.TryAdd(new BoardPosition(0, column)));

            Assert.AreEqual(ConnectionResult.LimitReached, path.TryAdd(new BoardPosition(0, 6)), "행동력 6이면 7번째는 이어지지 않는다");
        }

        [Test] // 피버 충전과 두 턴 진행 테스트
        public void Fever_ChargesOncePerPathAndStartsOnNextTurn() // 피버 상태 전환 검증
        { // 피버 테스트 시작
            var turn = new PuzzleTurn(new ActionPoints(6, 3)); // 기본 행동력과 균형 상한
            for (var i = 0; i < 2; i++) // 서로 다른 두 경로 사용
            { // 준비 턴 시작
                turn.StartTurn(); // 새로운 플레이어 턴
                turn.MarkActed(); // 경로 확정으로 행동 소비
                turn.ChargeFever(6, 2); // 연속 강화가 두 번인 경로로 추가 충전 한 번 확인
            } // 준비 턴 끝

            Assert.AreEqual(80, turn.FeverGauge); // 경로별 30과 추가 10을 두 번 적립
            turn.StartTurn(); // 게이지를 채울 턴
            turn.MarkActed(); // 확정한 연결의 턴 소비
            turn.ChargeFever(4, 0); // 게이지 최대치 도달
            turn.ActionPoints.AddNextTurnBonus(3); // 균형 보석 보너스 예약
            Assert.AreEqual(100, turn.FeverGauge); // 최대 게이지 확인
            Assert.AreEqual(1f, turn.FeverMultiplier); // 현재 턴은 일반 배율

            turn.StartTurn(); // 다음 턴에 피버 시작
            Assert.AreEqual(2, turn.FeverTurnsRemaining); // 첫 번째 피버 턴
            Assert.AreEqual(12, turn.ActionPoints.Current); // 기본 6과 균형 3, 피버 3 합산
            Assert.AreEqual(1.5f, turn.FeverMultiplier); // 피해·회복 피버 배율
            turn.MarkActed(); // 첫 피버 턴에서 경로 사용
            turn.ChargeFever(9, 1); // 피버 중 충전 시도
            Assert.AreEqual(100, turn.FeverGauge); // 활성 게이지 값 유지

            turn.StartTurn(); // 두 번째 피버 턴
            Assert.AreEqual(1, turn.FeverTurnsRemaining); // 남은 피버 한 턴
            Assert.AreEqual(9, turn.ActionPoints.Current); // 균형 보너스 일회 적용 확인
            turn.MarkActed(); // 보석을 안 쓰고 턴 넘기기
            turn.StartTurn(); // 피버 종료 후 첫 턴
            Assert.AreEqual(0, turn.FeverGauge); // 피버 중 충전 이월 없음
            Assert.AreEqual(0, turn.FeverTurnsRemaining); // 두 턴 이후 종료
            Assert.AreEqual(6, turn.ActionPoints.Current); // 기본 행동력 복귀
        } // 피버 테스트 끝
    }
}

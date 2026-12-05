using System.Collections.Generic;
using NUnit.Framework;
using ProjectP.Data;
using ProjectP.Gameplay.Puzzle;

namespace ProjectP.Tests.EditMode
{
    /// <summary>보석 연결 규칙 자동 테스트. 기획서 5.3</summary>
    public class ConnectionPathTests
    {
        private static Board NewBoard() => new Board(6, 12);

        private static BoardPosition P(int row, int column) => new BoardPosition(row, column);

        private static ConnectionPath StartedPath(params BoardPosition[] cells)
        {
            var path = new ConnectionPath(NewBoard());
            path.Begin(cells[0]);
            for (var i = 1; i < cells.Length; i++) Assert.AreEqual(ConnectionResult.Added, path.TryAdd(cells[i]), $"준비 단계 {i}");
            return path;
        }

        // ---------------------------------------------------------------- 인접

        [Test]
        public void IsAdjacent_AllEightNeighbors()
        {
            var center = P(2, 5);
            for (var dr = -1; dr <= 1; dr++)
            for (var dc = -1; dc <= 1; dc++)
            {
                if (dr == 0 && dc == 0) continue;
                Assert.IsTrue(ConnectionPath.IsAdjacent(center, P(2 + dr, 5 + dc)), $"({dr}, {dc}) 방향");
            }
        }

        [Test]
        public void IsAdjacent_RejectsSameCellAndFarCells()
        {
            Assert.IsFalse(ConnectionPath.IsAdjacent(P(2, 5), P(2, 5)), "같은 칸");
            Assert.IsFalse(ConnectionPath.IsAdjacent(P(2, 5), P(2, 7)), "가로 2칸");
            Assert.IsFalse(ConnectionPath.IsAdjacent(P(2, 5), P(4, 5)), "세로 2칸");
            Assert.IsFalse(ConnectionPath.IsAdjacent(P(2, 5), P(4, 6)), "나이트 이동");
        }

        // ---------------------------------------------------------------- 추가 규칙

        [Test]
        public void TryAdd_BeforeBegin_IsNotStarted()
        {
            var path = new ConnectionPath(NewBoard());
            Assert.AreEqual(ConnectionResult.NotStarted, path.TryAdd(P(0, 0)));
        }

        [Test]
        public void TryAdd_ConnectsDiagonally()
        {
            var path = StartedPath(P(0, 0), P(1, 1), P(2, 2), P(1, 3));
            Assert.AreEqual(4, path.Count);
        }

        [Test] // 무지개 클릭과 단독 연결 규칙 검증
        public void RainbowPath_ConfirmsSingleClickOrExactlyThreeRainbowCells() // 단독 사용과 필살기의 개수 조건
        { // 무지개 경로 검사 시작
            var board = NewBoard(); // 기존 보드 크기 사용
            for (var index = 0; index < 4; index++) board[P(0, index)] = GemType.Rainbow; // 인접한 무지개 네 개의 경로 후보
            var path = new ConnectionPath(board); // 일반·무지개를 구분하는 같은 연결 관리자
            Assert.AreEqual(ConnectionResult.Added, path.Begin(P(1, 0))); // 일반 보석의 경로 시작
            Assert.AreEqual(ConnectionResult.IncompatibleGem, path.TryAdd(P(0, 0))); // 일반 경로에서 무지개 보호
            Assert.AreEqual(ConnectionResult.Added, path.Begin(P(0, 0))); // 무지개 첫 칸의 클릭 시작
            Assert.IsFalse(path.TryConfirm(out _)); // 단순한 드래그 놓기로 하나를 소비하지 않는 조건
            Assert.IsTrue(path.TryConfirm(out var click, allowSingleRainbow: true)); // 클릭 입력으로 무지개 한 개 확정
            Assert.AreEqual(1, click.Count); // 클릭의 정확한 소비 개수
            Assert.AreEqual(ConnectionResult.Added, path.Begin(P(0, 0))); // 필살기 입력의 첫 칸
            Assert.AreEqual(ConnectionResult.IncompatibleGem, path.TryAdd(P(1, 0))); // 필살기에 일반 보석을 포함할 수 없는 조건
            Assert.AreEqual(ConnectionResult.Added, path.TryAdd(P(0, 1))); // 무지개 두 번째 칸
            Assert.IsFalse(path.TryConfirm(out _, allowSingleRainbow: true)); // 두 개로는 클릭과 필살기 모두 발동 불가
            Assert.AreEqual(ConnectionResult.Added, path.TryAdd(P(0, 2))); // 필살기를 준비한 세 번째 칸
            Assert.AreEqual(ConnectionResult.LimitReached, path.TryAdd(P(0, 3))); // 네 번째 보석 소비 제한
            Assert.IsTrue(path.TryConfirm(out var ultimate)); // 드래그 종료로 필살기 확정
            Assert.AreEqual(ConnectionPath.RainbowUltimateLength, ultimate.Count); // 실제로 소비할 무지개 개수
        } // 무지개 경로 검사 끝

        [Test]
        public void TryAdd_RejectsNonAdjacent()
        {
            var path = StartedPath(P(0, 0));
            Assert.AreEqual(ConnectionResult.NotAdjacent, path.TryAdd(P(0, 2)));
            Assert.AreEqual(1, path.Count);
        }

        [Test]
        public void TryAdd_ToAnEarlierCell_TrimsTheWholeSuffix() // 여러 칸 되돌리기 검증
        {
            var path = StartedPath(P(0, 0), P(0, 1), P(1, 1));
            Assert.AreEqual(ConnectionResult.Backtracked, path.TryAdd(P(0, 0))); // 처음 칸까지 되돌림
            CollectionAssert.AreEqual(new[] { P(0, 0) }, path.Positions); // 뒤에 연결한 두 칸 제거
            Assert.AreEqual(ConnectionResult.Added, path.TryAdd(P(1, 0))); // 되돌린 뒤 새 경로 시작
        }

        [Test]
        public void TryAdd_ToPreviousCell_BacktracksLastSelection()
        {
            var path = StartedPath(P(0, 0), P(0, 1), P(0, 2));
            Assert.AreEqual(ConnectionResult.Backtracked, path.TryAdd(P(0, 1)));
            Assert.AreEqual(2, path.Count);
            Assert.AreEqual(P(0, 1), path.Positions[path.Count - 1]);

            Assert.AreEqual(ConnectionResult.Added, path.TryAdd(P(1, 2)), "되돌린 뒤 다른 방향으로 이어갈 수 있다");
        }

        [Test]
        public void TryAdd_SameAsLast_IsUnchanged()
        {
            var path = StartedPath(P(0, 0), P(0, 1));
            Assert.AreEqual(ConnectionResult.Unchanged, path.TryAdd(P(0, 1)));
            Assert.AreEqual(2, path.Count);
        }

        [Test]
        public void TryAdd_OutOfBoard_IsRejected()
        {
            var path = StartedPath(P(5, 11));
            Assert.AreEqual(ConnectionResult.OutOfBoard, path.TryAdd(P(6, 11)));
            Assert.AreEqual(ConnectionResult.OutOfBoard, path.TryAdd(P(5, 12)));
            Assert.AreEqual(ConnectionResult.OutOfBoard, new ConnectionPath(NewBoard()).Begin(P(-1, 0)));
        }

        [Test]
        public void TryAdd_IgnoresGemTypes()
        {
            var board = NewBoard();
            board[P(0, 0)] = GemType.Physical;
            board[P(0, 1)] = GemType.Magic;
            board[P(0, 2)] = GemType.Heal;

            var path = new ConnectionPath(board);
            path.Begin(P(0, 0));
            Assert.AreEqual(ConnectionResult.Added, path.TryAdd(P(0, 1)), "서로 다른 종류도 이어진다");
            Assert.AreEqual(ConnectionResult.Added, path.TryAdd(P(0, 2)));
        }

        [Test]
        public void TryAdd_StopsAtMaxLength()
        {
            var path = new ConnectionPath(NewBoard(), maxLength: 3);
            path.Begin(P(0, 0));
            path.TryAdd(P(0, 1));
            path.TryAdd(P(0, 2));

            Assert.AreEqual(ConnectionResult.LimitReached, path.TryAdd(P(0, 3)));
            Assert.AreEqual(3, path.Count);
            Assert.AreEqual(ConnectionResult.Backtracked, path.TryAdd(P(0, 1)), "한도에서도 되돌리기는 된다");
        }

        // ---------------------------------------------------------------- 확정·취소

        [Test]
        public void TryConfirm_NeedsMinimumTwo()
        {
            var path = StartedPath(P(0, 0));
            Assert.IsFalse(path.CanConfirm);
            Assert.IsFalse(path.TryConfirm(out _));
            Assert.AreEqual(1, path.Count, "확정 실패 시 경로는 그대로");
        }

        [Test]
        public void TryConfirm_ReturnsPathInOrderAndClears()
        {
            var path = StartedPath(P(0, 0), P(1, 1), P(1, 2));

            Assert.IsTrue(path.TryConfirm(out List<BoardPosition> confirmed));
            CollectionAssert.AreEqual(new[] { P(0, 0), P(1, 1), P(1, 2) }, confirmed);
            Assert.IsFalse(path.IsActive);
        }

        [Test]
        public void Cancel_ClearsPath()
        {
            var path = StartedPath(P(0, 0), P(0, 1));
            path.Cancel();
            Assert.IsFalse(path.IsActive);
            Assert.AreEqual(ConnectionResult.NotStarted, path.TryAdd(P(0, 2)));
        }

        [Test]
        public void Begin_DiscardsPreviousPath()
        {
            var path = StartedPath(P(0, 0), P(0, 1));
            path.Begin(P(3, 3));
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(P(3, 3), path.Positions[0]);
        }
    }
}

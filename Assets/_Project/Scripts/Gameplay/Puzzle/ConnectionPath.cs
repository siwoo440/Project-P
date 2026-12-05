using System;
using System.Collections.Generic;
using ProjectP.Data; // 무지개 보석 경로 구분

namespace ProjectP.Gameplay.Puzzle
{
    /// <summary>
    /// 보석 연결 경로 규칙. 기획서 5.3 — Unity에 의존하지 않는 순수 C#.
    ///
    /// - 8방향(상하좌우·대각선) 인접한 칸만 이어진다.
    /// - 이미 선택한 칸으로 돌아가면 그 칸 뒤의 선택을 모두 제거한다.
    /// - 일반 보석은 혼합 연결, 무지개 보석은 무지개끼리만 연결.
    /// - MinLength개 이상이어야 확정할 수 있다.
    /// - MaxLength는 7일차 행동력이 들어갈 자리다. 지금은 제한이 없다.
    /// </summary>
    public sealed class ConnectionPath
    {
        public const int RainbowUltimateLength = 3; // 필살기에 필요한 무지개 보석 개수
        private readonly Board board;
        private readonly List<BoardPosition> positions = new List<BoardPosition>();

        public ConnectionPath(Board board, int minLength = 2, int maxLength = int.MaxValue)
        {
            this.board = board ?? throw new ArgumentNullException(nameof(board));
            if (minLength < 1) throw new ArgumentOutOfRangeException(nameof(minLength), minLength, "최소 연결 수는 1 이상이어야 합니다.");

            MinLength = minLength;
            MaxLength = maxLength;
        }

        public int MinLength { get; }

        /// <summary>한 경로에 넣을 수 있는 최대 칸 수. 7일차부터 턴마다 행동력으로 바뀐다.</summary>
        public int MaxLength { get; set; }

        public IReadOnlyList<BoardPosition> Positions => positions;
        public int Count => positions.Count;
        public bool IsActive => positions.Count > 0;
        public bool IsRainbow => IsActive && board[positions[0]] == GemType.Rainbow; // 무지개로 시작한 활성 경로
        public bool CanConfirm => IsRainbow ? Count == RainbowUltimateLength : Count >= MinLength; // 일반 경로와 필살기 확정 조건

        public static bool IsAdjacent(BoardPosition a, BoardPosition b)
        {
            var rowDistance = Math.Abs(a.Row - b.Row);
            var columnDistance = Math.Abs(a.Column - b.Column);
            return rowDistance <= 1 && columnDistance <= 1 && (rowDistance != 0 || columnDistance != 0);
        }

        /// <summary>새 경로를 시작한다. 이전 경로는 버린다.</summary>
        public ConnectionResult Begin(BoardPosition position)
        {
            positions.Clear();
            if (!board.Contains(position)) return ConnectionResult.OutOfBoard;
            if (board.IsLocked(position)) return ConnectionResult.Locked; // 잠긴 보석에서 경로 시작 거부
            if (MaxLength < 1) return ConnectionResult.LimitReached;

            positions.Add(position);
            return ConnectionResult.Added;
        }

        public ConnectionResult TryAdd(BoardPosition position)
        {
            if (!IsActive) return ConnectionResult.NotStarted;
            if (!board.Contains(position)) return ConnectionResult.OutOfBoard;
            if (board.IsLocked(position)) return ConnectionResult.Locked; // 잠긴 보석으로 경로 확장 거부

            var last = positions[positions.Count - 1];
            if (position == last) return ConnectionResult.Unchanged;

            var earlier = positions.IndexOf(position); // 이전 경로에서 현재 칸 검색
            if (earlier >= 0) // 이전 보석의 판정 영역 진입
            {
                positions.RemoveRange(earlier + 1, positions.Count - earlier - 1); // 돌아간 칸 이후 전체 제거
                return ConnectionResult.Backtracked; // 행동력 반환을 알리는 결과
            }

            if (!IsAdjacent(last, position)) return ConnectionResult.NotAdjacent;
            if (IsRainbow != (board[position] == GemType.Rainbow)) return ConnectionResult.IncompatibleGem; // 일반 경로에서 무지개 보석 보호
            var limit = IsRainbow ? Math.Min(MaxLength, RainbowUltimateLength) : MaxLength; // 무지개 경로의 최대 길이
            if (positions.Count >= limit) return ConnectionResult.LimitReached; // 행동력 또는 필살기 길이 제한

            positions.Add(position);
            return ConnectionResult.Added;
        }

        /// <summary>확정할 수 있으면 경로 사본을 돌려주고 비운다. 확정할 수 없으면 경로를 그대로 둔다.</summary>
        public bool TryConfirm(out List<BoardPosition> confirmed, bool allowSingleRainbow = false) // 드래그 확정 또는 무지개 단독 클릭
        {
            if (!CanConfirm && !(allowSingleRainbow && IsRainbow && Count == 1)) // 실제 클릭일 때만 무지개 한 개 사용
            {
                confirmed = null;
                return false;
            }

            confirmed = new List<BoardPosition>(positions);
            positions.Clear();
            return true;
        }

        public void Cancel() => positions.Clear();
    }
}

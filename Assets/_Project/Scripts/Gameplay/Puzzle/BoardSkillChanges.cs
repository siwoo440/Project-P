using System; // 보석 위치와 변경 종류 선택
using System.Collections.Generic; // 변환 가능한 칸 목록
using ProjectP.Data; // 보석 종류와 스킬 효과

namespace ProjectP.Gameplay.Puzzle // 퍼즐 스킬 효과 영역
{ // 보드 변환 시작
    public static class BoardSkillChanges // 일반 보석의 생성·변환 공통 규칙
    { // 보석 스킬 규칙 시작
        private static readonly GemType[] Ordinary = { GemType.Physical, GemType.Magic, GemType.Heal, GemType.Chaos, GemType.Balance }; // 선택할 수 있는 일반 보석 유형

        public static int Apply(Board board, SkillEffectKind kind, int count, GemType source, GemType result, Random random) // 조건에 맞는 서로 다른 보석 칸 선택
        { // 보드 변경 시작
            if (count < 1) return 0; // 변경할 개수가 없는 효과 종료
            var anyResult = kind == SkillEffectKind.RandomizeGems; // 기존과 다른 임의의 유형을 사용하는 효과
            if (!anyResult && Array.IndexOf(Ordinary, result) < 0) return 0; // 지정 결과가 일반 보석인지 확인
            return ApplyToRandomOrdinaryGems(board, count, random, position => // 잠금과 강화 상태가 없는 무작위 일반 보석
            { // 스킬 보석 후보 판정 시작
                var gem = board[position]; // 현재 칸의 보석 종류
                return kind switch // 스킬별 원본 보석 조건
                { // 스킬 효과 비교 시작
                    SkillEffectKind.CreateGems => gem != result, // 지정 종류로 바뀔 수 있는 칸
                    SkillEffectKind.ConvertGems => gem == source && gem != result, // 원래 종류가 일치하는 칸
                    SkillEffectKind.RandomizeGems => true, // 무작위로 종류를 바꿀 일반 칸
                    _ => false // 보드 효과가 아닌 경우 제외
                }; // 스킬 효과 비교 끝
            }, position => board[position] = anyResult ? DifferentGem(board[position], random) : result); // 선택한 보석의 유형 적용
        } // 보드 변경 끝

        public static int LockRandomNormalGems(Board board, int count, int turns, Random random) // 적 스킬의 일반 보석 잠금
        { // 적 잠금 스킬 처리 시작
            if (count < 1 || turns < 1) return 0; // 수치 없는 잠금 생략
            return ApplyToRandomOrdinaryGems(board, count, random, _ => true, position => board.SetLockTurns(position, turns)); // 정해진 턴 동안 일반 보석 잠금
        } // 적 잠금 스킬 처리 끝

        private static int ApplyToRandomOrdinaryGems(Board board, int count, Random random, Predicate<BoardPosition> eligible, Action<BoardPosition> apply) // 일반 보석 무작위 추출 공통 처리
        { // 무작위 보드 효과 시작
            var candidates = new List<BoardPosition>(); // 변경 가능한 좌표 목록
            for (var i = 0; i < board.CellCount; i++) // 보드의 모든 칸 조회
            { // 후보 좌표 판정 시작
                var position = board.FromIndex(i); // 실제 보석 칸 위치
                if (board.IsSpecial(position) || board.IsLocked(position) || Array.IndexOf(Ordinary, board[position]) < 0) continue; // 강화·잠금·특수 보석 보호
                if (eligible(position)) candidates.Add(position); // 스킬에 맞는 대상 후보 추가
            } // 후보 좌표 판정 끝

            var changed = Math.Min(count, candidates.Count); // 실제 변경 가능한 수량
            for (var i = 0; i < changed; i++) // 중복 없이 요청한 칸까지 추출
            { // 개별 보석 변경 시작
                var choice = random.Next(i, candidates.Count); // 아직 바뀌지 않은 칸에서 추출
                (candidates[i], candidates[choice]) = (candidates[choice], candidates[i]); // 뽑은 칸을 사용한 구간으로 이동
                apply(candidates[i]); // 이번에 바꿀 보석에 효과 적용
            } // 개별 보석 변경 끝

            return changed; // 화면에 적용한 칸 개수
        } // 무작위 보드 효과 끝

        private static GemType DifferentGem(GemType current, Random random) // 현재 유형 이외의 일반 보석 추출
        { // 임의 보석 유형 선택 시작
            var currentIndex = Array.IndexOf(Ordinary, current); // 기존 보석 유형 순번
            var option = random.Next(Ordinary.Length - 1); // 기존 유형을 뺀 선택 순번
            return Ordinary[option < currentIndex ? option : option + 1]; // 기존 유형을 건너뛴 결과
        } // 임의 보석 유형 선택 끝
    } // 보석 스킬 규칙 끝
} // 보드 변환 끝

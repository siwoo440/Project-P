using System; // 결정 가능한 테스트 난수
using System.Collections; // Unity 에셋 테스트 반환값
using NUnit.Framework; // 파티와 보드 규칙 검증
using ProjectP.Data; // 에셋과 편성 사본
using ProjectP.Gameplay.Battle; // 실제 전투와 파티 상태
using ProjectP.Gameplay.Puzzle; // 보석 보드와 변환 규칙
using UnityEditor; // 대표 스킬 에셋 불러오기
using UnityEngine.TestTools; // Unity 전용 테스트 구분

namespace ProjectP.Tests.EditMode // 대표 스킬 테스트 영역
{ // 시험 영역 시작
    public sealed class BattlePartyTests // 스킬 제약과 편성 패시브 검증
    { // 테스트 시작
        [Test] // 스킬 레벨별 공통 배율 검증
        public void Enhancement_UsesPerLevelMultipliers() // 1레벨에서 5레벨까지의 효과 비율
        { // 레벨 배율 검사 시작
            for (var level = 1; level <= 5; level++) // 지원하는 스킬 강화 단계 순회
            { // 레벨 비교 시작
                Assert.AreEqual(1m + (level - 1) * 0.1m, BattleParty.EnhancementMultiplier(level)); // 기획서의 100%에서 140%
            } // 레벨 비교 끝
        } // 레벨 배율 검사 끝

        [UnityTest] // 실제 편성 캐릭터와 스킬 에셋 사용
        public IEnumerator Party_AddsPassivesAndSharesOneUsePerTurn() // 패시브 합산과 스킬 공통 사용 제한
        { // 편성 스킬 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실제 등록된 시작 캐릭터
            var snapshot = CreateSnapshot(database, "CH005", "CH006", "CH014"); // 마법 +10%, +12%, +8%인 세 캐릭터
            var party = new BattleParty(database, snapshot); // 확정 편성의 실제 대표 스킬
            Assert.AreEqual(4, party.Count); // 메인 한 명과 패시브 세 명의 대표 스킬
            Assert.AreEqual(snapshot.main.physicalAttack, party.MainStats.PhysicalAttack); // 메인의 고유 물리 패시브 비활성
            var magicBonus = (decimal)database.GetCharacter("CH005").Passive.Amount + (decimal)database.GetCharacter("CH006").Passive.Amount // 두 캐릭터의 에셋 값
                + (decimal)database.GetCharacter("CH014").Passive.Amount; // 세 번째 캐릭터의 에셋 값
            Assert.AreEqual((int)Math.Floor(snapshot.main.magicAttack * (1m + magicBonus)), party.MainStats.MagicAttack); // 같은 스탯의 패시브를 합산한 결과
            var battle = new BattleEncounter(party.MainStats, new[] { new BattleEnemySeed(5000, 2, 1) }, 2, new Random(3)); // 여러 턴 동안 지속할 테스트 전투
            Assert.IsFalse(party.TryUse(0, battle)); // 턴 시작 전 스킬 사용 거부
            Assert.IsTrue(battle.StartPlayerTurn(party.OnPlayerTurnStart)); // 첫 번째 플레이어 턴
            Assert.IsTrue(party.TryUse(0, battle)); // 메인의 첫 스킬 사용 가능
            var cooldown = party.RemainingTurns(0); // 첫 스킬의 원래 쿨타임 확보
            Assert.AreEqual(database.GetCharacter("CH001").DefaultSkill.Cooldown, cooldown); // 실제 스킬 데이터 쿨타임 적용
            Assert.IsFalse(party.TryUse(1, battle)); // 같은 턴의 다른 슬롯도 사용 금지
            battle.Turns.BeginPlayerAction(); // 스킬과 별도로 턴 행동 소비
            battle.FinishPlayerAction(); // 적 단계로 이동
            battle.FinishEnemyPhase(); // 다음 플레이어 턴 준비
            battle.StartPlayerTurn(party.OnPlayerTurnStart); // 모든 스킬 쿨타임 감소
            Assert.AreEqual(cooldown - 1, party.RemainingTurns(0)); // 사용한 스킬 쿨타임 1 감소
            Assert.IsFalse(party.TryUse(0, battle)); // 쿨타임이 남은 스킬 거부
            Assert.IsTrue(party.TryUse(1, battle)); // 새 턴의 다른 스킬 사용 가능
            yield break; // 에셋 검증 종료
        } // 편성 스킬 검사 끝

        [UnityTest] // 에셋 스킬로 실제 전투 승리 처리 검증
        public IEnumerator LastEnemySkillKill_EndsBeforeGemInputOrEnemyCountdown() // 보석 없이 즉시 승리
        { // 스킬 승리 검사 시작
            var database = AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/_Project/Data/GameDatabase.asset"); // 실제 대표 공격 스킬 에셋
            var snapshot = CreateSnapshot(database, "CH005", "CH009", "CH013"); // 네 전투 스킬이 있는 편성
            snapshot.main.skillLevel = 5; // 강화 피해 배율 확인 값
            var party = new BattleParty(database, snapshot); // 스킬 레벨이 반영된 파티
            var battle = new BattleEncounter(party.MainStats, new[] { new BattleEnemySeed(200, 2, 1) }, 2, new Random(3)); // 레벨 5에서 처치 가능한 적
            battle.StartPlayerTurn(party.OnPlayerTurnStart); // 스킬 사용 가능 상태
            Assert.IsTrue(party.TryUse(0, battle)); // 메인 공격 스킬 사용
            Assert.AreEqual(0m, battle.EnemyHp(0)); // 레벨 5 강화 피해로 마지막 적 처치
            Assert.AreEqual(BattleTurnPhase.Ended, battle.Turns.Phase); // 이후 보석 입력이나 적 단계 없이 종료
            Assert.IsTrue(battle.HasWon); // 실제 승리 판정
            Assert.AreEqual(2, battle.EnemyAction(0).RemainingTurns); // 적의 행동 카운트 차감 없음
            yield break; // 에셋 검증 종료
        } // 스킬 승리 검사 끝

        [Test] // 보석 변환 범위와 강화 칸 보호
        public void BoardSkills_ChangeOnlyDistinctEligibleOrdinaryGems() // 생성·종류 변환·무작위 변환 검증
        { // 보석 스킬 검사 시작
            var board = new Board(2, 3); // 물리 기본 보석 6칸
            var special = new BoardPosition(0, 0); // 보존할 강화 보석 위치
            board.SetSpecial(special, true); // 같은 종류의 강화 보석 표시
            var random = new Random(7); // 보석 위치와 유형 선택 난수
            Assert.AreEqual(3, BoardSkillChanges.Apply(board, SkillEffectKind.CreateGems, 3, GemType.Physical, GemType.Magic, random)); // 다른 일반 칸 세 개에 마법 보석 생성
            Assert.AreEqual(3, board.Count(GemType.Magic)); // 지정 결과 종류의 개수
            Assert.AreEqual(2, BoardSkillChanges.Apply(board, SkillEffectKind.ConvertGems, 3, GemType.Physical, GemType.Heal, random)); // 실제 남은 일반 물리 두 개만 변환
            Assert.AreEqual(2, board.Count(GemType.Heal)); // 지정 원본을 바꾼 개수
            var before = new GemType[board.CellCount]; // 무작위 변환 전 각 칸 상태
            for (var i = 0; i < board.CellCount; i++) before[i] = board[board.FromIndex(i)]; // 변환 전 보드 복사
            Assert.AreEqual(3, BoardSkillChanges.Apply(board, SkillEffectKind.RandomizeGems, 3, GemType.Physical, GemType.Physical, random)); // 실제로 종류가 다른 결과 세 개
            var changed = 0; // 원래와 유형이 달라진 칸
            for (var i = 0; i < board.CellCount; i++) // 보드 전 칸의 차이 비교
            { // 변환 전후 비교 시작
                if (before[i] != board[board.FromIndex(i)]) changed++; // 효과로 종류가 달라진 위치만 셈
            } // 변환 전후 비교 끝
            Assert.AreEqual(3, changed); // 같은 칸 중복 변환 없음
            Assert.AreEqual(GemType.Physical, board[special]); // 강화 보석 종류 보존
            Assert.IsTrue(board.IsSpecial(special)); // 강화 보석 표시 보존
        } // 보석 스킬 검사 끝

        private static PartySnapshot CreateSnapshot(GameDatabase database, params string[] passiveIds) // 실제 편성 검사를 거치는 테스트 사본
        { // 검증용 편성 생성 시작
            var save = new SaveData(); // 테스트 전용 진행 데이터
            CharacterRoster.AddStartingCharacters(save, database.Characters); // 게임과 같은 시작 캐릭터 초기화
            Assert.IsTrue(PartyFormation.TryCreateSnapshot(database, save, "CH001", passiveIds, out var snapshot, out _)); // 유효 편성 확정
            return snapshot; // 독립적인 사본 반환
        } // 검증용 편성 생성 끝
    } // 테스트 끝
} // 시험 영역 끝

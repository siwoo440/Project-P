using System; // 비음수 보상 수치 검증
using System.Collections.Generic; // 유효한 네 편성의 중복 검사
using ProjectP.Data; // 세션 재화와 영구 성장

namespace ProjectP.Gameplay.Stage // 전투 보상·클리어 정산 영역
{ // 보상 규칙 시작
    internal static class RewardSettlement // 지급 기록을 갱신하고 확정 결과에만 보상을 적용
    { // 보상 처리 시작
        internal static readonly RewardValues DefaultStage = new RewardValues(0, 200, 100, 100); // 기획서의 기본 클리어와 최초 추가 보상

        internal static RewardValues DefaultBattle(RoomType type) // 정의가 없는 방에 사용하는 기획서 수치
        { // 전투 기본값 계산 시작
            var currency = type == RoomType.EliteBattle ? 70 : type == RoomType.Battle ? 30 : 0; // 정예·일반·보스의 임시 재화 차이
            return new RewardValues(currency, 0, 0, 0); // 기본 전투에서 지급할 임시 재화
        } // 전투 기본값 계산 끝

        internal static void GrantBattle(SessionData session, RoomBattleProgress record, RewardValues values) // 실제 승리 조우의 수치 보상 확정
        { // 전투 보상 지급 시작
            if (record == null || record.rewardClaimed) return; // 유효한 새 조우에서만 보상 지급
            var divisor = record.respawned ? 2 : 1; // 재등장 전투의 수치 보상 절반
            var runCurrency = Math.Max(0, values.RunCurrency) / divisor; // 나머지를 버린 임시 재화 지급량
            var experience = Math.Max(0, values.Experience) / divisor; // 스테이지 정산에 넘길 경험치
            var growth = Math.Max(0, values.GrowthCurrency) / divisor; // 스테이지 정산에 넘길 영구 재화
            var newBalance = checked(session.tempCurrency + runCurrency); // 모든 수치 검증 후 한 묶음으로 적용
            var pendingExperience = checked(session.pendingExperience + experience); // 완료 전까지 누적할 경험치
            var pendingGrowth = checked(session.pendingGrowthCurrency + growth); // 완료 전까지 누적할 영구 재화
            var buff = values.Buff; // 보상에 함께 설정한 임시 효과
            var scale = buff == null ? 0 : Math.Max(0, buff.value) / divisor; // 재등장 전투라면 임시 강화 수치도 절반
            if (scale > 0 && !string.IsNullOrWhiteSpace(buff.buffId)) // 정해진 임시 강화만 지급
            { // 임시 강화 사본 추가 시작
                session.tempBuffs.Add(new TempBuff { buffId = buff.buffId, value = scale, remainingBattles = buff.remainingBattles }); // 효과량과 남은 전투 수를 사본으로 보관
            } // 임시 강화 사본 추가 끝
            session.tempCurrency = newBalance; // 방 승리 즉시 RunCurrency 적립
            session.pendingExperience = pendingExperience; // 미정산 경험치 보관
            session.pendingGrowthCurrency = pendingGrowth; // 미정산 성장 재화 보관
            record.grantedRunCurrency = runCurrency; // 이번 보상 화면에서 다시 읽을 지급 수치
            record.rewardClaimed = true; // 같은 조우에서 보상이 다시 지급되지 않도록 확정
        } // 전투 보상 지급 끝

        internal static bool TryApplyStage(SessionData session, SaveData candidate, RewardValues values, out (int Experience, int Growth, int FirstBonus) result) // 저장 후보에 스테이지 보상 적용
        { // 스테이지 정산 시작
            result = default; // 정산 준비에 실패했을 때 반환할 초기값
            var formation = session.party; // 종료한 세션의 실제 편성
            if (candidate?.characters == null || formation?.main == null || formation.passives?.Count != PartyFormation.PassiveSlotCount || string.IsNullOrWhiteSpace(session.stageId)) return false; // 성장 대상과 스테이지 식별자 확인
            var slots = new List<CharacterSnapshot> { formation.main }; // 메인부터 경험치 수령자 준비
            slots.AddRange(formation.passives); // 등록한 순서대로 패시브 3명 포함
            var targets = new HashSet<CharacterProgress>(); // 같은 캐릭터를 여러 번 정산하지 않기 위한 목록
            foreach (var slot in slots) // 실제 편성에 속한 네 캐릭터만 검증
            { // 성장 수령자 검사 시작
                var target = candidate.characters.Find(progress => progress != null && progress.characterId == slot?.characterId); // 저장에서 해당 캐릭터 성장 기록 확인
                if (target == null || !targets.Add(target)) return false; // 누락되었거나 중복된 편성에서는 정산 중단
            } // 성장 수령자 검사 끝

            candidate.clearedStageIds ??= new List<string>(); // 이전 버전의 최초 클리어 기록 초기화
            var first = !candidate.clearedStageIds.Contains(session.stageId); // 저장에 기록되지 않은 최초 스테이지 클리어
            var firstBonus = first ? Math.Max(0, values.FirstClearBonus) : 0; // 각 스테이지 최초 클리어에서만 추가 재화
            var experience = checked(Math.Max(0, values.Experience) + session.pendingExperience); // 네 편성에 배분 없이 지급할 전체 경험치
            var growth = checked(Math.Max(0, values.GrowthCurrency) + session.pendingGrowthCurrency + firstBonus); // 영구 재화 기본·누적·최초 추가 합산
            var balance = checked(candidate.permanentCurrency + growth); // 저장에 반영할 최종 성장 재화 잔액
            foreach (var target in targets) CharacterExperience.Add(target, experience); // 편성된 네 명 각각 전체 EXP 지급
            candidate.permanentCurrency = balance; // 모든 캐릭터가 공유하는 성장 재화 반영
            if (first) candidate.clearedStageIds.Add(session.stageId); // 다음 스테이지 재시도의 최초 중복 방지
            candidate.hasSuspendedSession = false; // 스테이지 완료 뒤 이어하기 대상 없음
            candidate.suspendedSession = null; // 정산한 도전의 이전 이어하기 사본 삭제
            result = (experience, growth, firstBonus); // 화면에 표시할 스테이지 보상
            return true; // 새 영구 저장 후보의 보상 적용 성공
        } // 스테이지 정산 끝
    } // 보상 처리 끝
} // 보상 규칙 끝
